using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>The HUD's feedback when a number changes, as two pictures (out/unity/juice-1.png, juice-2.png, with a corner each): the moment after HP and the shield drop, cargo and XP grow and coins come in
    /// (the bars flash), and 0.4 s later (the +N and -N floaters have risen and the coins have counted most of the way). The numbers are fed through the HUD's own readers and the animation's clock is set, so the
    /// pictures show the same moments every time.</summary>
    public static class JuiceShot
    {
        [SnapshotShot(99)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var slots = hud.Slots;
            float hp = 100, shield = 60, cargo = 40, xp = 10; long coins = 500;
            slots.Stat(HudSlots.Hp, (s, p) => (hp, 100f));
            slots.Stat(HudSlots.Shield, (s, p) => (shield, 60f));
            slots.Stat(HudSlots.Cargo, (s, p) => (cargo, 200f));
            slots.Stat(HudSlots.Xp, (s, p) => (xp, 55f));
            slots.Stat(HudSlots.Coins, (s, p) => (coins, 0f));
            // the HUD is built again whenever a picture sets its size, which would forget the numbers it had seen: the whole story runs inside the picture's own callback
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-1", h => Story(h, 10.06f, f => { hp = 62; shield = 20; cargo = 145; xp = 38; coins = 100500; }, 10f));
                hp = 100; shield = 60; cargo = 40; xp = 10; coins = 500;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "juice-2", h => Story(h, 10.46f, f => { hp = 62; shield = 20; cargo = 145; xp = 38; coins = 100500; }, 10f));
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
            if (at > start + 0.3f) { hud.PoseTime = start + 0.25f; hud.Draw(); }   // the floaters come out once the changes settle
            hud.PoseTime = at;
        }
    }
}
