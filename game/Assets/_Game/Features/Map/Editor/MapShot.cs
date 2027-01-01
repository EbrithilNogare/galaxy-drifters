using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Map.View;
using GD.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Map.Editor
{
    /// <summary>The Map's pictures for <c>node tools/unity.js shot</c> (out/unity/map-*.png): the system chart with a course (where the map opens), the universe as the zoom out of a system lands on it and dragged, a system's plate,
    /// frames of the zooms (into the system, out to the universe), the running hexagon and a phone's (667 x 375, one pixel to a unit) names, flags and plate column.</summary>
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
                HudShot.Take(root, cam, hud, 667, 375, true, "map-small-phone-system", h => Show(h, "System"));
                var hidden = hud.Slots.RocksHidden;
                hud.Slots.RocksHidden = null;   // with the Ore scanner
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-system-scanner", h => Show(h, "System"));
                hud.Slots.RocksHidden = hidden;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 667, 375, true, "map-universe-phone", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe-dragged", h => { Show(h, "Universe"); Drag(h, new Vector2(-500, -300)); });   // toward the other galaxies
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe-limit", h => { Show(h, "Universe"); Drag(h, new Vector2(-100000, -100000)); });   // as far as the drag goes
                HudShot.Take(root, cam, hud, 667, 375, true, "map-universe-phone-limit", h => { Show(h, "Universe"); Drag(h, new Vector2(100000, 100000)); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-card", h => Show(h, "Universe-narrows"));
                foreach (var factor in new[] { .1f, .6f, 1.6f, 9f })   // the wheel over the middle: far out to near, a desktop and a phone, the last one with a plate open
                    foreach (var phone in new[] { false, true })
                        HudShot.Take(root, cam, hud, phone ? 2340 : 1920, 1080, phone, "map-wheel-" + factor.ToString(System.Globalization.CultureInfo.InvariantCulture) + (phone ? "-phone" : ""), h =>
                        {
                            Show(h, factor > 2f ? "Universe-narrows" : "Universe");
                            Screen(h).ZoomBy(new Vector2(phone ? 1100 : 900, 500), factor);
                        });
                HudShot.Take(root, cam, hud, 667, 375, true, "map-card-phone", h => Show(h, "Universe-narrows"));
                var far = hud.Slots.FarJump;
                hud.Slots.FarJump = (sim, player) => "sieve";   // the way back of the skill Earth and back
                HudShot.Take(root, cam, hud, 844, 390, true, "map-far", h => Show(h, "Universe-sieve", true));
                hud.Slots.FarJump = far;
                foreach (var (id, name) in new[] { ("breakers", "breakers"), ("kilns", "kilns"), ("shallows", "shallows"), ("sol", "sol"), ("narrows", "narrows"), ("sieve", "sieve") })   // the plate of a system with enemies, one with a rule (Ember Reach has no charts yet: charted for the picture) and a plain one
                {
                    var tab = "Universe-" + id;
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-plate-" + name, h => Show(h, tab, true));
                    HudShot.Take(root, cam, hud, 844, 390, true, "map-plate-phone-" + name, h => Show(h, tab, true));
                }
                foreach (var phone in new[] { false, true })
                    HudShot.Take(root, cam, hud, phone ? 844 : 1920, phone ? 390 : 1080, phone, "map-more" + (phone ? "-phone" : ""), h => { Show(h, "Universe-narrows", true); Key(h, "More"); });   // the state lives as long as the game: Show shuts it
                foreach (var (w, h, phone) in new[] { (1920, 1080, false), (844, 390, true), (667, 375, true) })   // what the stations sell
                    foreach (var id in new[] { "narrows", "kilns" })
                        HudShot.Take(root, cam, hud, w, h, phone, "map-goods-" + id + (phone ? "-phone-" + w : ""), s => { Show(s, "Universe-" + id, true); Key(s, "Goods"); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-uncharted", h => Show(h, "Universe-ember"));
                foreach (var t in new[] { 20, 50, 80 })
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-zoom-" + t, h => { Show(h, "Universe"); Screen(h).ShowAt(MapState.System, t / 100f); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-key-name", h => { Show(h, "System"); Screen(h).ShowKeyName("Universe"); });
                // the zoom out of a system: it ends with your star in the middle
                foreach (var t in new[] { 25, 50, 75 })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-out-" + t, h => { Show(h, "System"); Screen(h).ShowAt(MapState.Universe, t / 100f); });
                    HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-out-" + t, h => { Show(h, "System"); Screen(h).ShowAt(MapState.Universe, t / 100f); });
                }
                // the running hexagon at another moment of its round
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-hex", h => { Show(h, "Universe-sol"); Screen(h).Pose(5.9f, "Universe-sol"); });
                // a phone with orders: the flags find free spots and the plate has its column
                hud.Slots.Flags((sim, player, into) =>   // orders in three systems (the Map is the last to read them: nothing after these pictures changes)
                {
                    into.Add(new OrderFlag("sol", FlagKinds.Collect, "p0", "150 Iron", true));
                    into.Add(new OrderFlag("fence", FlagKinds.Find, "p1", "An impossible star", false));
                    into.Add(new OrderFlag("sieve", FlagKinds.Hunt, "p2", "Five Wakeful", false));
                });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-flags", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 667, 375, true, "map-phone-flags", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 667, 375, true, "map-phone-flag-plate", h => Show(h, "Universe-fence"));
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

        /// <summary>Other systems' charts (out/unity/map-sky-*.png): the Narrows with its ice ring, red dwarf and the course to the arc home, and the Kilns under their blue giant; each on a desktop and on a phone.
        /// The game is built afresh there from a save.</summary>
        [SnapshotShot(211)]
        public static void Skies(GameRoot old, Camera oldCam)
        {
            foreach (var system in new[] { "narrows", "kilns" })
            {
                EditorSceneManager.OpenScene(ProjectSetup.BootScene);
                var root = Object.FindAnyObjectByType<GameRoot>();
                typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = system, Level = 11 });
                var cam = root.Show();
                root.Driver.Freeze();
                root.Driver.Step(2);
                var hud = Object.FindAnyObjectByType<HudView>();
                if (!hud) { Debug.LogError("Snapshot: the game in " + system + " has no HudView"); return; }
                if (system == "narrows")
                {
                    var sim = root.Driver.Sim;
                    var home = hud.Slots.JumpCourse(sim, 1, "sol");
                    if (home.HasValue) sim.Send(new Command(Commands.MoveTo, 1, home.Value));
                    root.Driver.Step(30);
                }
                HudShot.Crisp(() =>
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-sky-" + system, h => Show(h, "System"));
                    HudShot.Take(root, cam, hud, 844, 390, true, "map-phone-sky-" + system, h => Show(h, "System"));
                    hud.Close();
                });
            }
        }

        static MapScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<MapScreen>();

        /// <summary>Drags the universe's canvas by <paramref name="by"/> units (x right, y down), as far as the screen lets it.</summary>
        static void Drag(HudView hud, Vector2 by)
        {
            var pan = Screen(hud).GetComponentInChildren<UiPan>();
            pan.Show(pan.Offset + by, 1f);
        }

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
