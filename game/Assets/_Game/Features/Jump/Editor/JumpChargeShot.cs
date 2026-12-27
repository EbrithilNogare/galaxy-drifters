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
    /// <summary>The countdown of a jump in pictures: flying away from the neighbour before the press (out/unity/jump-charge-before.png), then stopped and turned with about 8 s left (jump-charge-early.png), about 2 s left (jump-charge-late.png,
    /// and on a phone jump-charge-late-phone.png) and just after a cancel (jump-charge-broken.png). The ship is in Sol's arc of the Narrows; afterwards the ship, the drive, the cells and the arcs are as before.</summary>
    public static class JumpChargeShot
    {
        [SnapshotShot(16)]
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
            var narrows = new JumpGate("narrows", "The Narrows", 25);
            jumps.Chart(new[] { narrows });
            sim.World.Bodies.Get(1) = Body.At(place.Middle + JumpFeature.Direction(narrows.Degrees) * (0.9f * place.Radius));
            cells.Get(1).Count = 3;
            Send(root, JumpFeature.DebugGrant, 2);
            sim.Send(new Command(Commands.MoveTo, 1, place.Middle));   // under way back toward the star when Jump is pressed
            Wait(root, view, 45);
            HudShot.Crisp(() =>
            {
                Picture("jump-charge-before", 1920, false);
                Send(root, JumpFeature.Charge, 1);
                Wait(root, view, 65);   // a little after the number changed: the beat still shows
                Picture("jump-charge-early", 1920, false);
                Wait(root, view, 180);
                Picture("jump-charge-late", 1920, false);
                Picture("jump-charge-late-phone", 2340, true);
                Send(root, JumpFeature.Charge, 1);   // the second press cancels it
                view.Refresh(0f);
                view.Refresh(.07f);
                view.Refresh(.07f);
                Picture("jump-charge-broken", 1920, false);
            });
            for (var i = 0; i < 20; i++) view.Refresh(.1f);   // the broken rail is gone before the next picture
            jumps.Chart(gates, uncharted);
            sim.World.Find<JumpDrive>().Get(1) = default;
            cells.Get(1).Count = hadCells;
            sim.World.Bodies.Get(1) = Body.At(was.Pos);
            root.Driver.Step(1);
            view.Refresh();
            Snapshot.DrawAll(root);

            void Picture(string name, int width, bool phone) => HudShot.Take(root, cam, hud, width, 1080, phone, name, h =>
            {
                view.DrawThrough(h.Root.Canvas.worldCamera, width, 1080, phone);
                view.Refresh(0f);
                foreach (var t in view.GetComponentsInChildren<RectTransform>(true)) t.gameObject.layer = 5;   // the panel only: the rail stays in the world
            });
        }

        /// <summary>The clock runs on with the View looking at every tick, as in play.</summary>
        static void Wait(GameRoot root, JumpView view, int ticks)
        {
            for (var i = 0; i < ticks; i++) { root.Driver.Step(1); view.Refresh(Simulation.Dt); }
        }

        static void Send(GameRoot root, string type, int ticks)
        {
            root.Driver.Sim.Send(new Command(type, 1));
            root.Driver.Step(ticks);
        }
    }
}
