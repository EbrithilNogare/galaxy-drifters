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
            self.Draw();
            return self;
        }

        void LateUpdate() => Draw();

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
