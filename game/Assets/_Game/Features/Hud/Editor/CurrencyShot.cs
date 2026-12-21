using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>The two currencies in the status block (out/unity/hud-currency.png, a desktop and a phone): Lode, a purple crystal, and Antimatter, a cyan ring, each on its plate under the level. Both are given by the Debug menu's own commands.</summary>
    public static class CurrencyShot
    {
        [SnapshotShot(6)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var sim = root.Driver.Sim;
            sim.Send(new Command("debug.lode", 1, new Vec2(12000, 0)));
            sim.Send(new Command(Treasury.Grant, 1, new Vec2(1250, 0)));
            root.Driver.Step(3);
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hud-currency", h => h.Remake());
                HudShot.Take(root, cam, hud, 2340, 1080, true, "hud-currency-phone", h => h.Remake());
            });
        }
    }
}
