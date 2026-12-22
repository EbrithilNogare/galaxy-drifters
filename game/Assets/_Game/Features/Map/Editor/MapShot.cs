using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Map.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Map.Editor
{
    /// <summary>The Map's pictures for <c>node tools/unity.js shot</c> (out/unity/map-*.png): the system chart with a course (where the map opens), the galaxy and the four galaxies with their dot-matrix stars, a system's plate,
    /// frames of the zooms (into the system, out to the four galaxies), the running hexagon and a phone's flags and plate column.</summary>
    public static class MapShot
    {
        [SnapshotShot(10)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, false);
                root.Driver.Sim.Send(new Command(Commands.MoveTo, 1, new Vec2(-120, 110)));   // a course across the system (north-west of the star)
                root.Driver.Step(90);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-system", h => Show(h, "System"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-system", h => Show(h, "System"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-galaxy", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-card", h => Show(h, "Galaxy-narrows"));
                var far = hud.Slots.FarJump;
                hud.Slots.FarJump = (sim, player) => "sieve";   // the way back of the skill Earth and back
                HudShot.Take(root, cam, hud, 844, 390, true, "map-far", h => Show(h, "Galaxy-sieve", true));
                hud.Slots.FarJump = far;
                foreach (var (id, name) in new[] { ("breakers", "breakers"), ("kilns", "kilns"), ("shallows", "shallows"), ("sol", "sol"), ("narrows", "narrows"), ("sieve", "sieve") })   // the plate of a system with enemies, one with a rule (Ember Reach has no charts yet: charted for the picture) and a plain one
                {
                    var tab = "Galaxy-" + id;
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-plate-" + name, h => Show(h, tab, true));
                    HudShot.Take(root, cam, hud, 844, 390, true, "map-plate-phone-" + name, h => Show(h, tab, true));
                }
                foreach (var phone in new[] { false, true })
                    HudShot.Take(root, cam, hud, phone ? 844 : 1920, phone ? 390 : 1080, phone, "map-more" + (phone ? "-phone" : ""), h => { Show(h, "Galaxy-narrows", true); Key(h, "More"); });   // the state lives as long as the game: Show shuts it
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe-card", h => Show(h, "Universe-ember"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-uncharted", h => Show(h, "Galaxy-ember"));
                foreach (var t in new[] { 20, 50, 80 })
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-zoom-" + t, h => { Show(h, "Galaxy"); Screen(h).ShowAt(MapState.System, t / 100f); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-key-name", h => { Show(h, "System"); Screen(h).ShowKeyName("Galaxy"); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-galaxy", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-universe", h => Show(h, "Universe"));
                // the zoom between a galaxy and the four: the galaxy ends where and as big as it is there
                foreach (var t in new[] { 25, 50, 75 })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-out-" + t, h => { Show(h, "Galaxy"); Screen(h).ShowAt(MapState.Universe, t / 100f); });
                    HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-out-" + t, h => { Show(h, "Galaxy"); Screen(h).ShowAt(MapState.Universe, t / 100f); });
                }
                // the running hexagon at another moment of its round
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-hex", h => { Show(h, "Galaxy-sol"); Screen(h).Pose(5.9f, "Galaxy-sol"); });
                // a phone with orders: the flags find free spots and the plate has its column
                hud.Slots.Flags((sim, player, into) =>   // orders in three systems (the Map is the last to read them: nothing after these pictures changes)
                {
                    into.Add(new OrderFlag("sol", FlagKinds.Collect, "p0", "150 Iron", true));
                    into.Add(new OrderFlag("fence", FlagKinds.Find, "p1", "An impossible star", false));
                    into.Add(new OrderFlag("sieve", FlagKinds.Hunt, "p2", "Five Wakeful", false));
                });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-flags", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-flags", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-flag-plate", h => Show(h, "Galaxy-fence"));
                HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-universe-small", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-universe-card", h => Show(h, "Universe-ember"));
                hud.Close();
            });
        }

        /// <summary>The Fence's chart before and after the Sunlighter base is found (out/unity/map-fence-*.png): the mission is done while the Map is open, then the base's name on a desktop and on a phone.
        /// The game is built afresh in the Fence from a save (as the Fence's own pictures).</summary>
        [SnapshotShot(210)]
        public static void Fence(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "fence", Level = 11, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve" } } };
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Fence has no HudView"); return; }
            void Put(Vec2 at) { root.Driver.Sim.World.Bodies.Set(1, Body.At(at)); root.Driver.Step(3); }
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-fence-unfound", h => Show(h, "System"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-fence-found", h =>
                {
                    Show(h, "System");
                    Put(new Vec2(280f, 190f));   // over the base (data/systems.json "landmarks"): the mission that finds it is done
                    Put(new Vec2(-60f, 110f));
                    Screen(h).Tick(2f);
                });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-fence-base-name", h => { Show(h, "System"); Screen(h).ShowPlaceName("sunlighter-base"); });
                HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-fence-base-name", h => { Show(h, "System"); Screen(h).ShowPlaceName("sunlighter-base"); });
                hud.Close();
            });
        }

        static MapScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<MapScreen>();

        static void Show(HudView hud, string tab, bool seeAll = false)
        {
            hud.Open(MapView.Screen);
            Screen(hud).SeeAll = seeAll;
            Screen(hud).Pose(5f, tab);
            Key(hud, "Less");
        }

        /// <summary>Presses the key with this word when there is one.</summary>
        static void Key(HudView hud, string label)
        {
            foreach (var b in Screen(hud).GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Button " + label) { b.onClick.Invoke(); return; }
        }
    }
}
