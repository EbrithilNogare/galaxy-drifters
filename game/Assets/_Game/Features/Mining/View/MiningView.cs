using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Mining.Sim;
using UnityEngine;

namespace GD.Features.Mining.View
{
    /// <summary>Mining's View: draws every ore rock of the Sim (an entity with a body, so <see cref="BodyViews"/> moves it) with its veins glowing in the mineral's colour
    /// (data/resources.json), turns it slowly, and plays the pickup (docs/design/02-resources.md → Pickup animation): the glowing ore leaves the veins and flows to the
    /// ship, then the empty rock breaks apart and fades. The break-up is timed by the Sim's own ticks (<see cref="Pickup.Taken"/>), so it holds still when the clock does.
    /// Only rocks near the ship (<see cref="MiningTuning.Near"/> cells) or in its queue are made and shown: the ore field has a hundred rocks over the whole system. The rocks the ship is flying to get four orange
    /// corners (<see cref="Brackets"/>). Reads the Sim afresh every frame. Also the cargo bar of the HUD: it puts the number on <see cref="ViewContext.Hud"/>.</summary>
    [DefaultExecutionOrder(125)]
    public sealed class MiningView : MonoBehaviour
    {
        public const string Models = "MiningModels";

        ViewContext view;
        ModelSet set;
        PickupTuning pickup;
        MiningTuning tuning;
        Brackets brackets;
        readonly Dictionary<int, RockView> rocks = new Dictionary<int, RockView>();

        public int Rocks => rocks.Count;
        public Brackets Marks => brackets;
        /// <summary>The clock of the corners' snap, in seconds: real time unless a picture or a test sets it.</summary>
        public float? PoseTime { get; set; }
        readonly List<int> asked = new List<int>();
        /// <summary>Rocks the Sim refused because the hold was full (its <see cref="Sim.Mining.Full"/> event, caught after every tick), and when (the corners' clock): their corners flash red for a while.</summary>
        readonly Dictionary<int, float> refused = new Dictionary<int, float>();
        readonly List<int> refusedNow = new List<int>();
        /// <summary>The ship's half length on the plane, by the model it was measured on (measured once per model, not every frame).</summary>
        Transform measured;
        float halfLength;
        readonly List<int> over = new List<int>();
        Color32 fullColour;

        /// <summary>The rocks refused in the last <see cref="MiningTuning.FullSeconds"/>.</summary>
        public int Refused => refused.Count;

        public static MiningView Start(ViewContext view)
        {
            var self = new GameObject("Mining").AddComponent<MiningView>();
            self.view = view;
            self.pickup = PickupTuning.Of(view.Data);
            self.tuning = MiningTuning.Of(view.Data);
            self.brackets = Brackets.Create(self.tuning);
            ColorUtility.TryParseHtmlString(self.tuning.Full, out var full);
            self.fullColour = full;
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"Mining: Resources/{Models}.asset is missing: run ProjectSetup (Editor/MiningSetup)");
            view.Hud.Stat(HudSlots.Cargo, Cargo);
            foreach (var field in view.Data.Get(OreField.Topic())) view.Hud.Field(new FieldSketch(field.System, field.Ores));   // the Map colours the rocks by their ore
            view.Driver.Ticked += self.Tick;
            self.Draw();
            return self;
        }

        /// <summary>The cargo bar: what the hold holds and how much it can.</summary>
        static (float, float)? Cargo(Simulation sim, int player)
        {
            var holds = sim.World.Find<Hold>();
            if (holds == null || !holds.Has(player)) return null;
            ref var hold = ref holds.Get(player);
            return (hold.Items.Total, hold.Capacity);
        }

        void LateUpdate() => Draw();

        void OnDestroy() { if (view?.Driver) view.Driver.Ticked -= Tick; }

        /// <summary>After every tick: the pickups the Sim refused to the player's ship this tick (the hold was full).</summary>
        void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
                if (e.Type == Sim.Mining.Full && e.Entity == view.Player && !refusedNow.Contains(e.Other)) refusedNow.Add(e.Other);
        }

        /// <summary>One frame of drawing (the editmode tests call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null || !set) return;
            var store = sim.World.Find<Rock>();
            var now = sim.Tick + view.Driver.Alpha;
            var ship = view.Bodies.Of(view.Player);
            var here = sim.World.Bodies.Has(view.Player) ? sim.World.Bodies.Get(view.Player).Pos : Vec2.Zero;
            Asked(sim);
            var clock = PoseTime ?? Time.unscaledTime;
            var holds = sim.World.Find<Hold>();
            var isFull = holds != null && holds.Has(view.Player) && holds.Get(view.Player).Items.Total >= holds.Get(view.Player).Capacity;
            foreach (var id in refusedNow) refused[id] = clock;
            refusedNow.Clear();
            for (int id = 1; store != null && id < sim.World.NextId; id++)
            {
                if (!store.Has(id)) continue;
                var near = (sim.World.Bodies.Get(id).Pos - here).Length <= tuning.Near || asked.Contains(id);
                if (!rocks.TryGetValue(id, out var rock) || !rock.Alive)
                {
                    if (!near) continue;   // far away: nothing is made for it
                    var made = Make(id, store.Get(id));
                    if (made == null) continue;
                    rocks[id] = rock = made;
                }
                if (rock.Root.gameObject.activeSelf != near) rock.Root.gameObject.SetActive(near);
                if (!near) continue;
                var taken = sim.World.Pickups.Has(id) ? sim.World.Pickups.Get(id).Taken : 0;
                rock.Update(now, taken == 0 ? -1f : (now - taken) / sim.World.Pickups.Get(id).Ticks(pickup), ship ? ship.position : rock.Root.position);
            }
            Mark(sim, store, clock);
            Full(ship, isFull, clock);
        }

        /// <summary>While the hold is full, "HOLD FULL" under the ship in the warning colour; it blinks while a refusal is fresh.</summary>
        void Full(Transform ship, bool isFull, float clock)
        {
            var cam = view.Camera.Camera;
            if (!isFull || !ship || !cam) { brackets.Tag(null, default, 0, 0, default); return; }
            var fresh = false;
            foreach (var at in refused.Values) if (clock - at < tuning.FullSeconds) fresh = true;
            var c = fresh && Mathf.Repeat(clock * 6f, 1f) < 0.5f ? (Color32)Color.white : fullColour;
            var a = cam.WorldToScreenPoint(ship.position);
            if (measured != ship) { measured = ship; halfLength = ModelParts.BoundsOf(ship.gameObject).extents.z; }   // a new model (another class boarded): measured again
            var b = cam.WorldToScreenPoint(ship.position - Vector3.forward * halfLength);
            brackets.Tag("HOLD FULL", a, Mathf.Abs(a.y - b.y) + 6f, cam.pixelHeight, c);
        }

        /// <summary>The rocks the ship has been told to take, in the order of its queue (the one it flies to first).</summary>
        void Asked(Simulation sim)
        {
            asked.Clear();
            var errands = sim.World.Find<Errand>();
            if (errands == null || !errands.Has(view.Player)) return;
            ref var e = ref errands.Get(view.Player);
            for (int i = 0; i < e.Count; i++) asked.Add(e.Queue[i]);
        }

        /// <summary>The four corners on the rocks that are asked for: bright on the one flown to, dim on those waiting (<see cref="asked"/> is in queue order). Only rocks count: a wreck in the queue has its own look.</summary>
        void Mark(Simulation sim, Store<Rock> store, float clock)
        {
            brackets.Begin();
            var cam = view.Camera.Camera;
            bool first = true;
            for (int i = 0; i < asked.Count && cam; i++)
            {
                var id = asked[i];
                if (store == null || !store.Has(id) || !rocks.TryGetValue(id, out var rock) || !rock.Alive || sim.World.Pickups.Get(id).Taken != 0) continue;
                if (cam.WorldToScreenPoint(rock.Root.position).z <= 0f) continue;
                Corners(cam, id, rock, store, !first, clock);
                first = false;
            }
            over.Clear();
            foreach (var r in refused)   // a refused rock: red corners, blinking, for a while
            {
                if (clock - r.Value >= tuning.FullSeconds || clock < r.Value || store == null || !store.Has(r.Key) || !rocks.TryGetValue(r.Key, out var rock) || !rock.Alive || asked.Contains(r.Key)) { over.Add(r.Key); continue; }
                if (Mathf.Repeat((clock - r.Value) * 6f, 1f) >= 0.6f) continue;
                Corners(cam, r.Key, rock, store, false, clock, fullColour);
            }
            foreach (var id in over) refused.Remove(id);
            brackets.End();
        }

        void Corners(Camera cam, int id, RockView rock, Store<Rock> store, bool queued, float clock, Color32? tint = null)
        {
            var centre = rock.Root.position;
            var a = cam.WorldToScreenPoint(centre);
            if (a.z <= 0f) return;
            var reach = store.Get(id).Cells * 0.5f * 1.15f;
            var b = cam.WorldToScreenPoint(centre + cam.transform.right * reach);
            var c = cam.WorldToScreenPoint(centre + cam.transform.up * reach);
            brackets.Show(id, a, Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(c.y - a.y)), cam.pixelHeight, queued, clock, tint);
        }

        RockView Make(int id, in Rock data)
        {
            var resource = Resource.Find(view.Data, data.Ore);
            var cells = Mathf.Clamp(Mathf.RoundToInt(data.Cells), 2, 4);   // the three models: 2, 3 and 4 cells across
            var model = set.Find($"ore_{resource.Look}_{cells}");
            if (!model) { Debug.LogError($"Mining: no model ore_{resource.Look}_{cells} in {Models}"); return null; }
            ColorUtility.TryParseHtmlString(resource.Color, out var glow);
            var rock = RockView.Create(id, model, glow, set.Find("piece_ore"), new[] { set.Find("stone_a"), set.Find("stone_b"), set.Find("stone_c") });
            view.Bodies.Add(id, rock.Root.gameObject, HeightTuning.Of(view.Data).Rock);
            return rock;
        }
    }
}
