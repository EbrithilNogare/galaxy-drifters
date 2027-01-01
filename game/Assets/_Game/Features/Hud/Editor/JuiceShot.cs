using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>The HUD's feedback when a number changes, as three pictures (out/unity/juice-1.png, juice-2.png, juice-3.png): the moment after HP and the shield are hit, the hold fills up lode come in and a kill pays 1 Antimatter
    /// (the hit bars' edges flash white and what was lost stays pale on the track; the full hold turns amber with hazard stripes), 0.7 s later (the pale lag drains after the fill, the lode's floater has risen),
    /// and HP growing back (a repair: chevrons run through its fill with a soft light, no number). The numbers are fed through the HUD's own readers and the animation's clock is set, so the
    /// pictures show the same moments every time.</summary>
    public static class JuiceShot
    {
        [SnapshotShot(99)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var slots = hud.Slots;
            float hp = 100, shield = 60, cargo = 40, xp = 10, energy = 120; long lode = 500; int am = 40;
            slots.Stat(HudSlots.Hp, (s, p) => (hp, 100f));
            slots.Stat(HudSlots.Shield, (s, p) => (shield, 60f));
            slots.Stat(HudSlots.Cargo, (s, p) => (cargo, 200f));
            slots.Stat(HudSlots.Energy, (s, p) => (energy, 120f));
            slots.Stat(HudSlots.Xp, (s, p) => (xp, 55f));
            slots.Amount(HudSlots.Lode, (s, p) => (long)lode);
            slots.Amount(HudSlots.Antimatter, (s, p) => (long)am);
            // the HUD is built again whenever a picture sets its size, which would forget the numbers it had seen: the whole story runs inside the picture's own callback
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-1", h => Story(h, 10.06f, f => { hp = 62; shield = 20; cargo = 200; xp = 38; lode = 100500; am = 41; }, 10f));
                hp = 100; shield = 60; cargo = 40; xp = 10; lode = 500; am = 40;
                HudShot.Take(root, cam, hud, 2532, 1170, true, "juice-phone", h => Story(h, 10.1f, f => { hp = 62; shield = 20; cargo = 200; xp = 38; lode = 100500; am = 41; }, 10f));
                hp = 100; shield = 60; cargo = 40; xp = 10; lode = 500; am = 40;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-2", h => Story(h, 10.7f, f => { hp = 62; shield = 20; cargo = 200; xp = 38; lode = 100500; am = 41; }, 10f));
                hp = 62;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-3", h => Story(h, 10.3f, f => { hp = 80; }, 10f));
                hp = 86; shield = 50; cargo = 150; energy = 100;   // the fills end in the numbers
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-edge", h => Story(h, 10.1f, f => { }, 10f));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "juice-edge-phone", h => Story(h, 10.1f, f => { }, 10f));
                hud.PoseTime = null;
            });
        }

        /// <summary>The numbers as they are at <paramref name="start"/>, then changed, then the picture's moment <paramref name="at"/>: the HUD sees the change and animates it up to that moment.</summary>
        static void Story(HudView hud, float at, System.Action<int> change, float start)
        {
            hud.Remake();   // the HUD kept what it had seen at this size; a picture of the news starts from a clean look
            hud.PoseTime = start;
            hud.Draw();
            change(0);
            hud.PoseTime = start + 0.06f;
            hud.Draw();
            for (var t = start + 0.11f; t < at; t += 0.05f) { hud.PoseTime = t; hud.Draw(); }   // frame by frame: the floaters come out once the changes settle, the lag drains
            hud.PoseTime = at;
        }
    }
}
