using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>Travellers (docs/design/03-universe-zones.md → Travellers): friendly pilots who fly the long ways between the station, the jump arcs and the far sectors, so a player on the same way meets somebody.
    /// Each flies to its stops one after the other (<see cref="CastMember.Stops"/>), then home, and round again; it rests a little at each and never leaves the system, so nobody appears or vanishes.
    /// Far from the player it flies the same way, its velocity set once a think. Every choice comes from its own seed.</summary>
    public sealed partial class Pilots
    {
        /// <summary>The home of a traveller's stop: 0 its own, then its stops in their order.</summary>
        Home StopOf(in Pilot p, int stop) => stop == 0 ? homes[p.Home] : system.HomeNamed(cast[p.Member].Stops[stop - 1]);

        /// <summary>A traveller made now. At the start of the game it is already under way, the travellers of one route spread evenly along it (else they would all leave together and the way be empty between); one that comes back after it was killed sets out from its home.</summary>
        void SetOut(ref Pilot p, ref Body b, int lives)
        {
            var stops = cast[p.Member].Stops.Length + 1;
            p.Wait = 0;
            p.Leg = 1;
            if (lives == 0)
            {
                int count = 0, rank = 0;
                for (int i = 0; i < cast.Length; i++)
                    if (SameRoute(cast[i], cast[p.Member])) { if (i < p.Member) rank++; count++; }
                var length = 0f;
                for (int s = 0; s < stops; s++) length += Way(p, s, stops).Length;
                var along = (rank + Callsigns.Next(ref p.Seed) * 0.5f) / count * length;
                for (int s = 0; s < stops; s++)
                {
                    var way = Way(p, s, stops);
                    if (along > way.Length && s < stops - 1) { along -= way.Length; continue; }
                    b.Pos = StopOf(p, s).At + way * System.Math.Min(1f, along / way.Length);
                    p.Leg = (s + 1) % stops;
                    break;
                }
            }
            p.Target = PickIn(StopOf(p, p.Leg), ref p.Seed);
            p.Heading = p.PrevHeading = Heading.Of(p.Target - b.Pos);
            p.Far = !Near(b.Pos);
        }

        Vec2 Way(in Pilot p, int stop, int stops) => StopOf(p, (stop + 1) % stops).At - StopOf(p, stop).At;

        static bool SameRoute(CastMember a, CastMember b)
        {
            if (a.Kind != b.Kind || a.HomeId != b.HomeId || a.Stops.Length != b.Stops.Length) return false;
            for (int i = 0; i < a.Stops.Length; i++) if (a.Stops[i] != b.Stops[i]) return false;
            return true;
        }

        /// <summary>One tick of a traveller: near the player it is steered every tick, far away only on its think ticks; at a stop it rests, then flies to the next.</summary>
        void Journey(int id, ref Pilot p, ref Body b, bool think)
        {
            if (p.Far && !think) return;
            if (p.Wait > 0)
            {
                p.Wait = System.Math.Max(0, p.Wait - (p.Far ? thinkTicks : 1));
                if (p.Wait == 0)
                {
                    p.Leg = (p.Leg + 1) % (cast[p.Member].Stops.Length + 1);
                    p.Target = PickIn(StopOf(p, p.Leg), ref p.Seed);
                }
            }
            else if (think && (p.Target - b.Pos).Length < arrive * t.LeaveReach) p.Wait = Rest(ref p.Seed);
            var want = p.Wait > 0 ? Vec2.Zero : Toward(p, b, t.TripPace);
            if (p.Far)
            {
                b.Vel = want;
                if (want.Length > 1e-4f) p.Heading = p.PrevHeading = Heading.Of(want);
                return;
            }
            Steer(ref p, ref b, want);
            AddNear(id, p.Class);
        }
    }
}
