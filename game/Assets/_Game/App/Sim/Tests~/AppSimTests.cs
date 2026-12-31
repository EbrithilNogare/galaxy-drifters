using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    public class AppSimTests
    {
        /// <summary>The game's data: every topic of data/ (the repo root is the folder with global.json).</summary>
        internal static DataSet RepoData([CallerFilePath] string here = "") => DataSet.Load(RepoFiles(here), FeatureList.Topics());

        /// <summary>The save with one Cargo module on the Nano: a ship without one takes no ore.</summary>
        internal static SaveData WithCargo(SaveData save)
        {
            save.Stock.Add(new Stocked("cargo", 1, 1));
            save.Setups.Add(new ShipSetup { Ship = "nano", Fitting = new List<Placed> { new Placed("cargo", 1, 2) } });
            return save;
        }

        /// <summary>The text of every file of data/, by topic name (tests change a piece of it to see what the loader refuses).</summary>
        internal static Dictionary<string, string> RepoFiles([CallerFilePath] string here = "")
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(here));
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "repository root not found");
            var files = new Dictionary<string, string>();
            foreach (var f in Directory.GetFiles(Path.Combine(dir.FullName, "data"), "*.json")) files[Path.GetFileNameWithoutExtension(f)] = File.ReadAllText(f);
            return files;
        }

        [Test]
        public void EveryTopicOfDataIsReadAndChecked() =>
            Assert.That(DataSet.Check(new Dictionary<string, string>(), FeatureList.Topics()), Has.Some.Contains("ships.json is missing"));

        [Test]
        public void ThePlayersShipIsTheFirstShipStandingStillAtTheCentre()
        {
            var sim = NewGame.Create(1, RepoData(), out var player);
            ref var b = ref sim.World.Bodies.Get(player);
            Assert.That((b.Pos, b.Prev, b.Vel), Is.EqualTo((Vec2.Zero, Vec2.Zero, Vec2.Zero)));
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo(new SaveData().Flying));
        }

        [Test]
        public void ANewGameTicksAndMovesBodies()
        {
            var sim = NewGame.Create(1, RepoData(), out var player);
            sim.World.Bodies.Get(player).Vel = new Vec2(3, 0);
            sim.Step(30);
            Assert.That(sim.Tick, Is.EqualTo(30));
            Assert.That(sim.World.Bodies.Get(player).Pos.X, Is.GreaterThan(0.5f), "Motion is on (flight's drag slows the push down)");
        }

        [Test]
        public void TheSameSeedGivesTheSameGame() =>
            Assert.That(NewGame.Create(5, RepoData(), out _).Hash(), Is.EqualTo(NewGame.Create(5, RepoData(), out _).Hash()));
    }
}
