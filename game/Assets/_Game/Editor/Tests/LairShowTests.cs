using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hud.View;
using GD.Features.Lairs.Sim;
using GD.Features.Lairs.View;
using GD.Features.Map.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.EditorTools.Tests
{
    /// <summary>A boss's lair where the features meet (docs/design/03-universe-zones.md → Lairs): a silent boss has no label, no dot on the HUD's map and none on the Map screen until she is hit, a mine's blast is drawn by Combat, and a boss the player destroys comes apart and
    /// is named with its pay.</summary>
    public class LairShowTests
    {
        GameRoot root;

        World World => root.Driver.Sim.World;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        /// <summary>The game in the Fence, a Nano with an engine and a laser.</summary>
        void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "fence" };
            save.Stock.Add(new Stocked("laser", 1, 1)); save.Stock.Add(new Stocked("thruster", 1, 1));
            save.Setups.Add(new GD.Core.Sim.ShipSetup { Ship = "nano", Fitting = { new Placed("thruster", 1, 3), new Placed("laser", 1, 4) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            Snapshot.DrawAll(root);
        }

        ref Lair Of(string id)
        {
            var lairs = World.Find<Lair>();
            for (int e = 1; e < World.NextId; e++) if (lairs.Has(e) && lairs.Get(e).Id == id) return ref lairs.Get(e);
            throw new System.InvalidOperationException("no lair " + id);
        }

        /// <summary>The player there, drawn (twice: the camera follows in the first frame).</summary>
        void Put(Vec2 at, int ticks = 1)
        {
            World.Bodies.Set(1, Body.At(at));
            root.Driver.Step(ticks);
            Snapshot.DrawAll(root); Snapshot.DrawAll(root);
        }

        [Test]
        public void ASilentBossIsMarkedNowhereUntilSheIsHit()
        {
            Game();
            var boss = Of("quiet").Boss;
            Put(World.Bodies.Get(boss).Pos + new Vec2(0f, 16f));
            var fights = Object.FindAnyObjectByType<CombatView>();
            var hud = Object.FindAnyObjectByType<HudView>();
            int Dots() => hud.GetComponentsInChildren<Image>(true).Count(i => i.name == "Dot" && i.enabled && i.transform.parent.name == "Inside");
            hud.Draw();
            var dots = Dots();
            Assert.IsFalse(fights.Marks.LabelOf(boss)?.Active ?? false, "no name over her");
            hud.Open(MapView.Screen);
            var map = hud.FrameRoot.GetComponentInChildren<MapScreen>();
            map.Tick(.3f);
            var ships = map.ShipsHere;

            World.Npcs.Get(boss).Silent = false;   // as a hit does it
            Snapshot.DrawAll(root);
            map.Tick(.3f);
            Assert.AreEqual(ships + 1, map.ShipsHere, "the Map screen");
            hud.Close();
            hud.Draw();
            Assert.AreEqual(dots + 1, Dots(), "the HUD's map");
            Assert.IsTrue(fights.Marks.LabelOf(boss).Active, "her name");
        }

        [Test]
        public void AMinesBlastIsAnExplosionOfCombats()
        {
            Game();
            ref var l = ref Of("oru");
            Put(l.Mines[0] + new Vec2(6f, 0f));
            while (l.Fuse[0] != Lair.Gone) root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Assert.Greater(Object.FindAnyObjectByType<CombatView>().Fx.Bits, 20);
        }

        [Test]
        public void ABossThePlayerDestroysComesApartAndIsNamedWithItsPay()
        {
            Game();
            ref var l = ref Of("oru");
            var boss = l.Boss;
            Put(World.Bodies.Get(boss).Pos + new Vec2(0f, 10f), 2);
            for (int i = 0; i < 300 && World.Alive(boss); i++)
            {
                var fighters = World.Find<Fighter>();
                if (!fighters.Get(1).Firing) root.Driver.Sim.Send(new Command("combat.fire", boss));
                World.Bodies.Set(1, Body.At(World.Bodies.Get(boss).Pos + new Vec2(0f, 10f)));   // it keeps up with him
                fighters.Get(1).Hp = fighters.Get(1).HpMax;
                fighters.Get(boss).Shield = 0f; fighters.Get(boss).Hp = 0.1f;
                root.Driver.Step(1);
                if (World.Alive(boss)) Snapshot.DrawAll(root);
            }
            Assert.IsFalse(World.Alive(boss));
            Snapshot.DrawAll(root);
            Assert.AreEqual("Oru down: +5 000 Lode, +10 Antimatter", Object.FindAnyObjectByType<LairsView>().Line.Text);
            Assert.NotNull(Object.FindAnyObjectByType<CombatView>().Felled);
            Assert.IsNull(root.Bodies.Of(boss), "the model itself is gone");
            var fights = Object.FindAnyObjectByType<CombatView>();
            Assert.AreEqual(1, fights.Fx.Bursting, "the shock disc and the embers");
            root.Driver.Step(90);
            Snapshot.DrawAll(root);
            Assert.AreEqual(0, fights.Fx.Bursting, "it is over");
            Assert.IsNull(fights.Felled, "and its parts are gone");
        }

        [Test]
        public void ANewBodyLetsWhoDiedInTheSameTickBeSeenUntilTheNextFrame()
        {
            Game();
            var dead = World.Create();
            World.Bodies.Set(dead, Body.At(default));
            root.Bodies.Add(dead, new GameObject("Dead"));
            World.Destroy(dead);
            var fresh = World.Create();
            World.Bodies.Set(fresh, Body.At(new Vec2(5f, 0f)));
            root.Bodies.Add(fresh, new GameObject("Fresh"));
            Assert.NotNull(root.Bodies.Of(dead), "its explosion still needs its model");
            root.Bodies.Draw();
            Assert.IsNull(root.Bodies.Of(dead));
        }

        [Test]
        public void EveryShipThatIsDestroyedBurstsAndItsOwnHullIsTheWreck()
        {
            Game();
            var fighters = World.Find<Fighter>();
            var pilots = new List<int>();
            for (int tries = 0; tries < 120 && pilots.Count < 2; tries++)
            {
                root.Driver.Step(30);
                pilots.Clear();
                for (int id = 1; id < World.NextId; id++) if (fighters.Has(id) && !World.Ships.Has(id) && World.Bodies.Has(id)) pilots.Add(id);
            }
            Assert.GreaterOrEqual(pilots.Count, 2);
            var fights = Object.FindAnyObjectByType<CombatView>();
            List<int> Wrecks() { var found = new List<int>(); for (int id = 1; id < World.NextId; id++) if (World.Find<Wreck>().Has(id)) found.Add(id); return found; }
            Assert.IsEmpty(Wrecks());
            for (int n = 0; n < 2; n++)
            {
                var foe = pilots[n];
                World.Bodies.Set(1, Body.At(World.Bodies.Get(foe).Pos + new Vec2(0f, 9f)));
                root.Driver.Step(1);
                Snapshot.DrawAll(root);
                fighters.Get(foe).Shield = 0f; fighters.Get(foe).Hp = 0.1f;
                root.Driver.Sim.Send(new Command("combat.fire", foe));
                for (int i = 0; i < 30 && World.Alive(foe); i++) root.Driver.Step(1);
                Assert.IsFalse(World.Alive(foe), "destroyed");
                Snapshot.DrawAll(root);
                Assert.AreEqual(n + 1, fights.Fx.Bursting, "both burst at once");
                Assert.Greater(Wrecks().Count, n, "its wreck is in the world");
                Assert.NotNull(fights.WreckOf(Wrecks()[n])?.Hull, "its own hull, from the first moment");
            }
            root.Driver.Step(45);
            Snapshot.DrawAll(root);
            foreach (var wreck in Wrecks()) Assert.NotNull(fights.WreckOf(wreck), "still there when the smoke is gone");
            root.Driver.Step(45);
            Snapshot.DrawAll(root);
            Assert.AreEqual(0, fights.Fx.Bursting);
            root.Driver.Step(30 * 21);
            Snapshot.DrawAll(root);
            foreach (var id in Wrecks())
            {
                var left = fights.WreckOf(id).Hull;
                Assert.IsTrue(left.Root.gameObject.activeSelf, "nobody looted it: the hull is still there");
                Assert.That((left.Heat > .85f, left.Ash), Is.EqualTo((true, 0f)), "and it still glows (the user, 2027-01-01)");
            }
            var last = Wrecks().Last();
            var hull = fights.WreckOf(last).Hull;
            root.Driver.Sim.Send(new Command(Pickups.Take, last));
            for (int i = 0; i < 300 && World.Find<Wreck>().Has(last); i++) { root.Driver.Step(1); Snapshot.DrawAll(root); }
            Assert.IsFalse(World.Find<Wreck>().Has(last), "its loot is in");
            for (int i = 0; i < 3; i++) { root.Driver.Step(10); Snapshot.DrawAll(root); }
            Assert.AreEqual(0f, hull.Heat, "a second later it is out");
            for (int i = 0; i < 6; i++) { root.Driver.Step(30); Snapshot.DrawAll(root); }
            Assert.IsTrue(!hull.Root || !hull.Root.gameObject.activeSelf, "then it is ash and gone");
            Assert.IsNull(fights.Felled);
        }
    }
}
