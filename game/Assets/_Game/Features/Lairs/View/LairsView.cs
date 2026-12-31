using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>The View of the bosses' lairs (docs/design/03-universe-zones.md → Lairs): the ships of a lair (LairsView.Ships.cs), its mines (<see cref="LairMines"/>), its storm (<see cref="LairStorm"/>), the words for the player (<see cref="LairLine"/>)
    /// and what the HUD's shield shows inside a storm. Guns, hits, labels, wrecks and explosions are the fighting feature's, as for every enemy. Reads the Sim afresh every frame; in a system without a lair it does nothing.</summary>
    [DefaultExecutionOrder(116)]
    public sealed partial class LairsView : MonoBehaviour
    {
        public const string Models = "LairModels";

        sealed class Place { public LairMines Mines; public LairStorm Storm; }

        ViewContext view;
        ModelSet set;
        LairLook look;
        ShipSpeeds speeds;
        HeightTuning heights;
        float taken;   // how near its boss a drone is taken in (data/lairtuning.json escortGap)
        LairLine line;
        Shader markShader, stormShader;
        Simulation drawn;
        bool inStorm;
        readonly Dictionary<string, LairPlan> plans = new Dictionary<string, LairPlan>();
        readonly Dictionary<int, Place> places = new Dictionary<int, Place>();

        public LairLine Line => line;
        /// <summary>The mines and the storm drawn for a lair's entity, or null (the tests and the pictures).</summary>
        public LairMines MinesOf(int lair) => places.TryGetValue(lair, out var p) ? p.Mines : null;
        public LairStorm StormOf(int lair) => places.TryGetValue(lair, out var p) ? p.Storm : null;
        /// <summary>Lairs that have something made for them (the tests).</summary>
        public int Places => places.Count;

        public static LairsView Start(ViewContext view)
        {
            var self = new GameObject("Lairs").AddComponent<LairsView>();
            self.view = view;
            self.set = Resources.Load<ModelSet>(Models);
            self.markShader = Resources.Load<Shader>("LairMark");
            self.stormShader = Resources.Load<Shader>("LairStorm");
            if (!self.set || !self.markShader || !self.stormShader) Debug.LogError($"Lairs: Resources/{Models}.asset (run LairsSetup, Features/Lairs/Editor) or a shader is missing");
            var tuning = LairTuning.Of(view.Data);
            self.look = tuning.Look; self.taken = tuning.EscortGap;
            self.speeds = new ShipSpeeds(view.Data);
            self.heights = HeightTuning.Of(view.Data);
            foreach (var p in view.Data.Get(LairPlan.Topic())) self.plans[p.Id] = p;
            self.line = new LairLine(view.Hud, self.transform);
            view.Hud.Halt(HudSlots.Shield, InStorm);
            view.Driver.Ticked += self.Seen;
            self.Draw();
            return self;
        }

        /// <summary>The player's ship is inside a storm: the rule of the Sim's LairHazards, asked of its state.</summary>
        static bool InStorm(Simulation sim, int player)
        {
            var world = sim.World;
            var lairs = world.Find<Lair>();
            if (lairs == null || lairs.Count == 0 || !world.Bodies.Has(player)) return false;
            for (int id = 1; id < world.NextId; id++)
                if (lairs.Has(id) && lairs.Get(id).Storm > 0f && (world.Bodies.Get(player).Pos - lairs.Get(id).At).Length <= lairs.Get(id).Storm) return true;
            return false;
        }

        void LateUpdate() => Draw();

        /// <summary>One frame of drawing (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim != drawn) { Clear(); drawn = sim; }   // another game: nothing of the last one stays
            var lairs = sim?.World.Find<Lair>();
            if (lairs == null || lairs.Count == 0 || !set) return;
            var world = sim.World;
            var now = sim.Tick + view.Driver.Alpha;
            for (int id = 1; id < world.NextId; id++) if (lairs.Has(id)) DrawPlace(id, lairs.Get(id), now);
            DrawShips(sim, lairs, now);
            DrawSilk(sim, lairs, now);
            DrawShouts(sim, lairs, now);
            DrawBreaths(sim, lairs, now);
            var inside = InStorm(sim, view.Player);
            if (inside && !inStorm) line.Say(LairLine.StormText, Palette.Amber, now + look.LineSeconds * Simulation.TickRate);
            inStorm = inside;
            line.Draw(now);
        }

        void DrawPlace(int id, in Lair l, float now)
        {
            if (!plans.TryGetValue(l.Id, out var plan)) return;
            var near = (SimSpace.ToSim(view.Camera.Focus) - l.At).Length <= plan.Reach + look.Reach;
            if (!places.TryGetValue(id, out var place))
            {
                if (!near) return;   // made only once the camera is near
                places[id] = place = new Place();
                var mine = plan.Mines == null ? null : set.Find(LairMines.Model);
                if (mine) place.Mines = new LairMines(transform, mine, markShader, look, plan.Mines, heights.Player);
                if (plan.Storm > 0f) place.Storm = new LairStorm(transform, stormShader, look, heights.Player);
            }
            if (!near) { place.Mines?.Hide(); place.Storm?.Hide(); return; }
            place.Mines?.Draw(l, now, view.Driver.Alpha);
            place.Storm?.Draw(l, now);
        }

        /// <summary>The events of a tick: a mine went off, a boss fell.</summary>
        void Seen(Simulation sim)
        {
            var events = sim.Events.Items;
            for (int i = 0; i < events.Length; i++)
            {
                Cried(sim, events[i]);
                Breathed(sim, events[i]);
                if (events[i].Type == LairsFeature.Blast) Blast(sim, events[i]);
                else if (events[i].Type == LairsFeature.Fell) Fell(sim, events[i]);
                else if (events[i].Type == LairsFeature.Torn) line.Say(LairLine.TornText, Palette.Good, sim.Tick + look.LineSeconds * Simulation.TickRate);
                else if (events[i].Type == LairsFeature.Spun) line.Say(LairLine.SpunText, Palette.Amber, sim.Tick + look.LineSeconds * Simulation.TickRate);
                else if (events[i].Type == LairsFeature.Called) line.Say(LairLine.SpireText, Palette.Amber, sim.Tick + look.LineSeconds * Simulation.TickRate);
            }
        }

        void Blast(Simulation sim, in GD.Core.Sim.Event e)
        {
            var lairs = sim.World.Find<Lair>();
            if (lairs != null && lairs.Has(e.Entity) && plans.TryGetValue(lairs.Get(e.Entity).Id, out var plan) && plan.Mines != null)
                view.Blasts.Add(LairPlace.Under(e.Point, look.MineHeight, heights.Player), plan.Mines.Blast, sim.Tick);
        }

        void Fell(Simulation sim, in GD.Core.Sim.Event e)
        {
            if (!looks.TryGetValue(e.Other, out var boss)) return;
            foreach (var pair in looks)   // the drones die with her
                if (pair.Value.Lair == boss.Lair && pair.Value.Role is LairRole.Drone or LairRole.Spire && !sim.World.Alive(pair.Key) && view.Bodies.Of(pair.Key) is { } drone) view.Blasts.Add(drone.position, pair.Value.Role == LairRole.Spire ? SpireBurst : DroneBurst, sim.Tick, hurts: false);
            var plan = sim.World.Find<Lair>() is { } all && all.Has(boss.Lair) && plans.TryGetValue(all.Get(boss.Lair).Id, out var found) ? found : null;
            line.Say(LairLine.Fallen(view.Hud.FoeName?.Invoke(boss.Foe) ?? boss.Foe, (long)e.Value, plan != null && e.Value > 0 ? plan.Antimatter : 0, plan?.Poster != null), Palette.GoldText, sim.Tick + look.LineSeconds * Simulation.TickRate);
        }

        void Clear()
        {
            foreach (var p in places.Values) { p.Mines?.Destroy(); p.Storm?.Destroy(); }
            places.Clear();
            ClearShips();
            ClearVoices();
            ClearBreaths();
            line?.Stop();
            inStorm = false;
        }

        void OnDestroy()
        {
            if (view == null) return;
            if (view.Driver) view.Driver.Ticked -= Seen;
            Clear();
            line?.Destroy();
        }
    }
}
