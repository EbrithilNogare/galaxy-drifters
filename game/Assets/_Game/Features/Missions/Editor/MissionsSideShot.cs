using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using GD.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>The side stories in pictures (out/unity/side-*.png), on a desktop and a phone (844 x 390): a side mission's card beside the main one (alone, and among three contracts and two bounties), its brief, the brief of Oru
    /// while he is away, the Done tab, Where they sleep in space, the Garage's paint wall with Raspberry tried on; the Umbra's and the Hush's cards with the briefs of Their harbour and Glass that hums, the most orders a pilot can have,
    /// and the voice in Uloh in flight while the main mission is tracked.</summary>
    public static class MissionsSideShot
    {
        static GameRoot root;
        static Camera cam;
        static HudView hud;

        [SnapshotShot(241)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            HudShot.Crisp(() =>
            {
                Orders();
                Opened();
                Away();
                Done();
                Space();
                Shroud();
                Full();
                Voice();
            });
        }

        static bool Load(SaveData save)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) Debug.LogError("Snapshot: no HudView in the game");
            return hud;
        }

        static SaveData Pilot(string system, float x, float y, params string[] done)
        {
            var shape = Ships.Find(GameData.Load(), "bigs").Shape;
            var save = new SaveData { System = system, Flying = "bigs", X = x, Y = y, Xp = 300000, Shield = 100000, JumpDrive = true };
            save.Ships.Add(new OwnedShip { Id = "bigs", Hp = 800 });
            var setup = new Core.Sim.ShipSetup { Ship = "bigs" };
            for (var e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 2, shape.Inner + e));
            for (var l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("laser", 2, shape.Inner + shape.Engines + l));
            save.Stock.Add(new Stocked("thruster", 2, shape.Engines));
            save.Stock.Add(new Stocked("laser", 2, shape.Outer));
            save.Setups.Add(setup);
            save.Lab.Done.AddRange(new[] { "krett", "wenna" });
            save.Missions.Done.AddRange(done);
            save.Missions.Track = MissionsFeature.Main;
            return save;
        }

        static readonly string[] Start = { "night-shift", "past-mars" };

        static void Orders()
        {
            var save = Pilot("sol", 89f, 6f, Start);
            if (!Load(save)) return;
            Both("side-active", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("raiders-belt")));
            Both("side-active-main", s => s.Show(MissionsScreen.TabActive, MissionsFeature.Main));
            Both("side-told", s => { s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("raiders-belt")); s.Tell(true); });
            root.Driver.Sim.Send(new Command(MissionsFeature.TrackOf(MissionsFeature.SideKey("raiders-belt")), 1));
            root.Driver.Step(2);
            Both("side-hud", null);

            var full = Pilot("sol", 89f, 6f, "night-shift", "past-mars", "copper");
            full.Missions.Contracts.Add(new SavedJob("iron", 150, 40, 180, 0));
            full.Missions.Contracts.Add(new SavedJob("copper", 1250, 0, 3000, 1));
            full.Missions.Contracts.Add(new SavedJob("iron", 300, 0, 400, 2));
            full.Bounties.Taken.AddRange(new[] { "shardback", "long-thread" });
            if (!Load(full)) return;
            Both("side-many", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("raiders-belt")));
            Both("side-many-main", s => s.Show(MissionsScreen.TabActive, MissionsFeature.Main));
            full.Bounties.Taken.Clear();
            if (!Load(full)) return;
            Both("side-contracts", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("raiders-belt")));
        }

        /// <summary>Earth Control's card the moment the first side mission opens.</summary>
        static void Opened()
        {
            if (!Load(Pilot("sol", 89f, 6f))) return;
            root.Driver.Sim.Send(new Command(MissionsFeature.Skip, 1));
            root.Driver.Step(2);
            var comms = Object.FindAnyObjectByType<Comms>();
            comms.Refresh();
            ref var o = ref root.Driver.Sim.World.Find<Orders>().Get(1);
            o.MainDone.Add("night-shift"); o.Version++;
            root.Driver.Step(1);
            comms.Refresh();
            foreach (var phone in new[] { false, true })
                HudShot.Take(root, cam, hud, phone ? 844 : 1920, phone ? 390 : 1080, phone, phone ? "side-opened-phone" : "side-opened", h => { h.Close(); comms.Refresh(); });
        }

        static readonly string[] BeforeOru = { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse", "other-side", "raiders-belt", "where-sleep" };

        static void Away()
        {
            var save = Pilot("sol", 89f, 6f, BeforeOru);
            save.Lairs.Add(new LairDeath("oru", System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 600));
            if (!Load(save)) return;
            Both("side-oru-away", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("oru-again")));
            var quiet = Pilot("fence", 0f, 0f, BeforeOru.Append("oru-again").ToArray());
            if (!Load(quiet)) return;
            Both("side-quiet", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("quiet-one")));
        }

        static void Done()
        {
            var save = Pilot("sol", 89f, 6f, BeforeOru.Concat(new[] { "oru-again", "quiet-one", "home-aurelite" }).ToArray());
            if (!Load(save)) return;
            Both("side-done", s => s.Show(MissionsScreen.TabDone));
            void Wall(HudView h)
            {
                ScreenRemote.Open("Garage", -1f, "bigs");
                h.Draw();
                h.Slots.RackOf("Garage").Pick("bigs", "night", h.FrameRoot.GetComponentsInChildren<MonoBehaviour>(true).First(b => b.GetType().Name == "GarageScreen").transform);
                h.Draw();
            }
            HudShot.Take(root, cam, hud, 844, 390, true, "side-paint-wall-phone", Wall);
            hud.Close();
        }

        static void Space()
        {
            var goal = GameData.Load().Get(MainMission.Topic()).First(m => m.Id == "where-sleep").Goal;
            var save = Pilot(goal.SystemId, goal.At.X + 14f, goal.At.Y - goal.Radius - 12f, BeforeOru.Where(m => m != "where-sleep").ToArray());
            save.Missions.Track = MissionsFeature.SideKey("where-sleep");
            if (!Load(save)) return;
            Both("side-sleep-active", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("where-sleep")));
            root.Driver.Step(30);
            Snapshot.DrawAll(root);
            var eye = Object.FindAnyObjectByType<GameCamera>();
            var ship = root.Driver.Sim.World.Bodies.Get(1).Pos;
            eye.LookAt(new Vector3((goal.At.X + ship.X) / 2f, root.Bodies.Of(1).position.y, (goal.At.Y + ship.Y) / 2f));
            HudShot.Take(root, cam, hud, 1920, 1080, false, "side-sleep-space");
            HudShot.Take(root, cam, hud, 844, 390, true, "side-sleep-space-phone");
        }

        static string[] Story(params string[] left) => GameData.Load().Get(MainMission.Topic()).Where(m => !m.Side && !left.Contains(m.Id)).Select(m => m.Id).ToArray();

        /// <summary>The harbour's mission and the glass open together beside Go on, 120 of the 200 handed in.</summary>
        static void Shroud()
        {
            var save = Pilot("sol", 89f, 6f, Story("go-on").Concat(new[] { "voice-dark", "missing-sun", "what-is-left" }).ToArray());
            save.Missions.Parts.Add(new SavedFind("glass-hums", 120));
            if (!Load(save)) return;
            Both("side-umbra", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("their-harbour")));
            Both("side-hush", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("glass-hums")));
        }

        /// <summary>The most cards there can be: the main mission, one of each of the three stories, three contracts and the five bounties.</summary>
        static void Full()
        {
            var save = Pilot("sol", 89f, 6f, Story("go-on"));
            save.Missions.Contracts.Add(new SavedJob("iron", 150, 40, 180, 0));
            save.Missions.Contracts.Add(new SavedJob("copper", 1250, 0, 3000, 1));
            save.Missions.Contracts.Add(new SavedJob("iron", 300, 0, 400, 2));
            save.Bounties.Taken.AddRange(new[] { "shardback", "long-thread", "debtor", "pale-drift", "deaf-one" });
            if (!Load(save)) return;
            Both("side-full", s => s.Show(MissionsScreen.TabActive, MissionsFeature.Main));
            Both("side-full-story", s => s.Show(MissionsScreen.TabActive, MissionsFeature.SideKey("missing-sun")));
        }

        static void Voice()
        {
            var goal = GameData.Load().Get(MainMission.Topic()).First(m => m.Id == "voice-dark").Goal.At;
            var save = Pilot("uloh", goal.X + 34f, goal.Y - 30f, Story("to-keep-the-relay", "tesk-price", "go-on"));
            if (!Load(save)) return;
            Snapshot.DrawAll(root);
            var eye = Object.FindAnyObjectByType<GameCamera>();
            eye.LookAt(root.Bodies.Of(1).position);
            Object.FindAnyObjectByType<SoundPlace>().Draw();
            HudShot.Take(root, cam, hud, 1920, 1080, false, "side-voice-flight");
            HudShot.Take(root, cam, hud, 844, 390, true, "side-voice-flight-phone");
        }

        /// <summary>One picture on a desktop and one on a phone; <paramref name="pose"/> sets the Missions screen up (null: no screen, the flight's HUD).</summary>
        static void Both(string name, System.Action<MissionsScreen> pose)
        {
            void On(HudView h)
            {
                if (pose == null) { h.Close(); return; }
                h.Open(MissionsView.Screen);
                var screen = Object.FindAnyObjectByType<MissionsScreen>();
                pose(screen);
                screen.PoseTable(-1f);
            }
            HudShot.Take(root, cam, hud, 1920, 1080, false, name, On);
            HudShot.Take(root, cam, hud, 844, 390, true, name + "-phone", On);
            hud.Close();
        }
    }
}
