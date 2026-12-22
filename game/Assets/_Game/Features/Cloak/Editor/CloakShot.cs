using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Cloak.Sim;
using GD.Features.Cloak.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Cloak.Editor
{
    /// <summary>The cloak (out/unity/cloak*.png): its key ready, the ship hidden on a desktop and on a phone, and the module in the Fit screen.</summary>
    public static class CloakShot
    {
        [SnapshotShot(111)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var cloak = Object.FindAnyObjectByType<CloakView>();
            if (!hud || !cloak) { Debug.LogError("Snapshot: no HudView or CloakView in the game"); return; }
            hud.Close();
            var world = root.Driver.Sim.World;
            world.Perks.Set(1, new Perks { Percent = new int[Perks.Ids().Length], Big = 1 << (int)BigPerk.Cloak });
            Locker.Of(world, 1).Items.Add("cloak", 1, 1);
            root.Driver.Sim.Send(new Command("fit.place:cloak:1", 1, new Vec2(2, 0)));
            root.Driver.Step(1);
            HudShot.Go(root, hud, true);
            void Xe() => world.Find<Xenon>().Set(1, new Xenon { Units = 45 });
            HudShot.Crisp(() =>
            {
                Xe();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "cloak-ready", h => { Xe(); cloak.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false); });
                Xe();
                root.Driver.Sim.Send(new Command(CloakFeature.Switch, 1));
                root.Driver.Step(1);
                cloak.Draw(1f);
                root.Driver.Step(200);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "cloak-on", h => cloak.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false));
                HudShot.Take(root, cam, hud, 844, 390, true, "cloak-on-phone", h => cloak.DrawThrough(h.Root.Canvas.worldCamera, 844, 390, true));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "cloak-fit", h => h.Open("Fit"));
            });
            hud.Close();
        }
    }
}
