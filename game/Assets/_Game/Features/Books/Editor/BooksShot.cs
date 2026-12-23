using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Books.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Books.Editor
{
    /// <summary>The Krett wrecks with pieces of their books in pictures (out/unity/books-*.png): a wreck, the archive, the line when one is taken, and the count on the lab's desk; the last also on a phone.</summary>
    public static class BooksShot
    {
        [SnapshotShot(212)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "swallow", Level = 14, Pieces = { new SavedFind("krett", 32) } });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(6);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var store = sim.World.Find<BookWreck>();
            var ids = Enumerable.Range(1, sim.World.NextId - 1).Where(id => store.Has(id)).ToArray();
            if (!hud || ids.Length < 5) { Debug.LogError("Snapshot: no HUD or no book wrecks in the Swallow"); return; }
            HudShot.Crisp(() =>
            {
                Put(root, sim.World.Bodies.Get(ids[4]).Pos + new Vec2(-16f, -4f), 2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "books-archive");
                Put(root, sim.World.Bodies.Get(ids[0]).Pos + new Vec2(-12f, -3f), 2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "books-wreck");
                sim.Send(new Command(Pickups.Take, ids[0]));
                sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(ids[0]).Pos + new Vec2(-5f, -2f));   // beside it: within reach
                for (int i = 0; i < 300 && sim.World.Pickups.Get(ids[0]).Taken == 0; i++) root.Driver.Step(1);
                root.Driver.Step(12);
                Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
                Snapshot.DrawAll(root);
                Object.FindAnyObjectByType<PickupNotes>().Draw();
                if (Object.FindAnyObjectByType<PickupNotes>().Shown != 1) Debug.LogError("Snapshot: the old wreck gave no pickup line");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "books-taken");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "books-desk", Desk);
                hud.Close();
                HudShot.Take(root, cam, hud, 2340, 1080, true, "books-desk-phone", Desk);
                hud.Close();
            });
        }

        static void Desk(HudView hud)
        {
            hud.Open(GD.Features.Lab.View.LabView.Screen);
            hud.FrameRoot.GetComponentInChildren<GD.Features.Lab.View.LabScreen>().Pose(-1f, "Pick-desk");
        }

        static void Put(GameRoot root, Vec2 at, int ticks)
        {
            for (int i = 0; i < ticks; i++) { root.Driver.Sim.World.Bodies.Set(1, Body.At(at)); root.Driver.Step(1); }
            Snapshot.DrawAll(root);
        }
    }
}
