using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>The HUD's feedback when a number changes, as three pictures (out/unity/juice-1.png, juice-2.png, juice-3.png): the moment after HP and the shield drop, cargo and XP grow and lode come in
    /// (cargo and XP flash; HP and the shield keep what was lost pale on the track), 0.7 s later (the floaters of cargo, XP and lode have risen, the pale lag drains after the fill), and HP growing back
    /// (a repair: the soft light on its fill, no number). The numbers are fed through the HUD's own readers and the animation's clock is set, so the
    /// pictures show the same moments every time.</summary>
    public static class JuiceShot
    {
        [SnapshotShot(99)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var slots = hud.Slots;
            float hp = 100, shield = 60, cargo = 40, xp = 10; long lode = 500;
            slots.Stat(HudSlots.Hp, (s, p) => (hp, 100f));
            slots.Stat(HudSlots.Shield, (s, p) => (shield, 60f));
            slots.Stat(HudSlots.Cargo, (s, p) => (cargo, 200f));
            slots.Stat(HudSlots.Xp, (s, p) => (xp, 55f));
            slots.Stat(HudSlots.Lode, (s, p) => (lode, 0f));
            // the HUD is built again whenever a picture sets its size, which would forget the numbers it had seen: the whole story runs inside the picture's own callback
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-1", h => Story(h, 10.06f, f => { hp = 62; shield = 20; cargo = 145; xp = 38; lode = 100500; }, 10f));
                hp = 100; shield = 60; cargo = 40; xp = 10; lode = 500;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-2", h => Story(h, 10.7f, f => { hp = 62; shield = 20; cargo = 145; xp = 38; lode = 100500; }, 10f));
                hp = 62;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-3", h => Story(h, 10.3f, f => { hp = 80; }, 10f));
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
