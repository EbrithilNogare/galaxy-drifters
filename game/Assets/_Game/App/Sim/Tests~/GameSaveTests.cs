using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Levels.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The running game as a save and back, in the whole game (docs/architecture.md → Save). Only command strings and system names: no feature's type is named here, so deleting a feature
    /// by the removal list keeps this assembly building. Each feature's own load rules are tested in its Tests~.</summary>
    public class GameSaveTests
    {
        public const long Now = 1_800_000_000;   // the caller's clock, unix seconds

        static DataSet Repo() => AppSimTests.RepoData();
        static SaveRules Rules() => GameSave.Rules(Repo());
        static string Text(SaveData d) => Save.Write(d, Rules());

        /// <summary>The first hour, as tests/scenarios/trade-fit.json plays it, then one more rock in the hold and a craft in the lab.</summary>
        public static Simulation Played(out int player)
        {
            var sim = NewGame.Create(1, Repo(), out player);
            void At(int tick, string type, int entity, float x = 0, float y = 0)
            {
                sim.Step(tick - sim.Tick - 1);
                sim.Send(new Command(type, entity, new Vec2(x, y)));
                sim.Step();
            }
            At(2, Pickups.Take, 8); At(255, Pickups.Take, 9);
            At(701, "move.to", player, 89, 6);
            At(1001, "trade.sell", player);
            At(1006, "trade.buy:repair:1", player);
            At(1011, "fit.place:repair:1", player, 1, 0);
            At(1030, "levels.grant", player, LevelTuning.Of(Repo()).PerLevel);   // data/levels.json: one level
            At(1031, "lab.away:10800", player);
            At(1040, "lab.craft:cell", player);
            At(1041, Pickups.Take, 10);
            sim.Step(1500);
            return sim;
        }

        [Test]
        public void ANewGameSavesWhatTheStartKitGivesAndNothingElse()
        {
            var data = Repo();
            var sim = NewGame.Create(1, data, out var player);
            sim.Step();
            var saved = GameSave.Capture(sim, player, new SaveData(), Now);
            var lab = saved.Lab;
            Assert.That((lab.Queue.Count, lab.Done.Count, lab.Cells, lab.Parts, lab.Upgrade, lab.Research, lab.Zone, lab.Saved), Is.EqualTo((0, 0, 0, 0, "", "", "frontier", Now)), "a new lab, saved now, in Sol (a frontier system)");
            var kit = StartKit.Of(data);
            var expected = new SaveData { Lode = kit.Lode, Shield = (int)sim.World.Stats.Get(player).Shield, Lab = lab };
            expected.Ships[0].Hp = Ships.Find(data, expected.Flying).Hull;
            expected.Stock = kit.Modules.Select(m => new Stocked(m.module, m.mark, m.count)).ToList();
            expected.Setups.Add(new ShipSetup { Ship = kit.Ship, Fitting = kit.Fitting.ToList() });
            foreach (var (id, n) in new[] { ("ships", 1), ("galaxies", 1), ("milkystars", saved.Achievements.Counts.Find(c => c.Id == "milkystars").N) }) expected.Achievements.Counts.Add(new SavedCount(id, n));   // the record: a ship, the first galaxy, the home system
            Assert.That(Text(saved), Is.EqualTo(Text(expected)));
        }

        [Test]
        public void AGamePlayedSavedAndLoadedSavesTheSameTextAndRunsTheSame()
        {
            var played = Played(out var player);
            var first = GameSave.Capture(played, player, null, Now);
            Assert.That((first.Lode, first.Xp, first.Level, first.Cargo.Sum(), first.Lab.Queue.Count), Is.EqualTo((246, 5 + LevelTuning.Of(Repo()).PerLevel, 2, 23, 1)), "the play changed what is saved");
            Assert.That(first.Stock.Single(s => s.Module == "repair").Count, Is.EqualTo(1));
            var text = Text(first);
            TestContext.Out.WriteLine(text);

            var loaded = NewGame.Create(9, Repo(), out var again, Save.Read(text, Rules()), Now);
            var second = Text(GameSave.Capture(loaded, again, Save.Read(text, Rules()), Now));
            Assert.That(second, Is.EqualTo(text), "capture, write, read, load, capture, write: the same text");

            var twin = NewGame.Create(9, Repo(), out var twinPlayer, Save.Read(second, Rules()), Now);
            foreach (var game in new[] { loaded, twin })
            {
                game.Step(5);
                game.Send(new Command(Pickups.Take, 6));
                game.Step(300);
            }
            Assert.That(twin.Hash(), Is.EqualTo(loaded.Hash()), "two games from the same save run the same");
            Assert.That(Text(GameSave.Capture(twin, twinPlayer, null, Now)), Is.EqualTo(Text(GameSave.Capture(loaded, again, null, Now))));
        }

        [Test]
        public void ASaveAtTheLimitsThatEarnsMoreStillWrites()
        {
            var data = Repo();
            var save = new SaveData { X = 89, Y = 6, Lode = Save.MaxSingle, Xp = Save.MaxSingle, Level = Save.MaxLevel, Shield = Save.MaxSingle };
            save.Ships[0].Hp = Save.MaxSingle;
            save.Stock.Add(new Stocked("repair", 1, Save.MaxCount));
            save.Cargo.AddRange(Enumerable.Repeat(Save.MaxCount, data.Get(Resource.Topic()).Count));
            var text = Text(save);
            var sim = NewGame.Create(1, data, out var player, Save.Read(text, Rules()), Now);
            sim.Step(2);
            sim.Send(new Command("trade.sell:iron", player));   // lode over the limit
            sim.Send(new Command("levels.grant", player, new Vec2(60, 0)));
            sim.Step(2);
            Assert.That(sim.World.Find<Wallet>().Get(player).Lode, Is.GreaterThan(Save.MaxSingle + 300), "the sale went over the limit, by more than the buy costs");
            Assert.That(sim.World.Find<Rank>().Get(player).Level, Is.EqualTo(Save.MaxLevel), "XP stops at the highest level");
            sim.Send(new Command("trade.buy:repair:1", player));   // one copy over the limit
            sim.Step(2);
            Assert.That(sim.World.Lockers.Get(player).Items.Count("repair", 1), Is.EqualTo(Save.MaxCount + 1));
            var saved = GameSave.Capture(sim, player, Save.Read(text, Rules()), Now);
            Assert.DoesNotThrow(() => Text(saved));
            Assert.That((saved.Lode, saved.Level, saved.Stock.Single(s => s.Module == "repair").Count), Is.EqualTo((Save.MaxSingle, Save.MaxLevel, Save.MaxCount)));
        }

        static string[] OldSaves()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            return Directory.GetFiles(Path.Combine(dir.FullName, "tests", "saves"), "*.json").OrderBy(f => f).ToArray();
        }

        [TestCaseSource(nameof(OldSaves))]
        public void EveryOldSaveStartsAGameAndSavesBackAValidSave(string file)
        {
            var save = Save.Read(File.ReadAllText(file), Rules());
            var sim = NewGame.Create(1, Repo(), out var player, save, Now);
            sim.Step(30);
            var text = Text(GameSave.Capture(sim, player, save, Now));
            Assert.That(Save.Read(text, Rules()).Flying, Is.EqualTo(save.Flying));
        }

        /// <summary>What each feature's system owns in the save, as text, to see it carried through when the feature is out.</summary>
        static string Owned(string system, SaveData d)
        {
            switch (system)
            {
                case "FitSystem": return string.Join("|", d.Setups.OrderBy(s => s.Ship, System.StringComparer.Ordinal).Select(s => s.Ship + ":" + string.Join(",", s.Fitting.OrderBy(q => q.Cell).Select(q => q.Module + q.Mark + "@" + q.Cell + q.Turned))));
                case "TradeSystem": return d.Lode.ToString();
                case "LevelsSystem": return d.Xp + "/" + d.Level;
                case "LabSystem": return Text(new SaveData { Lab = d.Lab });
                case "CombatSystem": return d.Shield + "/" + d.Ships.Single(s => s.Id == d.Flying).Hp;
                case "MiningSystem": return string.Join(",", d.Cargo).TrimEnd('0', ',');
                default: return d.System;
            }
        }

        [TestCase("FitSystem"), TestCase("TradeSystem"), TestCase("LevelsSystem"), TestCase("LabSystem"), TestCase("CombatSystem"), TestCase("MiningSystem"), TestCase("Pilots")]
        public void AGameWithoutAFeatureLoadsAndSavesAndCarriesItsFieldsThrough(string name)
        {
            var data = Repo();
            var played = Played(out var p);
            var basis = Save.Read(Text(GameSave.Capture(played, p, null, Now)), Rules());
            var systems = FeatureList.Systems(data);
            Assert.That(systems.Count(s => s.GetType().Name == name), Is.EqualTo(1), "the system is in the game");
            var sim = new Simulation(1, systems.Where(s => s.GetType().Name != name).ToArray());
            var player = NewGame.Start(sim, data, basis, Now + 600);
            sim.Step(300);
            var saved = GameSave.Capture(sim, player, basis, Now + 600);
            Assert.That(Owned(name, saved), Is.EqualTo(Owned(name, basis)), $"without {name} its fields stay as they were");
            Assert.DoesNotThrow(() => Save.Read(Text(saved), Rules()));
        }

        [Test]
        public void CaptureLeavesTheBasisAsItWas()
        {
            var played = Played(out var p);
            var basis = new SaveData();
            var before = Text(basis);
            GameSave.Capture(played, p, basis, Now);
            Assert.That(Text(basis), Is.EqualTo(before));
        }
    }
}
