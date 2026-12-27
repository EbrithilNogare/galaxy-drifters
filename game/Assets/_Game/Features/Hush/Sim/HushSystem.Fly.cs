using System;
using GD.Core.Sim;

namespace GD.Features.Hush.Sim
{
    /// <summary>How the Hush fly (the velocity only: Core's Motion moves them). One that hunts (Core's <see cref="Npc.Follow"/>, set by whoever fights) circles its prey. One that hunts nobody searches: while the ship is within <see cref="HushPlan.Reach"/> of the star it drifts past it
    /// on one side and then on another, never closer than <see cref="HushTuning.PassFrom"/>, so a ship that lies still is passed by and one that flies is felt; with nobody there it wanders round the star. On the way home it wants nothing but the nearest star, in pieces or whole.</summary>
    public sealed partial class HushSystem
    {
        void Fly(int id, in HushSwarm s, int ship)
        {
            ref var h = ref ships.Get(id);
            ref var b = ref world.Bodies.Get(id);
            ref var n = ref world.Npcs.Get(id);
            var home = s.Phase == HushPhase.Home;
            var star = plan.Stars[home ? plan.Nearest(b.Pos) : s.Star];
            if (h.Coming && (b.Pos - star.At).Length > star.Cells * .5f) h.Coming = false;
            n.Asleep = home;   // whoever fights calls the hunt off, and nothing starts a new one but a hit
            Vec2 want;
            if (home) want = Pursuit.Toward(b.Pos, star.At, n.Apart > 0 ? t.Drift : t.Chase, 29f);
            else if (n.Apart > 0) want = Vec2.Zero;
            else if (n.Follow != 0 && world.Bodies.Has(n.Follow))
            {
                var prey = world.Bodies.Get(n.Follow);
                want = (prey.Pos - b.Pos).Length > n.Keep * 1.5f ? Pursuit.Chase(prey.Pos - b.Pos, n.Keep, t.Chase, t.BackOff, t.Approach)
                    : Pursuit.Round(b.Pos, prey.Pos, n.Keep, h.Slot % 2 == 0 ? t.Circle : -t.Circle, t.Chase);
                Steer(ref b, want);
                Pursuit.KeepApart(ref b, prey, n.Keep * t.Gap);
                h.Target = b.Pos;   // once it has lost the ship it chooses where to look next
                Heading.Follow(ref h.PrevHeading, ref h.Heading, b.Vel, t.Turn, t.TurnFrom);
                return;
            }
            else
            {
                if ((h.Target - b.Pos).Length < t.Arrive) h.Target = Look(ref h, star, b.Pos, ship);
                want = Pursuit.Toward(b.Pos, h.Target, t.Pace, 29f);   // it never stops at a place: it flies on to the next
            }
            Steer(ref b, want);
            Heading.Follow(ref h.PrevHeading, ref h.Heading, b.Vel, t.Turn, t.TurnFrom);
        }

        void Steer(ref Body b, Vec2 want) => b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);

        /// <summary>Where it looks next.</summary>
        Vec2 Look(ref HushShip h, BurntStar star, Vec2 from, int ship)
        {
            if (ship != 0 && (world.Bodies.Get(ship).Pos - star.At).Length <= plan.Reach)
            {
                var at = world.Bodies.Get(ship).Pos;
                var off = from - at;
                var side = h.Slot % 2 == 0 ? 1f : -1f;
                var on = MathF.Atan2(off.Y, off.X) + side * (30f + 40f * Next(ref h.Seed)) * (MathF.PI / 180f);   // a little further round: the straight way there never cuts across the ship
                return Within(star, at + new Vec2(MathF.Cos(on), MathF.Sin(on)) * (t.PassFrom + (t.PassTo - t.PassFrom) * Next(ref h.Seed)));
            }
            float a = Next(ref h.Seed) * 2f * MathF.PI, r = MathF.Sqrt(Next(ref h.Seed)) * plan.Reach;
            return star.At + new Vec2(MathF.Cos(a), MathF.Sin(a)) * r;
        }

        /// <summary>That place, or the nearest one within the star's reach.</summary>
        Vec2 Within(BurntStar star, Vec2 at)
        {
            var off = at - star.At;
            var d = off.Length;
            return d <= plan.Reach ? at : star.At + off * (plan.Reach / d);
        }

        /// <summary>The ones out keep apart from each other.</summary>
        void KeepOff(in HushSwarm s)
        {
            for (int i = 0; i < s.Members.Length; i++)
                for (int j = i + 1; j < s.Members.Length; j++)
                    if (s.Members[i] != 0 && s.Members[j] != 0) Pursuit.Part(ref world.Bodies.Get(s.Members[i]), ref world.Bodies.Get(s.Members[j]), t.Apart, t.Push);
        }
    }
}
