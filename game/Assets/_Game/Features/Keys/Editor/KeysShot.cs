using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Daily.Sim;
using GD.Features.Daily.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Keys.Sim;
using GD.Features.Keys.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Keys.Editor
{
    /// <summary>The fight keys' pictures (out/unity/keys-*.png): the bar in a fight with a stronger shot chosen and a key at rest, on a desktop and a phone; the lock open and a key in hand; every stronger beam, leech shots and the shield cell;
    /// the bar beside the module keys on the smallest phones; and the Trade screen's page Shots at a station with one key and one with four.</summary>
    public static class KeysShot
    {
        static readonly Vec2 Spot = new Vec2(17f, 3f);
        static GameRoot root;
        static Camera cam;
        static HudView hud;
        static KeysView keys;
        static int foe;

        [SnapshotShot(219)]
        public static void Take(GameRoot unused, Camera unusedCam)
        {
            HudShot.Crisp(() =>
            {
                Fight();
                Corner();
                Reward();
                Shop();
            });
        }

        /// <summary>A game with these charges; <paramref name="save"/>: another start than a new one.</summary>
        static Simulation Game(string shot, SaveData save = null)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, save);
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            keys = Object.FindAnyObjectByType<KeysView>();
            var held = new[] { ("normal", 0), ("boost1", 84), ("boost2", 31), ("boost3", 6), ("dark", 15), ("leech", 4), ("cell", 9) }.Select(k => new SavedCount(k.Item1, k.Item2)).ToList();
            var sim = root.Driver.Sim;
            sim.Systems.ToArray().OfType<KeysSystem>().Single().Load(sim, 1, new SaveData { Keys = new KeysSave { Shot = shot, Held = held } }, 0);
            root.Driver.Step(2);
            return sim;
        }

        static void Fight()
        {
            var sim = Game("normal");
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            foe = Enumerable.Range(2, sim.World.NextId - 2).Last(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Npcs.Get(id).Friendly);
            Tick(2);
            sim.Send(new Command("combat.focus", foe));
            sim.Send(new Command("combat.fire", foe));
            Tick(9);
            Picture(1920, 1080, false, "normal");
            foreach (var shot in new[] { "boost1", "boost2", "boost3", "dark" })
            {
                sim.Send(new Command(KeysFeature.PressOf(shot), 1));
                Tick(36);
                Picture(1920, 1080, false, shot);
            }
            sim.Send(new Command(KeysFeature.PressOf("boost2"), 1));
            sim.Send(new Command(KeysFeature.PressOf("leech"), 1));
            Tick(36);
            Picture(1920, 1080, false, "leech");
            Tick(150);
            sim.World.Find<Fighter>().Get(1).Shield = 1f;
            sim.Send(new Command(KeysFeature.PressOf("cell"), 1));
            Tick(30);
            Picture(1920, 1080, false, "cell");
            Tick(66 + 15);
            Picture(1920, 1080, false, "fight");
            Picture(2340, 1080, true, "fight-phone");
            keys.Bar.Lock.Button.onClick.Invoke();
            Picture(1920, 1080, false, "open", () => Hold(5, 2));
            Picture(2340, 1080, true, "open-phone", () => Hold(5, 2));
            Picture(1920, 1080, false, "refused", () => { keys.Digit(2); keys.Draw(); });
        }

        static void Hold(int from, int to)
        {
            var bar = keys.Bar;
            bar.Grab(bar.Keys[from]);
            bar.Drag(bar.Keys[to].At.x + 9f);
        }

        /// <summary>A Mid Light Speed with a Bell and its key in the corner, on the smallest phones.</summary>
        static void Corner()
        {
            var save = new SaveData { System = "sieve", X = -125f, Y = -150f, Xp = 220000, Level = 40, Lode = 900000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked("bell", 1, 1));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed("bell", 1, 0) } });
            Game("boost2", save);
            foreach (var (w, h, name) in new[] { (1334, 750, "se"), (1600, 720, "720"), (844, 390, "tight") })
                Picture(w, h, true, "corner-" + name, () => { foreach (var other in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (other.GetType().Name == "BellView") other.GetType().GetMethod("DrawThrough").Invoke(other, new object[] { hud.Root.Canvas.worldCamera, w, h, true }); });
        }

        /// <summary>The bar on the daily reward's panel.</summary>
        static void Reward()
        {
            var sim = Game("boost1");
            var daily = Object.FindAnyObjectByType<DailyView>();
            sim.Send(new Command(DailyFeature.DebugReset, 1));
            sim.Send(new Command(DailyFeature.DayOf(30000), 1));
            root.Driver.Step(1);
            sim.World.Find<DailyState>().Get(1).Unlocked = true;
            sim.Send(new Command(DailyFeature.DayOf(30001), 1));
            root.Driver.Step(1);
            foreach (var (w, h, phone, name) in new[] { (1920, 1080, false, "daily"), (1334, 750, true, "daily-se") })
            {
                daily.Root.Apply(w, h, phone); daily.Refresh();
                Picture(w, h, phone, name, () => { daily.DrawThrough(hud.Root.Canvas.worldCamera, w, h, phone); daily.Refresh(); keys.Draw(); foreach (var t in daily.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5; });
            }
        }

        static void Shop()
        {
            var sim = Game("normal");
            HudShot.Go(root, hud, true);
            foreach (var (station, name) in new[] { ("Earth Station", "one"), ("Folio Station", "four") })
            {
                for (var id = 1; id < sim.World.NextId; id++) if (sim.World.Docks.Has(id)) sim.World.Docks.Get(id).Name = station;
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "keys-shop-" + name, _ => Open());
                HudShot.Take(root, cam, hud, 2340, 1080, true, "keys-shop-" + name + "-phone", _ => Open());
                HudShot.Take(root, cam, hud, 844, 390, true, "keys-shop-" + name + "-tight", _ => Open());
                hud.Close();
                sim.Send(new Command("debug.lode", 1, new Vec2(9000f, 0f)));   // enough to fill the leech shots and half the boosts
            }
        }

        static void Open() => ScreenRemote.Open("Trade", -1f, ShotsPage.Name);

        static void Picture(int w, int h, bool phone, string name, System.Action then = null)
        {
            keys.Root.Apply(w, h, phone);
            keys.Draw();
            HudShot.Take(root, cam, hud, w, h, phone, "keys-" + name, v => { keys.DrawThrough(v.Root.Canvas.worldCamera, w, h, phone); then?.Invoke(); });
        }

        /// <summary>Ticks with the enemy held at its spot and everything drawn after each, as in play.</summary>
        static void Tick(int ticks)
        {
            var sim = root.Driver.Sim;
            for (var i = 0; i < ticks; i++)
            {
                for (var id = 2; id < sim.World.NextId; id++) if (id != foe && sim.World.Npcs.Has(id) && !sim.World.Npcs.Get(id).Friendly && sim.World.Bodies.Has(id)) sim.World.Bodies.Get(id) = Body.At(new Vec2(0f, 300f + 10f * id));   // nobody else in the picture
                if (sim.World.Alive(foe)) sim.World.Bodies.Get(foe) = Body.At(Spot);
                sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
                foreach (var id in new[] { 1, foe }) { ref var f = ref sim.World.Find<Fighter>().Get(id); f.Hp = f.HpMax; if (id == foe) f.Shield = f.ShieldMax; }
                root.Driver.Step(1);
                if (sim.World.Alive(foe)) sim.World.Bodies.Get(foe) = Body.At(Spot);
                Snapshot.DrawAll(root);
            }
            HudShot.Focus = new Vector3(Spot.X / 2f, 0f, Spot.Y / 2f);
        }
    }
}
