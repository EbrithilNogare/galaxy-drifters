using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Map.View;
using UnityEngine;

namespace GD.Features.Map.Editor
{
    /// <summary>The Map's pictures for <c>node tools/unity.js shot</c> (out/unity/map-*.png): the system chart with a course (where the map opens), the galaxy and the four galaxies with their dot-matrix stars, a system's plate,
    /// three frames of the zoom from the galaxy into the system, on a desktop and on a phone.</summary>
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
                foreach (var (id, name) in new[] { ("breakers", "breakers"), ("kilns", "kilns"), ("shallows", "shallows"), ("sol", "sol") })   // the plate of a system with enemies, one with a rule (Ember Reach has no charts yet: charted for the picture) and a plain one
                {
                    var tab = "Galaxy-" + id;
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-plate-" + name, h => Show(h, tab, true));
                    HudShot.Take(root, cam, hud, 844, 390, true, "map-plate-phone-" + name, h => Show(h, tab, true));
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe", h => Show(h, "Universe"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-universe-card", h => Show(h, "Universe-ember"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-uncharted", h => Show(h, "Galaxy-ember"));
                foreach (var t in new[] { 20, 50, 80 })
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "map-zoom-" + t, h => { Show(h, "Galaxy"); Screen(h).ShowAt(MapState.System, t / 100f); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "map-key-name", h => { Show(h, "System"); Screen(h).ShowKeyName("Galaxy"); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-galaxy", h => Show(h, "Galaxy"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "map-phone-universe", h => Show(h, "Universe"));
                hud.Close();
            });
        }

        static MapScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<MapScreen>();

        static void Show(HudView hud, string tab, bool seeAll = false)
        {
            hud.Open(MapView.Screen);
            Screen(hud).SeeAll = seeAll;
            Screen(hud).Pose(5f, tab);
        }
    }
}
