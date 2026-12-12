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

        public static MiningView Start(ViewContext view)
        {
            var self = new GameObject("Mining").AddComponent<MiningView>();
            self.view = view;
            self.pickup = PickupTuning.Of(view.Data);
            self.tuning = MiningTuning.Of(view.Data);
            self.brackets = Brackets.Create(self.tuning);
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"Mining: Resources/{Models}.asset is missing: run ProjectSetup (Editor/MiningSetup)");
            view.Hud.Stat(HudSlots.Cargo, Cargo);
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
                rock.Update(now, taken == 0 ? -1f : (now - taken) / pickup.BreakTicks, ship ? ship.position : rock.Root.position);
            }
            Mark(sim, store);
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
        void Mark(Simulation sim, Store<Rock> store)
        {
            brackets.Begin();
            var cam = view.Camera.Camera;
            var clock = PoseTime ?? Time.unscaledTime;
            bool first = true;
            for (int i = 0; i < asked.Count && cam; i++)
            {
                var id = asked[i];
                if (store == null || !store.Has(id) || !rocks.TryGetValue(id, out var rock) || !rock.Alive || sim.World.Pickups.Get(id).Taken != 0) continue;
                var centre = rock.Root.position;
                var a = cam.WorldToScreenPoint(centre);
                if (a.z <= 0f) continue;
                var reach = store.Get(id).Cells * 0.5f * 1.15f;
                var b = cam.WorldToScreenPoint(centre + cam.transform.right * reach);
                var c = cam.WorldToScreenPoint(centre + cam.transform.up * reach);
                brackets.Show(id, a, Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(c.y - a.y)), cam.pixelHeight, !first, clock);
                first = false;
            }
            brackets.End();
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
