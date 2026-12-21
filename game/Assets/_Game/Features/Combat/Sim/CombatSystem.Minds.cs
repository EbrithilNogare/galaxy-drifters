using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What an enemy does (docs/design/03-universe-zones.md → Enemy states), one state machine for every ship of data/foes.json, whatever its faction: <b>Patrol</b> (the feature that flies it moves it
    /// round its home), <b>Alert</b> (<see cref="Fighter.Alert"/>: its sensors see a ship in a hostile zone; for <see cref="CombatTuning.AlertSeconds"/>, the View marks it), <b>Attack</b> (<see cref="Fighter.Angry"/>: it follows
    /// the ship, <see cref="Npc.Follow"/>, and fires) and back to Patrol when the ship is gone, has been beyond <see cref="CombatTuning.EnemyForgets"/> for <see cref="CombatTuning.ForgetSeconds"/>, or is in a safe zone.
    /// The zone's rule is Core's <see cref="Place"/> of the ship seen: hostile, sight starts the Alert; neutral (Frontier), only a hit starts the Attack, and only for the ship hit. Every station (Core's <see cref="Dock"/>)
    /// has a safe zone, <see cref="CombatTuning.SafeMargin"/> beyond its circle: no beam burns from or into it, a press on Fire there is refused (<see cref="Fighter.Refused"/>), and an enemy hunting a ship that enters it
    /// stops there and goes back to patrol. An enemy whose <see cref="Npc.Asleep"/> is set looks at nothing until it is hit. Outside a hostile zone nothing is looked at: an enemy thinks only of the ship it already fights. A ship in a zone whose weapons are locked neither fires nor is fired at.</summary>
    public sealed partial class CombatSystem
    {
        Store<Place> places;
        Vec2[] safeAt = new Vec2[2];
        float[] safeRadius = new float[2];
        int safeCount;
        /// <summary>The ships an enemy may see this tick: in a hostile zone, alive, outside every safe zone.</summary>
        int[] watched = new int[2];
        int watchedCount;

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
            watchedCount = 0;
            if (places == null) return;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !places.Has(id) || !places.Get(id).Hostile || places.Get(id).Locked || !world.Bodies.Has(id) || !fighters.Has(id) || fighters.Get(id).Hp <= 0) continue;
                if (Safe(world.Bodies.Get(id).Pos)) continue;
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
        void Think(World world, int id, ref Fighter f, Vec2 here)
        {
            if (world.Npcs.Get(id).Asleep) { f.Alert = 0; return; }   // asleep (Core's Npc.Asleep): it sees nothing until a hit, or the feature that flies it, wakes it
            if (f.Angry)
            {
                var hunted = world.Npcs.Get(id).Follow;
                if (world.Bodies.Has(hunted) && Safe(world.Bodies.Get(hunted).Pos)) { Calm(world, id, ref f); return; }   // the hunt stops at the safe zone's rim: back to patrol
                Forget(world, id, ref f, here);
                return;
            }
            var seen = watchedCount == 0 ? 0 : Seen(world, here, f.Sensors);
            if (seen == 0) { f.Alert = 0; return; }
            if (++f.Alert <= alertTicks) return;   // the beat between seeing and attacking
            Attack(world, id, seen, ref f);
        }

        /// <summary>The nearest watched ship inside the sensors' range, or 0.</summary>
        int Seen(World world, Vec2 here, float sensors)
        {
            int best = 0;
            var bestDistance = sensors * sensors;
            for (int i = 0; i < watchedCount; i++)
            {
                var d = world.Bodies.Get(watched[i]).Pos - here;
                var d2 = d.X * d.X + d.Y * d.Y;
                if (d2 <= bestDistance) { best = watched[i]; bestDistance = d2; }
            }
            return best;
        }

        /// <summary>The enemy turns on that ship: it follows it at <see cref="CombatTuning.KeepShare"/> of its reach and fires.</summary>
        void Attack(World world, int id, int enemy, ref Fighter f)
        {
            if (!f.Angry) f.Away = 0;
            f.Angry = true; f.Alert = 0; f.Target = enemy; f.Firing = true;
            ref var n = ref world.Npcs.Get(id);
            n.Follow = enemy; n.Keep = f.Keep > 0 ? f.Keep : range * t.KeepShare;
            n.Asleep = false;   // a hit wakes it
        }

        /// <summary>An angry NPC calms down when the one it follows is gone, or has been beyond forgetting range for <see cref="CombatTuning.ForgetSeconds"/> in a row (and everyone else stays calm).
        /// Returns whether it still hunts.</summary>
        bool Forget(World world, int id, ref Fighter f, Vec2 here)
        {
            var hunted = world.Npcs.Get(id).Follow;
            if (world.Alive(hunted) && world.Bodies.Has(hunted))
            {
                if ((world.Bodies.Get(hunted).Pos - here).Length <= forgets) { f.Away = 0; return true; }
                if (++f.Away < forgetTicks) return true;
            }
            Calm(world, id, ref f);
            return false;
        }

        void Calm(World world, int id, ref Fighter f)
        {
            f.Angry = false; f.Target = 0; f.Away = 0; f.Alert = 0;
            StopBeam(ref f);
            if (world.Npcs.Has(id)) { ref var n = ref world.Npcs.Get(id); n.Follow = 0; n.Keep = 0; }
        }
    }
}
