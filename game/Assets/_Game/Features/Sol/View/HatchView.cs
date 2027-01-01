using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The ships that rise out of a station's deck and sink into it (docs/design/03-universe-zones.md → Earth Station; data/hatch.json). Each station whose model has an opening gets its <see cref="HatchField"/>. How far a
    /// traffic ship is, is read from the Sim (<see cref="Pilots.Ride"/>); the player's own new ship rises by the clock of the Sim's ticks while the Sim has it at its place all the time, so steering
    /// works from the first moment and the View only catches up. The Sim knows no height: this lifts the drawn models (<see cref="BodyViews.Shift"/>).</summary>
    public sealed class HatchView
    {
        /// <summary>A new ship of the player's farther than this (cells) from the opening is simply there: the way would be too long for the time it has.</summary>
        public const float Reach = 30f;

        readonly ViewContext view;
        readonly HatchTuning t;
        readonly Dictionary<int, HatchField> fields = new Dictionary<int, HatchField>();   // by the station's entity

        Simulation seen;
        string flown;
        bool waiting;
        float start = -1f;   // ticks; below 0: the player's ship is not rising

        /// <summary>Whether the player's new ship rises. Off in the editor's pictures and tests, which step the clock by hand and want the ship at its place; those of the rise switch it on.</summary>
        public static bool Rises { get => rises ?? Application.isPlaying; set => rises = value; }
        static bool? rises;

        public HatchView(ViewContext view)
        {
            this.view = view; t = HatchTuning.Of(view.Data);
            view.Loss.Happened += _ => { waiting = Rises; start = -1f; };
        }

        /// <summary>The player's ship is on its way up, or under the deck until the screen over the game is closed.</summary>
        public bool Rising => waiting || start >= 0f;

        public HatchField FieldOf(int station) => fields.TryGetValue(station, out var f) ? f : null;

        /// <summary>The station was drawn: it gets its field when its model has an opening.</summary>
        public void Add(int station, GameObject model)
        {
            var field = HatchField.Of(model);
            if (field != null) fields[station] = field; else fields.Remove(station);
        }

        /// <summary>The ship is inside a station, under its deck.</summary>
        public bool Under(Transform model)
        {
            foreach (var f in fields.Values)
                if (f.Alive && model.position.y < f.Middle.y && Flat(model.position - f.Middle) < f.Radius) return true;
            return false;
        }

        /// <summary>One frame, after the ships were placed and turned.</summary>
        public void Draw(Simulation sim)
        {
            var now = sim.Tick + view.Driver.Alpha;
            var busy = Traffic(sim);
            Player(sim, now, busy);
            foreach (var f in fields.Values) if (f.Alive) f.Show();
        }

        /// <summary>The traffic in the openings; true when there is any.</summary>
        bool Traffic(Simulation sim)
        {
            var pilots = sim.World.Find<Pilot>();
            var busy = false;
            for (int id = 1; pilots != null && id < sim.World.NextId; id++)
            {
                if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traffic || !view.Bodies.Of(id)) continue;
                ref var p = ref pilots.Get(id);
                var ride = Pilots.Ride(t, p);
                var field = ride >= 0f ? Nearest(SimSpace.ToWorld(sim.World.Bodies.Get(id).Pos)) : null;
                if (field == null) { view.Bodies.Shift(id, Vector3.zero); continue; }
                busy = true;
                ride = Mathf.Max(0f, ride - (1f - view.Driver.Alpha) * Simulation.Dt);
                Use(field, ride);
                var climb = (ride - t.Lead) / t.Climb;
                Put(sim, id, field, p.Mode == Pilot.Leaving ? climb : 1f - climb);
            }
            return busy;
        }

        void Use(HatchField field, float seconds) => field.Use(Mathf.Clamp01(seconds / t.Open), Mathf.Clamp01((seconds - t.Ride) / t.Close));

        /// <summary>Draws the ship where it is after <paramref name="u"/> of its climb.</summary>
        void Put(Simulation sim, int id, HatchField field, float u)
        {
            var place = SimSpace.Drawn(sim.World.Bodies.Get(id), view.Driver.Alpha);
            place.y = view.Bodies.HeightOf(id);
            if (u >= 1f) { view.Bodies.Shift(id, Vector3.zero); return; }
            view.Bodies.Shift(id, HatchPath.At(field.Middle, place, t.Deep, u) - place);
            var model = view.Bodies.Of(id);
            model.rotation = HatchPath.Turn(field.Middle, place, t.Deep, u, model.rotation);
        }

        /// <summary>A new ship of the player's at a station: it waits under the deck while a screen covers the game or its old ship still bursts, then rises once. When another ship is in the opening at that moment it is simply there.</summary>
        void Player(Simulation sim, float now, bool busy)
        {
            var me = view.Player;
            if (!Rises || !sim.World.Ships.Has(me) || !sim.World.Bodies.Has(me)) { Stand(); seen = sim; return; }
            var cls = sim.World.Ships.Get(me).Class;
            if (sim != seen) { waiting = sim.Tick <= Simulation.TickRate; start = -1f; }
            else if (cls != flown) { waiting = true; start = -1f; }
            seen = sim; flown = cls;
            if (!Rising) return;
            var at = SimSpace.ToWorld(sim.World.Bodies.Get(me).Pos);
            var field = Nearest(at);
            if (field == null)
            {
                if (sim.Tick < 2 && AtOpening(sim)) view.Bodies.Shift(me, Vector3.down * 5000f);   // the station is made in the first tick: nobody sees the ship until then
                else Stand();
                return;
            }
            if (waiting)
            {
                if (Flat(at - field.Middle) > Reach) { Stand(); return; }
                if (view.Loss.Open || !string.IsNullOrEmpty(view.ScreenNow?.Invoke())) { Put(sim, me, field, 0f); return; }
                if (busy) { Stand(); return; }
                waiting = false; start = now;
            }
            var seconds = (now - start) / Simulation.TickRate;
            if (seconds < 0f || seconds >= t.Use) { Stand(); return; }   // the clock went back, or the field has closed
            Use(field, seconds);
            Put(sim, me, field, (seconds - t.Lead) / t.Climb);
        }

        void Stand()
        {
            waiting = false; start = -1f;
            view.Bodies.Shift(view.Player, Vector3.zero);
        }

        /// <summary>The system has a station with an opening within reach of the player.</summary>
        bool AtOpening(Simulation sim)
        {
            var system = SolFeature.Of(sim);
            if (system == null) return false;
            foreach (var s in system.Stations) if (t.Has(s.Model) && (s.At - sim.World.Bodies.Get(view.Player).Pos).Length <= Reach) return true;
            return false;
        }

        HatchField Nearest(Vector3 at)
        {
            HatchField best = null;
            foreach (var f in fields.Values) if (f.Alive && (best == null || Flat(at - f.Middle) < Flat(at - best.Middle))) best = f;
            return best;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
