using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Robot.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Features.Robot.View
{
    /// <summary>The mining robot's View: the robot in flight (it comes out from under the ship, points its claws where it goes and shakes while it breaks a rock) and its hexagon key at the bottom right
    /// while one is fitted: on, off, or a full hold (the key R does the same).</summary>
    [DefaultExecutionOrder(150)]
    public sealed class RobotView : MonoBehaviour
    {
        public const string Models = "RobotModels", Model = "robot_miner";
        const int Order = 45;
        const string Corner = "robot";
        /// <summary>Drawn larger than its bay in the ship: at the camera's height a robot of its true size is a speck.</summary>
        const float GrowSeconds = .3f, Drawn = 1.9f, TurnRate = 540f, ShakeDegrees = 9f, ShakeRate = 34f;

        ViewContext view;
        UiRoot root;
        Transform robot;
        float height, size;
        long shown = -1;

        public UiButton Key { get; private set; }
        public UiRoot Root => root;
        /// <summary>The robot drawn, or null while it is aboard.</summary>
        public Transform Flying => robot && robot.gameObject.activeSelf ? robot : null;

        public static RobotView Start(ViewContext view)
        {
            var self = new GameObject("Robot").AddComponent<RobotView>();
            self.view = view;
            view.Hud.Corner(Corner, 0f);   // its place in the row of keys, before any is shown
            var heights = HeightTuning.Of(view.Data);
            self.height = (heights.Player + heights.Npc) / 2f;   // between the player's ship and the others: it meets neither
            self.root = UiRoot.Create("Robot", Order, self.transform);
            self.root.Resized += () => self.shown = -1;
            var set = Resources.Load<ModelSet>(Models);
            var model = set ? set.Find(Model) : null;
            if (!model) { Debug.LogError($"Robot: Resources/{Models}.asset is missing or has no {Model}: run RobotSetup (Features/Robot/Editor)"); return self; }
            var body = Instantiate(model, self.transform, false);
            WorldLook.Finish(body);
            body.SetActive(false);
            self.robot = body.transform;
            return self;
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (Key && keys != null && keys.rKey.wasPressedThisFrame && view.Hud.HeaderBand == null) Press();
        }

        void Press() => view.Driver.Sim?.Send(new Command(RobotFeature.Switch, view.Player));

        void LateUpdate() => Draw(Time.deltaTime);

        /// <summary>One frame (tests and pictures call it; they have none).</summary>
        public void Draw(float dt)
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var world = sim.World;
            var bots = world.Find<MiningBot>();
            var bot = bots != null && bots.Has(view.Player) ? bots.Get(view.Player) : default;
            if (robot) Fly(sim, bot, dt);
            var has = RobotFeature.Has(world, view.Player);
            var key = !has ? 0L : 1L + (bot.Off ? 2L : 0L) + (Hold.IsFull(world, view.Player) ? 4L : 0L) + 8L * view.Hud.CornerPlace(Corner);
            if (key != shown) Build(key, has, bot.Off, Hold.IsFull(world, view.Player));
        }

        void Fly(Simulation sim, in MiningBot bot, float dt)
        {
            var outside = bot.Does != RobotDoes.Docked;
            if (outside && !robot.gameObject.activeSelf) { robot.gameObject.SetActive(true); size = 0f; }
            if (!outside) { robot.gameObject.SetActive(false); return; }
            size = Mathf.MoveTowards(size, 1f, dt / GrowSeconds);
            robot.localScale = Vector3.one * (Drawn * Mathf.Lerp(.4f, 1f, size));
            var at = SimSpace.ToWorld(bot.Before + (bot.Pos - bot.Before) * view.Driver.Alpha);
            at.y = height;
            robot.position = at;
            var to = Goal(sim.World, bot) - bot.Pos;
            if (to.Length < .05f) return;
            var want = SimSpace.Facing(Mathf.Atan2(to.Y, to.X));
            if (bot.Does == RobotDoes.Grabs) want *= Quaternion.Euler(0f, ShakeDegrees * Mathf.Sin((sim.Tick + view.Driver.Alpha) / Simulation.TickRate * ShakeRate), 0f);
            robot.rotation = size < .1f ? want : Quaternion.RotateTowards(robot.rotation, want, TurnRate * dt);
        }

        /// <summary>What it looks at: its rock, or the ship on the way home.</summary>
        Vec2 Goal(World world, in MiningBot bot)
        {
            var id = bot.Does == RobotDoes.FliesHome ? view.Player : bot.Target;
            return world.Alive(id) && world.Bodies.Has(id) ? world.Bodies.Get(id).Pos : bot.Pos;
        }

        void Build(long key, bool has, bool off, bool full)
        {
            shown = key;
            for (var i = root.Art.childCount - 1; i >= 0; i--) ModelTint.Remove(root.Art.GetChild(i).gameObject);
            Key = null;
            if (!has) { view.Hud.Corner(Corner, 0f); return; }
            var (x, y, _, h) = CornerSpot.Take(view.Hud, root, Corner);
            Key = Kit.HexButton(root.Art, x, y, h, off ? "Off" : full ? "Full" : "On", Press, root.Big ? 1.5f : 1f, "Debug", root.Big ? 1.1f : .9f);
            Key.name = "Robot key";
            Key.SetOn(!off);
        }

        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            shown = -1;
            Draw(0f);
        }
    }
}
