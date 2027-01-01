using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Your ship straight and in a hard turn left: out/unity/lean-straight.png and lean-turn.png.</summary>
    public static class LeanShot
    {
        [SnapshotShot(208)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "sol", X = 200, Y = 200, Flying = "bigs" };
            save.Ships.Add(new OwnedShip { Id = "bigs", Paint = "steel", Hp = 400 });
            save.Stock.Add(new Stocked("thruster", 1, 4));
            var shape = Ships.Find(GameData.Load(), "bigs").Shape;
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "bigs", Fitting = Enumerable.Range(0, 4).Select(i => new Placed("thruster", 1, shape.Inner + i)).ToList() });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            void Fly(Vec2 to, int ticks)
            {
                sim.Send(new Command(Commands.MoveTo, 1, to));
                for (var i = 0; i < ticks; i++) { root.Driver.Step(1); Snapshot.DrawAll(root); }
            }
            HudShot.Crisp(() =>
            {
                Fly(new Vec2(200f, 400f), 60);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lean-straight");
                Fly(new Vec2(0f, sim.World.Bodies.Get(1).Pos.Y), 9);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lean-turn");
            });
        }
    }
}
