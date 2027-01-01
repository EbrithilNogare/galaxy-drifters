using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What an enemy does (docs/design/03-universe-zones.md → Enemy states), one state machine for every ship of data/foes.json, whatever its faction: <b>Patrol</b> (the feature that flies it moves it
    /// round its home), <b>Alert</b> (<see cref="Fighter.Alert"/>: its sensors see a ship in a hostile zone; for <see cref="CombatTuning.AlertSeconds"/>, the View marks it), <b>Attack</b> (<see cref="Fighter.Angry"/>: it follows
    /// the ship, <see cref="Npc.Follow"/>, and fires) and back to Patrol when the ship is gone, has been beyond <see cref="CombatTuning.EnemyForgets"/> for <see cref="CombatTuning.ForgetSeconds"/>, or is in a safe zone.
    /// The zone's rule is Core's <see cref="Place"/> of the ship seen: hostile, sight starts the Alert; neutral (Frontier), only a hit starts the Attack, and only for the ship hit. Every station (Core's <see cref="Dock"/>)
    /// has a safe zone, <see cref="CombatTuning.SafeMargin"/> beyond its circle: no beam burns from or into it, a press on Fire there is refused (<see cref="Fighter.Refused"/>), and an enemy hunting a ship that enters it
    /// stops there and goes back to patrol. An enemy whose <see cref="Npc.Asleep"/> or <see cref="Npc.Silent"/> is set looks at nothing until it is hit; one with <see cref="Npc.Guard"/> looks in every zone; one told so by its group (<see cref="ShipEvents.Alarm"/>) attacks at once. Outside a hostile zone nothing else is looked at: an enemy thinks only of the ship it already fights. A ship in a zone whose weapons are locked neither fires nor is fired at.</summary>
    public sealed partial class CombatSystem
    {
        Store<Place> places;
        Vec2[] safeAt = new Vec2[2];
        float[] safeRadius = new float[2];
        int safeCount;
        /// <summary>The ships an enemy may see this tick: in a hostile zone, alive, outside every safe zone.</summary>
        int[] watched = new int[2];
        int watchedCount;
        /// <summary>The ships a guard (Core's <see cref="Npc.Guard"/>) may see: the same, whatever the zone's rule.</summary>
        int[] open = new int[2];
        int openCount;

        /// <summary>Once a tick, before anyone fires: the safe zones round the stations and the ships the enemies look for. Allocates nothing once the arrays are big enough.</summary>
        void Survey(World world)
        {
            places = world.Find<Place>();
            safeCount = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Docks.Has(id) || !world.Bodies.Has(id)) continue;
                if (safeCount == safeAt.Length) { Array.Resize(ref safeAt, safeCount * 2); Array.Resize(ref safeRadius, safeCount * 2); }
                safeAt[safeCount] = world.Bodies.Get(id).Pos; safeRadius[safeCount++] = world.Docks.Get(id).Radius + safeMargin;
            }
            watchedCount = openCount = 0;
            if (places == null) return;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !places.Has(id) || places.Get(id).Locked || !world.Bodies.Has(id) || !fighters.Has(id) || fighters.Get(id).Hp <= 0) continue;
                if (Safe(world.Bodies.Get(id).Pos)) continue;
                if (openCount == open.Length) Array.Resize(ref open, openCount * 2);
                open[openCount++] = id;
                if (!places.Get(id).Hostile) continue;
                if (watchedCount == watched.Length) Array.Resize(ref watched, watchedCount * 2);
                watched[watchedCount++] = id;
            }
        }

        /// <summary>Inside the safe zone of a station.</summary>
        bool Safe(Vec2 pos)
        {
            for (int i = 0; i < safeCount; i++)
                if ((pos - safeAt[i]).Length <= safeRadius[i]) return true;
            return false;
        }

        bool ZoneLocked(int id) => places != null && places.Has(id) && places.Get(id).Locked;

        /// <summary>Whether a beam from <paramref name="shooter"/> (at <paramref name="at"/>) to <paramref name="target"/> may not burn: either is in a safe zone or in a zone whose weapons are locked.</summary>
        bool Locked(World world, int shooter, Vec2 at, int target) =>
            Safe(at) || (world.Bodies.Has(target) && Safe(world.Bodies.Get(target).Pos)) || ZoneLocked(shooter) || ZoneLocked(target);

        /// <summary>One tick of an enemy's mind (see the class).</summary>
        void Think(Simulation sim, int id, ref Fighter f, Vec2 here)
        {
            var world = sim.World;
            ref readonly var mind = ref world.Npcs.Get(id);
            if ((mind.Asleep || mind.Silent) && f.Angry) { Calm(world, id, ref f); return; }   // whoever flies it called it off
            if (mind.Asleep || mind.Silent) { f.Alert = 0; return; }   // asleep or silent (Core's Npc.Asleep, Npc.Silent): it sees nothing until a hit, or the feature that flies it, wakes it
            if (f.Angry)
            {
                var hunted = world.Npcs.Get(id).Follow;
                if (Cloaked.Is(world, hunted) && !f.Hears || world.Bodies.Has(hunted) && Safe(world.Bodies.Get(hunted).Pos)) { Calm(world, id, ref f); return; }   // the hunt stops at the safe zone's rim or when the ship is gone from sight: back to patrol
                if (Forget(world, id, ref f, here)) { Close(world, id, f, here); Count(sim, id, ref f); }
                return;
            }
            var seen = mind.Guard ? Seen(world, open, openCount, here, f) : Seen(world, watched, watchedCount, here, f);
            if (seen == 0) { f.Alert = 0; War(world, id, ref f, here, sim.Tick); return; }
            if (++f.Alert <= (Combat.Warns(world, seen, foes[mind.FoeId]) ? warnTicks : alertTicks)) return;   // the beat between seeing and attacking
            Attack(world, id, seen, ref f);
        }

        /// <summary>The nearest watched ship inside the sensors' range, or 0.</summary>
        static int Seen(World world, int[] ships, int count, Vec2 here, in Fighter f)
        {
            int best = 0;
            var bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (Cloaked.Is(world, ships[i]) && !f.Hears) continue;
                var d = world.Bodies.Get(ships[i]).Pos - here;
                var d2 = d.X * d.X + d.Y * d.Y;
                var reach = Senses(world, ships[i], f);
                if (d2 <= reach * reach && d2 <= bestDistance) { best = ships[i]; bestDistance = d2; }
            }
            return best;
        }

        /// <summary>From how far (cells) it finds that ship now.</summary>
        static float Senses(World world, int ship, in Fighter f)
        {
            if (f.Hears) return f.Sensors * Noise.Of(world, ship);
            var reach = world.Conditions.Has(ship) ? f.Sensors * world.Conditions.Get(ship).Sensors : f.Sensors;   // a dark system: they see it from nearer
            reach *= Perks.Of(world, ship, Perk.Hidden) * LightsOut.Of(world, ship);
            if (world.Stats.Has(ship)) reach *= 1f - world.Stats.Get(ship).Dim;   // a Lightless Drive
            return f.Wake ? reach * Noise.Of(world, ship) : reach;
        }

        /// <summary>One that hunts by the engines keeps a ship it hunts from this many times as far as it would find it: who lies still long enough is lost.</summary>
        const float WakeKeeps = 1.5f;

        /// <summary>The enemy turns on that ship: it follows it at <see cref="CombatTuning.KeepShare"/> of its reach and fires.</summary>
        void Attack(World world, int id, int enemy, ref Fighter f)
        {
            var calm = !f.Angry;
            Turn(world, id, enemy, ref f);
            if (calm) Rally(world, id, enemy, 0);
        }

        /// <summary>That one ship turns on the enemy; its pack is <see cref="Attack"/>'s business.</summary>
        void Turn(World world, int id, int enemy, ref Fighter f)
        {
            if (!f.Angry) { f.Away = 0; f.Call = 0; f.Chain = 0; if (f.Lance != null) f.LanceTick = f.Lance.Start(Hunters(world, enemy)); if (f.Salvo != null) f.SalvoTick = f.Salvo.Start(Hunters(world, enemy)); }
            f.Angry = true; f.Alert = 0; f.Target = enemy; f.Firing = true;
            ref var n = ref world.Npcs.Get(id);
            n.Follow = enemy; n.Keep = f.Keep > 0 ? f.Keep : range * t.KeepShare;
            n.Asleep = n.Silent = false;   // a hit wakes it
        }

        /// <summary>A hunter gives up this many seconds of its prey's flight of the distance it keeps: whoever flies it slows down that much before it gets there, and would trail out of its own reach behind a ship it can catch.</summary>
        const float GivesUp = 2f;
        /// <summary>The least distance it goes down to, as a share of the level-1 reach.</summary>
        const float Closest = 0.3f;

        /// <summary>The distance a hunter wants to keep this tick: its own (<see cref="Fighter.Keep"/>), less the faster its prey runs from it, so a ship that runs and is slower stays under its guns. The bosses and the wanted ships hold theirs (<see cref="Foe.Stands"/>).</summary>
        void Close(World world, int id, in Fighter f, Vec2 here)
        {
            ref var n = ref world.Npcs.Get(id);
            if (!world.Ships.Has(n.Follow) || foes.TryGetValue(n.FoeId, out var foe) && foe.Stands) return;
            ref readonly var prey = ref world.Bodies.Get(n.Follow);
            var to = prey.Pos - here;
            var runs = Math.Max(0f, (prey.Vel.X * to.X + prey.Vel.Y * to.Y) / Math.Max(to.Length, 0.1f));
            n.Keep = Math.Max(Math.Min(f.Keep, range * Closest), f.Keep - runs * GivesUp);
        }

        /// <summary>How many already hunt that ship.</summary>
        int Hunters(World world, int enemy)
        {
            var n = 0;
            for (int id = 1; id < world.NextId; id++) if (fighters.Has(id) && world.Npcs.Has(id) && fighters.Get(id).Angry && fighters.Get(id).Target == enemy) n++;
            return n;
        }

        /// <summary>An angry NPC calms down when the one it follows is gone, or has been beyond forgetting range for <see cref="CombatTuning.ForgetSeconds"/> in a row (and everyone else stays calm).
        /// Returns whether it still hunts.</summary>
        bool Forget(World world, int id, ref Fighter f, Vec2 here)
        {
            var hunted = world.Npcs.Get(id).Follow;
            if (world.Alive(hunted) && world.Bodies.Has(hunted))
            {
                var reach = world.Conditions.Has(hunted) ? forgets * world.Conditions.Get(hunted).Forgets : forgets;
                if (f.Wake && world.Ships.Has(hunted)) reach = Math.Min(reach, Senses(world, hunted, f) * WakeKeeps);
                if ((world.Bodies.Get(hunted).Pos - here).Length <= reach) { f.Away = 0; return true; }
                if (++f.Away < forgetTicks) return true;
            }
            Calm(world, id, ref f);
            return false;
        }

        void Calm(World world, int id, ref Fighter f)
        {
            f.Angry = false; f.Target = 0; f.Away = 0; f.Alert = 0; f.Call = 0;
            StopBeam(ref f);
            if (world.Npcs.Has(id)) { ref var n = ref world.Npcs.Get(id); n.Follow = 0; n.Keep = 0; }
        }
    }
}
