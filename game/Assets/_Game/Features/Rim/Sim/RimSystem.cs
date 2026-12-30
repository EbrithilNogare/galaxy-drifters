using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Rim.Sim
{
    /// <summary>Runs the storm of every ship that has a circle (Core's <see cref="Place"/>, written by the feature that lays out the system): while a ship is beyond the circle it throws a rock at it every
    /// <see cref="RimTuning.HitEvery"/> seconds; the rock flies for <see cref="RimTuning.FlightSeconds"/> and lands as a <see cref="ShipEvents.Struck"/> event (entity = the ship, point = the unit vector from the ship toward where the
    /// rock came from, value = the damage). A rock whose ship is back inside when it would land is gone. Runs before whoever takes damage (Combat), so a hit is taken in the tick it lands.
    /// Nothing here uses the Sim's random: the direction of a rock is a hash of the tick and the ship, so the storm never shifts what the rest of the game draws from it.</summary>
    public sealed class RimSystem : ISystem, IHasStores
    {
        readonly RimTuning t;
        readonly int hitTicks, flightTicks, graceTicks;
        readonly float spread;
        readonly System.Collections.Generic.Dictionary<string, float> hulls = new System.Collections.Generic.Dictionary<string, float>();
        Store<Storm> storms;

        public RimSystem(DataSet data)
        {
            t = RimTuning.Of(data);
            hitTicks = Math.Max(1, Ticks(t.HitEvery)); flightTicks = Math.Max(1, Ticks(t.FlightSeconds)); graceTicks = Ticks(t.GraceSeconds);
            spread = t.SpreadDegrees * (MathF.PI / 180f);
            foreach (var c in data.Get(Ships.Topic())) hulls[c.Id] = c.Hull;
        }

        static int Ticks(float seconds) => (int)(seconds * Simulation.TickRate + 0.5f);

        public void AddStores(World world)
        {
            if (storms != null) throw new InvalidOperationException("this RimSystem already belongs to a Simulation: make one per Simulation (RimFeature.Systems)");
            storms = world.AddStore<Storm>(Storm.Hash, Storm.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var places = world.Find<Place>();
            if (places == null) return;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !world.Bodies.Has(id) || !places.Has(id)) continue;
                if (!storms.Has(id)) storms.Set(id, new Storm { Rocks = new Falling[t.MaxRocks] });
                Step(sim, id, ref storms.Get(id), places.Get(id), world.Bodies.Get(id).Pos);
            }
        }

        void Step(Simulation sim, int id, ref Storm s, in Place place, Vec2 pos)
        {
            var off = pos - place.Middle;
            var d = off.Length;
            var outside = place.Radius > 0f && d > place.Radius + t.Edge;   // past the dead zone: a ship put on the circle (Place.Inside) is never counted out
            s.Beyond = outside ? (d - place.Radius) / place.Radius : 0f;
            if ((pos - s.Was).Length > RimTuning.Leap) s.Deepest = 0f;   // it did not fly back
            s.Was = pos;
            if (outside) s.Deepest = MathF.Max(s.Deepest, d - place.Radius);

            // landing: a rock counts down and hits if the ship is still outside, else it is gone
            for (int i = 0; i < s.Rocks.Length; i++)
            {
                ref var r = ref s.Rocks[i];
                if (r.Left <= 0) continue;
                if (--r.Left > 0) continue;
                if (!outside) { r = default; continue; }
                s.Landed++; s.LastAngle = r.Angle; s.LastDamage = r.Damage;
                sim.Emit(new Event(ShipEvents.Struck, id, 0, new Vec2(MathF.Cos(r.Angle), MathF.Sin(r.Angle)), r.Damage));
                r = default;
            }

            if (!outside)
            {
                if (s.Outside > 0 && ++s.Away >= graceTicks)
                {
                    if (s.Deepest >= t.FarCells) sim.Emit(new Event(RimFeature.Survived, id, 0, pos, s.Deepest));
                    s.Outside = 0; s.Away = 0; s.Deepest = 0f;
                }
                return;
            }
            if (s.Outside == 0) s.Wait = hitTicks;   // a fresh crossing: the first rock comes a moment later
            s.Outside++; s.Away = 0;
            if (--s.Wait > 0) return;
            s.Wait = hitTicks;
            for (int i = 0; i < s.Rocks.Length; i++)
            {
                ref var r = ref s.Rocks[i];
                if (r.Left > 0) continue;
                var from = MathF.Atan2(off.Y, off.X) + spread * Unit(sim.Tick, id);   // out from the star, a little to either side
                r = new Falling { Left = flightTicks, Total = flightTicks, Angle = from, Damage = t.Dps(Points(sim.World, id), d - place.Radius) * t.HitEvery * Perks.Of(sim.World, id, Perk.Rim) };
                break;   // no free place: the cap is a hard one, the throw is skipped
            }
        }

        /// <summary>The ship's points: the hull of its class (data/ships.json) plus the shield its fitted modules give (Core's <see cref="ShipStats"/>, written by the fitting feature). A game without the fitting feature has no stats here: the hull alone counts.</summary>
        float Points(World world, int id)
        {
            var hull = world.Ships.Get(id).Class != null && hulls.TryGetValue(world.Ships.Get(id).Class, out var h) ? h : 0f;
            return hull + (world.Stats.Has(id) ? world.Stats.Get(id).Shield : 0f);
        }

        /// <summary>A number from -1 to 1 that is the same for the same tick and ship on every machine (integer arithmetic only).</summary>
        static float Unit(int tick, int id)
        {
            ulong z = ((ulong)(uint)tick << 32 | (uint)id) + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (int)(z >> 40) / 8388608f - 1f;   // 24 bits: 0 to 2 in steps of 2^-23, so -1 to 1
        }
    }
}
