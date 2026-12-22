using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Mining.View;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>The cargo window (out/unity/cargo-window*.png) with some ore and salvage, on a desktop and two phones, and full.</summary>
    public static class CargoWindowShot
    {
        [SnapshotShot(109)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var window = Object.FindAnyObjectByType<CargoWindow>();
            if (!hud || !window) { Debug.LogError("Snapshot: no HudView or CargoWindow in the game"); return; }
            var hold = root.Driver.Sim.World.Find<Hold>().Get(1);
            var salvage = root.Driver.Sim.World.Find<Salvage>().Get(1).Items;
            hold.Items.Clear();
            int part = hold.Capacity / 20;
            hold.Items.Add("iron", part * 6); hold.Items.Add("copper", part * 3); hold.Items.Add("quartz", part); hold.Items.Add("titanium", 2);
            salvage.Add("scrap", 14); salvage.Add("boards", 3);
            hud.Close();   // an earlier picture may have left a screen open: the window would shut under it
            HudShot.Crisp(() =>
            {
                window.Show(true);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "cargo-window", h => window.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "cargo-window-phone", h => window.DrawThrough(h.Root.Canvas.worldCamera, 2340, 1080, true));
                window.Choose("copper");
                HudShot.Take(root, cam, hud, 844, 390, true, "cargo-window-small", h => window.DrawThrough(h.Root.Canvas.worldCamera, 844, 390, true));
            });
            window.Show(false);
            hold.Items.Clear();
            salvage.Add("scrap", -14); salvage.Add("boards", -3);
        }
    }
}
