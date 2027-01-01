using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Looting a wreck for <c>node tools/unity.js shot</c>, on a desktop and a small phone (out/unity/pickup-wreck.png): a pilot destroyed, its wreck holding two things, taken: one line for each beside the ship.</summary>
    public static class LootShot
    {
        [SnapshotShot(92)]
        public static void Loot(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var wrecks = sim.World.Find<Wreck>();
            int foe = 0;
            for (int tries = 0; tries < 120 && fighters != null && foe == 0; tries++, root.Driver.Step(30))   // the first pilots come a while after the start
            for (int id = 1; fighters != null && id < sim.World.NextId && foe == 0; id++)
                if (fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id)) foe = id;
            if (!hud || foe == 0) { Debug.LogError("Snapshot: no HUD, or no pilot to destroy"); return; }
            var at = new Vec2(-12f, -9f);
            sim.World.Bodies.Get(1) = Body.At(at);
            sim.World.Bodies.Get(foe) = Body.At(at + new Vec2(9f, 3f));
            fighters.Get(foe).Hp = 1; fighters.Get(foe).Shield = 0;
            sim.Send(new Command(Sim.Combat.Focus, foe));
            sim.Send(new Command(Sim.Combat.Fire, foe));
            for (int i = 0; i < 200 && sim.World.Alive(foe) && !wrecks.Has(foe); i++) root.Driver.Step(1);
            int wreck = 0;
            for (int id = 1; id < sim.World.NextId; id++)
                if (wrecks.Has(id) && sim.World.Pickups.Get(id).Taken == 0) wreck = id;
            if (wreck == 0) { Debug.LogError("Snapshot: the pilot left no wreck"); return; }
            ref var loot = ref wrecks.Get(wreck);
            loot.Loot = new[] { "boards", "lens" }; loot.Pieces = new[] { 8, 5 }; loot.Lode = 450;
            sim.Send(new Command(Pickups.Take, wreck));
            root.Driver.Step(1);
            for (int i = 0; i < 300 && sim.World.Find<Errand>().Get(1).Count > 0; i++) root.Driver.Step(1);
            root.Driver.Step(26);
            var notes = Object.FindAnyObjectByType<PickupNotes>();
            if (!notes || notes.Shown != 3) { Debug.LogError("Snapshot: the wreck gave no three pickup lines"); return; }
            HudShot.Crisp(() =>
            {
                Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
                foreach (var (w, h, big, suffix) in new[] { (1920, 1080, false, ""), (667, 375, true, "-phone") })
                {
                    ShipLabels.Picture(w, h, big);
                    Snapshot.DrawAll(root);
                    notes.Draw();
                    HudShot.Take(root, cam, hud, w, h, big, "pickup-wreck" + suffix);
                }
            });
            notes.Clear();
        }
    }
}
