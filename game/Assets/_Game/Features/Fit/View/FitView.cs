using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Fit.Sim;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>Fit's View: the Fit screen (<see cref="FitScreen"/>, opened by the HUD's Fit button) and the thrusters of the player's ship, drawn only on the engine slots that have a module fitted.
    /// It turns presses into <see cref="FitFeature"/> commands and draws what the Sim holds (<see cref="Fitted"/>, <see cref="Locker"/>, <see cref="ShipStats"/>).</summary>
    [DefaultExecutionOrder(130)]
    public sealed class FitView : MonoBehaviour
    {
        public const string Screen = "Fit";

        ViewContext view;
        FitRules rules;
        Transform body;
        readonly List<(int slot, Transform node)> engines = new List<(int, Transform)>();

        public static FitView Start(ViewContext view)
        {
            var self = new GameObject("Fit").AddComponent<FitView>();
            self.view = view;
            self.rules = new FitRules(view.Data);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<FitScreen>().Init(view, self.rules, big));
            view.Hud.Stat(HudSlots.Energy, self.Battery);
            view.Gear.Guns(self.Guns);
            self.Draw();
            return self;
        }

        int gunsOf = -1;
        string gunsClass;
        string[] guns;

        /// <summary>The module on each laser slot of the player's ship (null where none is fitted), for whoever draws the guns (Core.View's <see cref="ShipGear"/>); null for any other ship.
        /// Worked out again only when the fitting changes.</summary>
        IReadOnlyList<string> Guns(Simulation sim, int id)
        {
            var fitted = sim.World.Find<Fitted>();
            if (id != view.Player || fitted == null || !fitted.Has(id) || !sim.World.Ships.Has(id)) return null;
            var f = fitted.Get(id);
            var cls = sim.World.Ships.Get(id).Class;
            if (f.Version == gunsOf && cls == gunsClass && guns != null) return guns;
            var ship = rules.Ship(cls);
            if (ship == null) return null;
            gunsOf = f.Version; gunsClass = cls;
            guns = GunsOf(rules, ship.Shape, FitFeature.Of(f, cls));
            return guns;
        }

        /// <summary>The module on each laser slot of a fitting (null where none), slot 0 first.</summary>
        public static string[] GunsOf(FitRules rules, ShipShape shape, List<Placed> fitting)
        {
            var list = new string[shape.Outer];
            for (var i = 0; fitting != null && i < shape.Outer; i++)
            {
                var at = rules.At(shape, fitting, shape.Inner + shape.Engines + i);
                if (at >= 0) list[i] = fitting[at].Module;
            }
            return list;
        }

        void LateUpdate() => Draw();

        int batteryOf = -1;
        string batteryClass;
        float battery;

        /// <summary>The battery of the HUD's energy row: what the fitting stores (the built-in battery and the generators'). Modules draw power only in combat and nothing drains it yet, so it shows full.
        /// Worked out again only when the fitting changes.</summary>
        (float, float)? Battery(Simulation sim, int player)
        {
            var fitted = sim.World.Find<Fitted>();
            if (fitted == null || !fitted.Has(player) || !sim.World.Ships.Has(player)) return null;
            var f = fitted.Get(player);
            var cls = sim.World.Ships.Get(player).Class;
            if (f.Version != batteryOf || cls != batteryClass)
            {
                batteryOf = f.Version; batteryClass = cls;
                battery = rules.Ship(cls) == null ? 0f : rules.Report(cls, FitFeature.Of(f, cls) ?? new List<Placed>()).Energy;
            }
            return (battery, battery);
        }

        /// <summary>One frame (the editmode tests call it: Unity runs no LateUpdate there): a thruster shows on an engine slot with a module, and nowhere else.</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            var fitted = sim?.World.Find<Fitted>();
            if (fitted == null || !fitted.Has(view.Player)) return;
            var model = view.Bodies.Of(view.Player);
            if (!model) return;
            if (model != body) Find(model);
            var cls = sim.World.Ships.Get(view.Player).Class;
            var fitting = FitFeature.Of(fitted.Get(view.Player), cls);
            var ship = rules.Ship(cls);
            if (fitting == null || ship == null) return;
            foreach (var (slot, node) in engines)
            {
                var on = rules.At(ship.Shape, fitting, ship.Shape.Inner + slot) >= 0;
                foreach (Transform t in node) if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            }
        }

        /// <summary>The engine anchors of the model (engine_0_nano, engine_1_...): the number after "engine_" is the engine slot.</summary>
        void Find(Transform model)
        {
            body = model;
            engines.Clear();
            foreach (var node in model.GetComponentsInChildren<Transform>(true))
            {
                if (!ModelParts.IsAnchor(node.name, "engine_")) continue;
                var digits = 0;
                while (digits + 7 < node.name.Length && char.IsDigit(node.name[7 + digits])) digits++;
                if (digits > 0) engines.Add((int.Parse(node.name.Substring(7, digits)), node));
            }
        }
    }
}
