using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Robot.Sim;
using GD.Features.Robot.View;
using UnityEngine;

namespace GD.Features.Robot.Editor
{
    /// <summary>The mining robot (out/unity/robot*.png): on its way to a rock beside the ship, breaking it, the same on a phone beside the cloak's key, and the module in the Fit screen.</summary>
    public static class RobotShot
    {
        [SnapshotShot(112)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var robot = Object.FindAnyObjectByType<RobotView>();
            if (!hud || !robot) { Debug.LogError("Snapshot: no HudView or RobotView in the game"); return; }
            hud.Close();
            var world = root.Driver.Sim.World;
            world.Perks.Set(1, new Perks { Percent = new int[Perks.Ids().Length], Big = 1 << (int)BigPerk.Robot | 1 << (int)BigPerk.Cloak });
            Locker.Of(world, 1).Items.Add("cloak", 1, 1);
            Locker.Of(world, 1).Items.Add("robot", 1, 1);
            root.Driver.Sim.Send(new Command("fit.place:robot:1", 1, new Vec2(2, 0)));
            root.Driver.Step(1);
            for (int y = 0; y < 6 && world.Stats.Get(1).Cloak <= 0f; y++)   // the first cell that takes it, the robot's own left alone
                for (int x = 0; x < 6 && world.Stats.Get(1).Cloak <= 0f; x++)
                    if (x != 2 || y != 0) { root.Driver.Sim.Send(new Command("fit.place:cloak:1", 1, new Vec2(x, y))); root.Driver.Step(1); }
            for (int i = 1; i < world.NextId; i++)
                if (world.Pickups.Has(i) && !world.Pickups.Get(i).IsWreck && world.Pickups.Get(i).Taken == 0) { world.Bodies.Set(1, Body.At(world.Bodies.Get(i).Pos + new Vec2(-16f, 5f))); break; }
            MiningBot Bot() => world.Find<MiningBot>().Get(1);
            void Until(RobotDoes does, int more) { for (int i = 0; i < 300 && Bot().Does != does; i++) root.Driver.Step(1); root.Driver.Step(more); robot.Draw(1f); robot.Draw(1f); }
            Until(RobotDoes.FliesOut, 8);
            HudShot.Go(root, hud, false);
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "robot-out", h => robot.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false));
                Until(RobotDoes.Grabs, 12);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "robot-grabs", h => robot.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false));
                HudShot.Take(root, cam, hud, 844, 390, true, "robot-phone", h => { Beside(h.Root.Canvas.worldCamera); robot.DrawThrough(h.Root.Canvas.worldCamera, 844, 390, true); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "robot-fit", h => h.Open("Fit"));
            });
            hud.Close();
        }

        /// <summary>Draws the cloak's key too, found by its object's name: the two features do not know each other.</summary>
        static void Beside(Camera camera)
        {
            var cloak = GameObject.Find("/Cloak");
            foreach (var m in cloak ? cloak.GetComponents<MonoBehaviour>() : new MonoBehaviour[0])
                m.GetType().GetMethod("DrawThrough")?.Invoke(m, new object[] { camera, 844, 390, true });
        }
    }
}
