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
        readonly List<int> shown = new List<int>(); // the mark each engine shows: names are read only when it changes (each read is garbage)

        public static FitView Start(ViewContext view)
        {
            var self = new GameObject("Fit").AddComponent<FitView>();
            self.view = view;
            self.rules = new FitRules(view.Data);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<FitScreen>().Init(view, self.rules, big));
            view.Hud.About(Screen, "modules");
            view.Hud.Stat(HudSlots.Energy, Charge);
            view.Gear.Guns(self.Guns);
            view.Gear.Levels((sim, id) => self.Guns(sim, id) != null ? self.levels : null);
            self.Draw();
            return self;
        }

        int gunsOf = -1;
        string gunsClass;
        string[] guns;
        int[] levels;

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
            var fitting = FitFeature.Of(f, cls);
            guns = GunsOf(rules, ship.Shape, fitting);
            levels = new int[guns.Length];
            for (var i = 0; i < levels.Length; i++)
                if (guns[i] != null) levels[i] = fitting[rules.At(ship.Shape, fitting, ship.Shape.Inner + ship.Shape.Engines + i)].Mark;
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

        /// <summary>The battery of the HUD's energy row: what the Sim holds now (<see cref="Battery"/>: it drains in a fight when the modules need more power than the generators make, and charges outside one).</summary>
        static (float, float)? Charge(Simulation sim, int player)
        {
            var batteries = sim.World.Find<Battery>();
            if (batteries == null || !batteries.Has(player)) return null;
            var b = batteries.Get(player);
            return (b.Charge, b.Max);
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
            for (var i = 0; i < engines.Count; i++)
            {
                var (slot, node) = engines[i];
                var at = rules.At(ship.Shape, fitting, ship.Shape.Inner + slot);
                var mark = at >= 0 ? fitting[at].Mark : 0;
                if (shown[i] == mark) continue;
                ModelParts.SetNozzle(node, mark);
                shown[i] = mark;
            }
        }

        /// <summary>The engine anchors of the model (engine_0_nano, engine_1_...): the number after "engine_" is the engine slot.</summary>
        void Find(Transform model)
        {
            body = model;
            engines.Clear();
            shown.Clear();
            foreach (var node in model.GetComponentsInChildren<Transform>(true))
            {
                if (!ModelParts.IsAnchor(node.name, "engine_")) continue;
                var digits = 0;
                while (digits + 7 < node.name.Length && char.IsDigit(node.name[7 + digits])) digits++;
                if (digits == 0) continue;
                engines.Add((int.Parse(node.name.Substring(7, digits)), node));
                shown.Add(-1);
            }
        }
    }
}
