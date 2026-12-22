using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>A pilot's ship bursting, for <c>node tools/unity.js shot</c> (out/unity/burst-*.png): the flash, the shock disc on its way, the embers cooling and the last smoke with the wreck; one moment on a phone too.</summary>
    public static class BurstShot
    {
        [SnapshotShot(93)]
        public static void Burst(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            int foe = 0;
            for (int tries = 0; tries < 120 && fighters != null && foe == 0; tries++, root.Driver.Step(30))   // the first pilots come a while after the start
            for (int id = 1; id < sim.World.NextId && foe == 0; id++)
                if (fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id)) foe = id;
            if (!hud || foe == 0) { Debug.LogError("Snapshot: no HUD, or no pilot to destroy"); return; }
            var at = new Vec2(-12f, -9f);
            sim.World.Bodies.Get(1) = Body.At(at);
            sim.World.Bodies.Get(foe) = Body.At(at + new Vec2(14f, 3f));
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            fighters.Get(foe).Hp = 1; fighters.Get(foe).Shield = 0;
            sim.Send(new Command(Sim.Combat.Focus, foe));
            sim.Send(new Command(Sim.Combat.Fire, foe));
            for (int i = 0; i < 200 && sim.World.Alive(foe); i++) root.Driver.Step(1);
            var view = Object.FindAnyObjectByType<CombatView>();
            if (sim.World.Alive(foe) || view.Felled == null) { Debug.LogError("Snapshot: no pilot bursts"); return; }
            var middle = view.Felled.Middle;
            HudShot.Crisp(() =>
            {
                Object.FindAnyObjectByType<GameCamera>().LookAt(middle);
                var tick = 0;
                foreach (var (to, name) in new[] { (3, "flash"), (10, "disc"), (22, "embers"), (45, "smoke"), (150, "wreck"), (700, "left") })
                {
                    root.Driver.Step(to - tick);
                    tick = to;
                    Object.FindAnyObjectByType<GameCamera>().LookAt(middle);
                    Snapshot.DrawAll(root);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "burst-" + name);
                    if (name == "disc") HudShot.Take(root, cam, hud, 667, 375, true, "burst-phone");
                }
            });
        }
    }
}
