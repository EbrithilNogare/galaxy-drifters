using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using GD.Features.Sol.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>Tessar in pictures (out/unity/tessar-*.png): the jump panel in the Leaving with the toll (also on a phone, and for a pilot who has less), the arrival with the line about the toll, the star in its half-built ring, one of their old wrecks, a fight with a warship and a scout, and the map.</summary>
    public static class TessarShot
    {
        [SnapshotShot(233)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            var (root, cam, hud, view) = Game("leaving", "tessar", 8240);
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or JumpView in the Leaving"); return; }
            HudShot.Crisp(() =>
            {
                Panel(root, cam, hud, view, 1920, 1080, false, "tessar-toll");
                Panel(root, cam, hud, view, 2340, 1080, true, "tessar-toll-phone");
                Panel(root, cam, hud, view, 844, 390, true, "tessar-toll-small-phone");
                Send(root, JumpFeature.Charge, 4 * Simulation.TickRate);
                Panel(root, cam, hud, view, 1920, 1080, false, "tessar-toll-charging");
                root.Driver.Step(7 * Simulation.TickRate);
                view.Refresh();   // the jump is done: it hands the line over
                JumpArrival.Go();
            });
            (root, cam, hud, view) = Game("tessar", "leaving", 240, true);
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tessar-arrival", h => Show(h, view, 1920, 1080, false));
                Panel(root, cam, hud, view, 844, 390, true, "tessar-short-phone");
                Hold(root, SolFeature.Of(root.Driver.Sim).Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tessar-star");
                HudShot.Take(root, cam, hud, 2340, 1080, true, "tessar-star-phone");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tessar-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Hold(root, new Vec2(-255f, -60f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tessar-wreck");
                var here = new Vec2(-300f, 500f);
                int war = Find(root, "tesk_warship"), scout = Find(root, "tesk_scout");
                Hold(root, here, 3, (war, new Vec2(17f, 9f)), (scout, new Vec2(-15f, 8f)));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tessar-calm");
                root.Driver.Sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, war));
                for (var k = 0; k < 150 && !(Fires(root, war) && Fires(root, scout) && k > 40); k++) Hold(root, here, 1, (war, new Vec2(17f, 9f)), (scout, new Vec2(-15f, 8f)));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tessar-fight");
                HudShot.Take(root, cam, hud, 2340, 1080, true, "tessar-fight-phone");
            });
        }

        static bool Fires(GameRoot root, int id) => root.Driver.Sim.World.Find<Fighter>().Get(id).Beaming;

        static int Find(GameRoot root, string foe)
        {
            var world = root.Driver.Sim.World;
            for (var id = 2; id < world.NextId; id++) if (world.Npcs.Has(id) && world.Npcs.Get(id).FoeId == foe) return id;
            Debug.LogError("Snapshot: no " + foe + " in Tessar");
            return 0;
        }

        /// <summary>A game in that system, the ship in the arc to <paramref name="to"/>, the start kit fitted; <paramref name="arriving"/>: the jump's line is waiting for it; <paramref name="more"/>: what else its save holds.</summary>
        internal static (GameRoot, Camera, HudView, JumpView) Game(string system, string to, int lode, bool arriving = false, System.Action<SaveData> more = null)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var kit = StartKit.Of(GameData.Load());
            var save = new SaveData { System = system, Home = "narrows", Level = 40, Xp = 220000, JumpDrive = true, Lode = lode, Flying = kit.Ship };
            save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new GD.Core.Sim.ShipSetup { Ship = kit.Ship, Fitting = new List<Placed>(kit.Fitting) });
            more?.Invoke(save);
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var sim = root.Driver.Sim;
            sim.World.Find<Cells>().Get(1).Count = 3;
            var view = Object.FindAnyObjectByType<JumpView>();
            var place = sim.World.Find<Place>().Get(1);
            foreach (var g in JumpFeature.Of(sim).Gates) if (g.Target == to) Hold(root, place.Middle + JumpFeature.Direction(g.Degrees) * (.9f * place.Radius), 3);
            if (view && view.Flight) view.Flight.Stop();   // the end of the flight that led here: only then the line is said
            if (view) view.Refresh();
            if (arriving && view && view.TollLine == null) Debug.LogError("Snapshot: the line about the toll did not arrive");
            return (root, cam, Object.FindAnyObjectByType<HudView>(), view);
        }

        internal static void Panel(GameRoot root, Camera cam, HudView hud, JumpView view, int w, int h, bool big, string name) => HudShot.Take(root, cam, hud, w, h, big, name, x => Show(x, view, w, h, big));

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

        /// <summary>Steps with the ship and others held in their places.</summary>
        internal static void Hold(GameRoot root, Vec2 at, int ticks, params (int id, Vec2 off)[] others)
        {
            for (var i = 0; i < ticks; i++)
            {
                root.Driver.Sim.World.Bodies.Set(1, Body.At(at));
                ref var me = ref root.Driver.Sim.World.Find<Fighter>().Get(1); me.Hp = me.HpMax;   // a start kit beside a warship
                foreach (var (id, off) in others) root.Driver.Sim.World.Bodies.Set(id, Body.At(at + off));
                root.Driver.Step(1);
            }
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }
    }
}
