using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Bell.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Bell.View.Tests
{
    /// <summary>The Bell on the real game: its key is there only with the module, rings it once, counts its rest down, and the waves show who has no engines.</summary>
    public class BellViewTests
    {
        GameRoot root;
        BellView view;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Game(bool fitted)
        {
            var save = new SaveData { System = "sieve", X = -125f, Y = -150f, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked("bell", 1, 1));
            if (fitted) save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new System.Collections.Generic.List<Placed> { new Placed("bell", 1, 0) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            view = Object.FindAnyObjectByType<BellView>();
            view.Draw();
        }

        [Test]
        public void WithoutTheModuleThereIsNoKey()
        {
            Game(false);
            Assert.IsNull(view.Key);
        }

        [Test]
        public void TheKeyRingsItAndTheWavesShowWhoHasNoEngines()
        {
            Game(true);
            var world = root.Driver.Sim.World;
            var foe = Enumerable.Range(1, world.NextId - 1).First(id => world.Npcs.Has(id) && world.Bodies.Has(id) && !world.Npcs.Get(id).Friendly);
            world.Bodies.Get(foe) = Body.At(world.Bodies.Get(1).Pos + new Vec2(0f, 15f));
            root.Driver.Step(1);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();   // the enemy's ship: Unity runs no frame here
            Assert.IsNotNull(view.Key);
            Assert.IsFalse(view.Runs);
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Draw();
            Assert.IsTrue(BellFeature.Dead(world, foe) && view.Runs, "it rang");
            Assert.AreEqual(1, view.Caught, "a wave round the one it stopped");
            Assert.IsTrue(view.Key.GetComponentsInChildren<Component>().Any(c => c.GetType().GetProperty("text")?.GetValue(c) is string s && s.Contains("20")), "the key says how long it rests");
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(Simulation.Ticks(3f) + 1);
            view.Draw();
            Assert.IsFalse(BellFeature.Dead(world, foe) || view.Runs, "a press while it rests does nothing");
            Assert.AreEqual(0, view.Caught);
        }

        [Test]
        public void TheWavesGiveNoHiddenShipAway()
        {
            Game(true);
            var world = root.Driver.Sim.World;
            var foes = Enumerable.Range(1, world.NextId - 1).Where(id => world.Npcs.Has(id) && world.Bodies.Has(id) && !world.Npcs.Get(id).Friendly).Take(2).ToArray();
            for (var i = 0; i < 2; i++) world.Bodies.Get(foes[i]) = Body.At(world.Bodies.Get(1).Pos + new Vec2(12f - 24f * i, 12f));
            root.Driver.Step(1);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            world.Cloaks.Set(foes[0], new Cloaked { Left = 1000 });
            view.Draw();
            Assert.IsTrue(BellFeature.Dead(world, foes[0]) && BellFeature.Dead(world, foes[1]), "both are stopped");
            Assert.AreEqual(1, view.Caught, "and only the one you see gets a wave");
        }
    }
}
