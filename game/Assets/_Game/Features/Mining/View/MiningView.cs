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
    /// Reads the Sim afresh every frame. Also the cargo bar of the HUD: it puts the number on <see cref="ViewContext.Hud"/>.</summary>
    [DefaultExecutionOrder(125)]
    public sealed class MiningView : MonoBehaviour
    {
        public const string Models = "MiningModels";

        ViewContext view;
        ModelSet set;
        PickupTuning pickup;
        readonly Dictionary<int, RockView> rocks = new Dictionary<int, RockView>();

        public int Rocks => rocks.Count;

        public static MiningView Start(ViewContext view)
        {
            var self = new GameObject("Mining").AddComponent<MiningView>();
            self.view = view;
            self.pickup = PickupTuning.Of(view.Data);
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
            for (int id = 1; store != null && id < sim.World.NextId; id++)
            {
                if (!store.Has(id)) continue;
                if (!rocks.TryGetValue(id, out var rock) || !rock.Alive)
                {
                    var made = Make(id, store.Get(id));
                    if (made == null) continue;
                    rocks[id] = rock = made;
                }
                var taken = sim.World.Pickups.Has(id) ? sim.World.Pickups.Get(id).Taken : 0;
                rock.Update(now, taken == 0 ? -1f : (now - taken) / pickup.BreakTicks, ship ? ship.position : rock.Root.position);
            }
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
