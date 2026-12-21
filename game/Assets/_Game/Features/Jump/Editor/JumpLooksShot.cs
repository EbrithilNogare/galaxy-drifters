using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using GD.Features.Jump.View.Looks;
using UnityEngine;

namespace GD.Features.Jump.Editor
{
    /// <summary>The frames of the jump look (streaks) and of every crossing look, for choosing one (only when the environment variable GD_JUMPLOOKS is 1, as 35 pictures slow every <c>shot</c> run): out/unity/jl-&lt;look&gt;-&lt;jump|cross&gt;-&lt;n&gt;.png, n = 0 to 5 at p = 0, .2, .4, .6, .8, 1 and
    /// n = 6 half way through the arrival, over the game at Sol with the ship in the jump ring. out/jumplooks/montage.js puts them side by side.</summary>
    public static class JumpLooksShot
    {
        const int W = 1280, H = 720;
        static readonly float[] Steps = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f };

        [SnapshotShot(16)]
        public static void Take(GameRoot root, Camera cam)
        {
            if (System.Environment.GetEnvironmentVariable("GD_JUMPLOOKS") != "1") return;
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<JumpView>();
            var sim = root.Driver.Sim;
            var jumps = JumpFeature.Of(sim);
            if (!hud || !view || jumps == null) { Debug.LogError("Snapshot: no HudView, JumpView or jump system in the game"); return; }
            var gates = jumps.Gates;
            var uncharted = jumps.Uncharted;
            var place = sim.World.Find<Place>().Get(1);
            var was = sim.World.Bodies.Get(1);
            var narrows = new JumpGate("narrows", "The Narrows", 25);
            jumps.Chart(new[] { narrows });
            sim.World.Bodies.Get(1) = Body.At(place.Middle + JumpFeature.Direction(narrows.Degrees) * (0.9f * place.Radius));
            root.Driver.Step(1);
            HudShot.Crisp(() =>
            {
                foreach (var look in JumpLooks.Names)
                    foreach (var cross in new[] { false, true })
                    {
                        if (!cross && look != JumpLooks.Names[0]) continue;   // only streaks is a jump's look
                        var mode = cross ? "cross" : "jump";
                        for (var i = 0; i < Steps.Length; i++) One(root, cam, hud, view, look, mode, i, Steps[i], 0f, cross);
                        One(root, cam, hud, view, look, mode, 6, 1f, 0.5f, cross);
                    }
            });
            view.Looks.Hide();
            jumps.Chart(gates, uncharted);
            sim.World.Bodies.Get(1) = Body.At(was.Pos);
            root.Driver.Step(1);
            view.Refresh();
            Snapshot.DrawAll(root);
        }

        static void One(GameRoot root, Camera cam, HudView hud, JumpView view, string look, string mode, int n, float p, float arrive, bool cross)
        {
            var strength = cross ? 1f : 0f;
            _ = view.Looks;   // made before the canvases are sized
            HudShot.Take(root, cam, hud, W, H, false, $"jl-{look}-{mode}-{n}", h =>
            {
                view.DrawThrough(h.Root.Canvas.worldCamera, W, H, false);
                view.Refresh();
                view.Looks.Show(look, p, arrive, strength, false, 25f * Mathf.Deg2Rad);
                foreach (var t in view.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            });
        }
    }
}
