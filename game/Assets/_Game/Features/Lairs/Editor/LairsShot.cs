using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Lairs.Sim;
using GD.Features.Lairs.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Lairs.Editor
{
    /// <summary>The Fence's two lairs in pictures for <c>node tools/unity.js shot</c> (out/unity/lairs-*.png): Oru with his raiders in his field, close up, a mine armed (a phone too), its blast, the lane, Oru's end; the storm from outside, from its edge
    /// and inside, the Quiet One silent and awake with her drones, and the maps that do not show her. The game is built afresh in the Fence from a save (GameRoot's carry-over, as a jump does it), so it runs after the pictures of Sol.</summary>
    public static class LairsShot
    {
        static GameRoot root;
        static Camera cam;
        static HudView hud;
        static GameCamera eye;
        static float clock = 1000f;

        static World World => root.Driver.Sim.World;

        [SnapshotShot(205)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, Save());
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            hud = Object.FindAnyObjectByType<HudView>();
            eye = Object.FindAnyObjectByType<GameCamera>();
            if (!hud || !Object.FindAnyObjectByType<LairsView>()) { Debug.LogError("Snapshot: no HudView or LairsView in the game"); return; }
            LookShot.Warm(cam);
            HudShot.Crisp(() => { Oru(); Quiet(); });
            hud.PoseTime = null;
        }

        /// <summary>A Mid Speed with lasers, thrusters and a Shield: a ship that can fight here.</summary>
        static SaveData Save()
        {
            var shape = Ships.Find(GameData.Load(), "mids").Shape;
            var save = new SaveData { System = "fence", Flying = "mids", X = 0f, Y = -60f, Shield = 1000 };
            save.Ships.Add(new OwnedShip { Id = "mids", Hp = 400 });
            var setup = new GD.Core.Sim.ShipSetup { Ship = "mids" };
            for (int e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 1, shape.Inner + e));
            for (int l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("laser", 1, shape.Inner + shape.Engines + l));
            for (int s = 0; s < 3; s++) setup.Fitting.Add(new Placed("shield", 1, s));
            save.Stock.Add(new Stocked("shield", 1, 3)); save.Stock.Add(new Stocked("laser", 1, shape.Outer)); save.Stock.Add(new Stocked("thruster", 1, shape.Engines));
            save.Setups.Add(setup);
            return save;
        }

        static ref Lair Of(string id, out int entity)
        {
            var lairs = World.Find<Lair>();
            for (entity = 1; entity < World.NextId; entity++) if (lairs.Has(entity) && lairs.Get(entity).Id == id) break;
            return ref lairs.Get(entity);
        }

        static Vec2 At(int id) => World.Bodies.Get(id).Pos;

        static void Put(Vec2 at, int ticks = 1) { World.Bodies.Set(1, Body.At(at)); Step(ticks); }

        /// <summary>Steps with the player kept whole: the pictures are of the place, not of losing in it.</summary>
        static void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                ref var f = ref World.Find<Fighter>().Get(1);
                if (f.Hp < f.HpMax * 0.6f) f.Hp = f.HpMax * 0.8f;
                root.Driver.Step(1);
            }
            Snapshot.DrawAll(root);
        }

        static void Picture(string name, Vec2? focus = null, float zoom = 100f, bool phone = false)
        {
            if (focus.HasValue) eye.Hold(SimSpace.ToWorld(focus.Value));   // held: the flight's own follow would turn the camera back to the ship
            eye.SetZoom(zoom);
            for (int i = 0; i < 40; i++) { hud.PoseTime = (clock += 0.05f); hud.Draw(); }   // the bars' lags and flashes run out
            Snapshot.DrawAll(root);
            Canvas.ForceUpdateCanvases();
            LookShot.Warm(cam);   // a label made now has its letters in the next picture
            HudShot.Take(root, cam, hud, phone ? 2340 : 1920, 1080, phone, name);
            eye.Release();
        }

        static void Oru()
        {
            ref var l = ref Of("oru", out _);
            Step(200);   // his escort has found its places beside him
            Picture("lairs-oru", At(l.Boss));
            Picture("lairs-oru-near", At(l.Boss), 0.8f);

            var mine = 0;   // one at the edge of the field, away from the lane
            for (int i = 0; i < l.Mines.Length; i++) if ((l.Mines[i] - l.At).Length > (l.Mines[mine] - l.At).Length) mine = i;
            var outward = (l.Mines[mine] - l.At) * (1f / (l.Mines[mine] - l.At).Length);
            var side = new Vec2(-outward.Y, outward.X);
            Put(l.Mines[mine] + outward * 5f + side * 7f, 4);
            Picture("lairs-mine-armed");
            Step(18);
            Picture("lairs-mine-late");
            Picture("lairs-mine-phone", null, 100f, true);
            Put(l.Mines[mine] + outward * 4f + side * 4f, 0);
            while (l.Fuse[mine] > 0) Step(1);
            Step(1);
            Picture("lairs-blast");
            Step(5);
            Picture("lairs-blast-late");

            var lane = 100f * Mathf.Deg2Rad;
            Put(l.At + new Vec2(Mathf.Cos(lane), Mathf.Sin(lane)) * 62f, 2);
            Picture("lairs-lane", l.At + new Vec2(Mathf.Cos(lane), Mathf.Sin(lane)) * 45f);

            var boss = l.Boss;
            Put(At(boss) + new Vec2(-16f, 6f), 2);
            root.Driver.Sim.Send(new Command("combat.fire", boss));
            Step(12);
            Picture("lairs-oru-fight");
            for (int i = 0; i < 200 && World.Alive(boss); i++) { World.Find<Fighter>().Get(boss).Shield = 0f; World.Find<Fighter>().Get(boss).Hp = 1f; Step(1); }
            Step(6);
            Picture("lairs-oru-end");
            Step(22);
            Picture("lairs-oru-end-late");
            Step(40);
            Picture("lairs-oru-wreck");
        }

        static void Quiet()
        {
            ref var l = ref Of("quiet", out var entity);
            Put(l.At + new Vec2(0f, l.Storm + 30f), 2);
            Put(l.At + new Vec2(-20f, l.Storm + 8f), 2);
            Picture("lairs-storm-out");
            World.Find<Fighter>().Get(1).Shield = 90f;
            Put(l.At + new Vec2(-14f, 32f), 45);
            Picture("lairs-storm-in");
            Picture("lairs-storm-in-phone", null, 100f, true);
            Put(l.At + new Vec2(-20f, l.Storm - 2f), 2);
            Picture("lairs-storm-edge");
            Put(l.At + new Vec2(-10f, 14f), 2);
            Picture("lairs-quiet-silent", null, 1f);
            Picture("lairs-quiet-phone", null, 100f, true);
            HudShot.Take(root, cam, hud, 1920, 1080, false, "lairs-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
            hud.Close();
            root.Driver.Sim.Send(new Command("combat.fire", l.Boss));
            Step(30 * 17);
            Picture("lairs-quiet-awake");
            Step(4);
            Picture("lairs-quiet-awake-near", At(l.Boss), 1f);
            var boss = l.Boss;
            for (int i = 0; i < 400 && World.Alive(boss); i++)
            {
                ref var f = ref World.Find<Fighter>().Get(boss);
                f.Shield = 0f; f.Hp = 1f;
                if (!World.Find<Fighter>().Get(1).Firing && i % 30 == 0) root.Driver.Sim.Send(new Command("combat.fire", boss));
                Step(1);
            }
            Step(8);
            Picture("lairs-quiet-end");
            Step(62);
            Picture("lairs-quiet-clearing");
        }
    }
}
