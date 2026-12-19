using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using UnityEngine;

namespace GD.Features.Jump.Editor
{
    /// <summary>The jump panel's pictures for <c>node tools/unity.js shot</c>, over the game with its HUD: the ship in Sol's jump ring, in the arc of a made-up neighbour (the star map's Narrows, drawn at 25° from Sol; the real data lays out only Sol,
    /// so it has no arc yet), charging, four seconds in, on a desktop (out/unity/jump.png) and on a phone (jump-phone.png), and before the press with the arrow toward it (jump-ready.png). The drive, the cells and the press are the Sim's own commands; afterwards the charge is stopped and the ship, the drive and the arcs are as before.</summary>
    public static class JumpShot
    {
        [SnapshotShot(15)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<JumpView>();
            var sim = root.Driver.Sim;
            var jumps = JumpFeature.Of(sim);
            if (!hud || !view || jumps == null) { Debug.LogError("Snapshot: no HudView, JumpView or jump system in the game"); return; }
            var gates = jumps.Gates;
            var uncharted = jumps.Uncharted;
            var place = sim.World.Find<Place>().Get(1);
            var cells = sim.World.Find<Cells>();
            var was = sim.World.Bodies.Get(1);
            var hadCells = cells.Get(1).Count;
            var narrows = new JumpGate("narrows", "The Narrows", 25);   // where the map draws the Narrows from Sol
            jumps.Chart(new[] { narrows });
            sim.World.Bodies.Get(1) = Body.At(place.Middle + JumpFeature.Direction(narrows.Degrees) * (0.9f * place.Radius));
            cells.Get(1).Count = 3;
            Send(root, JumpFeature.DebugGrant, 2);
            HudShot.Crisp(() =>
            {
                view.Refresh();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "jump-ready", h => Show(h, view, 1920, 1080, false));   // before the press: the arrow toward the neighbour
                Send(root, JumpFeature.Charge, 1);
                root.Driver.Step(4 * Simulation.TickRate);
                view.Refresh();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "jump", h => Show(h, view, 1920, 1080, false));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "jump-phone", h => Show(h, view, 2340, 1080, true));
            });
            Send(root, JumpFeature.Charge, 1);   // stop the charge
            jumps.Chart(gates, uncharted);
            sim.World.Find<JumpDrive>().Get(1) = default;
            cells.Get(1).Count = hadCells;
            sim.World.Bodies.Get(1) = Body.At(was.Pos);
            root.Driver.Step(1);
            view.Refresh();
            Snapshot.DrawAll(root);
        }

        /// <summary>Sizes the panel's canvas like the picture and draws it (its parts made while sized go on the GUI layer the picture's camera sees).</summary>
        static void Show(HudView h, JumpView view, int w, int ht, bool big)
        {
            view.DrawThrough(h.Root.Canvas.worldCamera, w, ht, big);
            view.Refresh();
            foreach (var t in view.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
        }

        static void Send(GameRoot root, string type, int ticks)
        {
            root.Driver.Sim.Send(new Command(type, 1));
            root.Driver.Step(ticks);
        }
    }
}
