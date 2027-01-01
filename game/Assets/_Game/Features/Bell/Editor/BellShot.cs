using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Bell.Sim;
using GD.Features.Bell.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Bell.Editor
{
    /// <summary>The Umbra's Bell in the fight (out/unity/bell-*.png): its key ready, the wave that runs out over three raiders, and a second later the raiders without engines while the key counts down; also on a phone.</summary>
    public static class BellShot
    {
        [SnapshotShot(214)]
        public static void Take(GameRoot unused, Camera unusedCam)
        {
            HudShot.Crisp(() =>
            {
                foreach (var phone in new[] { false, true })
                {
                    EditorSceneManager.OpenScene(ProjectSetup.BootScene);
                    var root = Object.FindAnyObjectByType<GameRoot>();
                    var here = new Vec2(-125f, -150f);
                    var save = new SaveData { System = "sieve", X = here.X, Y = here.Y, Xp = 220000, Level = 40, Lode = 900000, Flying = "mili" };
                    save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
                    save.Stock.Add(new Stocked("bell", 1, 1));
                    save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed("bell", 1, 0) } });
                    typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
                    var cam = root.Show();
                    root.Driver.Freeze();
                    root.Driver.Step(4);
                    var hud = Object.FindAnyObjectByType<HudView>();
                    var bell = Object.FindAnyObjectByType<BellView>();
                    if (!hud || !bell) { Debug.LogError("Snapshot: no HudView or BellView in the game"); return; }
                    var world = root.Driver.Sim.World;
                    var foes = Enumerable.Range(1, world.NextId - 1).Where(id => world.Npcs.Has(id) && world.Bodies.Has(id) && !world.Npcs.Get(id).Friendly).Take(3).ToArray();
                    var spots = new[] { new Vec2(16f, 9f), new Vec2(-19f, 4f), new Vec2(7f, -13f) };
                    for (var i = 0; i < foes.Length; i++) world.Bodies.Get(foes[i]) = Body.At(here + spots[i]);
                    int w = phone ? 844 : 1920, h = phone ? 390 : 1080;
                    var tail = phone ? "-phone" : "";
                    void Through(HudView v) => bell.DrawThrough(v.Root.Canvas.worldCamera, w, h, phone);
                    root.Driver.Step(1);
                    if (!phone) HudShot.Take(root, cam, hud, w, h, phone, "bell-ready", Through);
                    root.Driver.Sim.Send(new Command(BellFeature.Ring, 1));
                    root.Driver.Step(1);
                    root.Driver.Step(16);
                    HudShot.Take(root, cam, hud, w, h, phone, "bell-rung" + tail, Through);
                    root.Driver.Step(60);
                    HudShot.Take(root, cam, hud, w, h, phone, "bell-dead" + tail, Through);
                }
            });
        }
    }
}
