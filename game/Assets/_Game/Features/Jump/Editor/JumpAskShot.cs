using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Jump.Editor
{
    /// <summary>The black hole's question ("Hole ahead") in pictures for <c>node tools/unity.js shot</c>: the ship with the crossing and cells in the Drain's warning ring, on a desktop (out/unity/jump-ask.png, 1920 × 1080) and on the tightest phone (jump-ask-phone.png, 844 × 390,
    /// one pixel per GUI unit). It runs after the other systems' pictures, as the Drain's does: the game is built afresh in the Drain from a save through GameRoot's carry-over.</summary>
    public static class JumpAskShot
    {
        [SnapshotShot(209)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "drain" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<JumpView>();
            var sim = root.Driver.Sim;
            if (!hud || !view || JumpFeature.Of(sim) == null) { Debug.LogError("Snapshot: no HudView, JumpView or jump system in the game in the Drain"); return; }
            sim.World.Find<JumpDrive>().Set(1, new JumpDrive { Owned = true, Crosses = true });
            sim.World.Find<Cells>().Get(1).Count = 3;
            var middle = sim.World.Find<Place>().Get(1).Middle;
            sim.World.Bodies.Set(1, Body.At(middle + new Vec2(68f, 24f)));
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
            if (!JumpFeature.StateOf(sim.World, 1).Value.Asking) Debug.LogError("Snapshot: the Sim does not ask at the hole");
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "jump-ask", h => Show(h, view, 1920, 1080, false));
                HudShot.Take(root, cam, hud, 844, 390, true, "jump-ask-phone", h => Show(h, view, 844, 390, true));
                JumpFeature.Of(sim).Chart(null, null, new JumpHole(middle, 52.5f, "drain", "The Drain", true, new JumpOn("leaving", "The Leaving", null)));   // the Swallow's question for a pilot with the second map
                HudShot.Take(root, cam, hud, 1920, 1080, false, "jump-ask-two", h => Show(h, view, 1920, 1080, false));
                HudShot.Take(root, cam, hud, 844, 390, true, "jump-ask-two-phone", h => Show(h, view, 844, 390, true));
            });
        }

        static void Show(HudView h, JumpView view, int w, int ht, bool big)
        {
            view.DrawThrough(h.Root.Canvas.worldCamera, w, ht, big);
            view.Refresh();
            foreach (var t in view.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
        }
    }
}
