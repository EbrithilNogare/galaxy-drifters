using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>A save that names a ship class this version does not know loads: the ship and its fitting are kept aside and written back, so the version that knows the class has them again.</summary>
    public class SaveGoneShipTests
    {
        static readonly SaveRules Full = SaveSamples.Rules();

        /// <summary>The sample ships without <paramref name="gone"/>, the free ship the Nano.</summary>
        static SaveRules Without(string gone) => new SaveRules(id => id == gone ? (ShipShape?)null : Full.Ship(id), Full.Letters, () => "sol", () => "nano");

        static string Ships(SaveData d) => string.Join(" ", d.Ships.OrderBy(s => s.Id, StringComparer.Ordinal).Select(s => $"{s.Id},{s.Paint},{s.Hp}"));

        static string Setups(string text) => string.Join(" ", Json.Parse(text).Need("setups").Items.Select(s => s.Need("id").AsString() + ":" + s.Need("fit").AsString()));

        [TestCase("nano"), TestCase("mili"), TestCase("micro")]
        public void ReadWithoutAClassWrittenAndReadWithItTheShipAndItsFittingAreBack(string gone)
        {
            var rules = Without(gone);
            var d = Save.Read(SaveSamples.RichText, rules);
            Assert.That(d.Ships.Select(s => s.Id), Does.Not.Contain(gone), "the game does not see it");
            Assert.That(d.Setups.Select(s => s.Ship), Does.Not.Contain(gone));
            Assert.That(d.Flying, Is.Not.EqualTo(gone));
            Assert.That(d.KeptSetups.Select(s => s.Ship), Is.EqualTo(new[] { gone }));
            Assert.That(d.Notes, Has.Some.Contains("\"" + gone + "\""));

            var text = Save.Write(GameSave.Copy(d), rules);   // a capture starts from a copy
            text = Save.Write(Save.Read(text, rules), rules);   // and it survives any number of starts
            var back = Save.Read(text, Full);
            Assert.That(Ships(back), Is.EqualTo(Ships(SaveSamples.Rich())));
            Assert.That(Setups(text), Is.EqualTo(Setups(SaveSamples.RichText)));
            Assert.That((back.KeptShips.Count, back.KeptSetups.Count, back.Notes.Count), Is.EqualTo((0, 0, 0)));
            AssertRest(back);
        }

        [Test]
        public void WhenTheShipFlownIsUnknownAnotherOwnedShipIsFlownAsItWasBuilt()
        {
            var d = Save.Read(SaveSamples.RichText, Without("mili"));
            Assert.That((d.Flying, d.Ships.Single().Id, d.Ships.Single().Hp), Is.EqualTo(("nano", "nano", 80)));
            Assert.That(d.KeptShips.Single().Id, Is.EqualTo("mili"));
            var built = SaveSamples.Rich().Setups.Single(s => s.Ship == "nano").Fitting.Select(p => (p.Module, p.Cell));
            Assert.That(d.Setups.Single(s => s.Ship == "nano").Fitting.Select(p => (p.Module, p.Cell)), Is.EquivalentTo(built));
            Assert.That(d.Notes, Has.Some.Contains("flying \"nano\""));
            AssertRest(d);
        }

        [Test]
        public void WithNoOtherShipTheFreeShipIsFlownWithAnEngine()
        {
            var text = SaveSamples.RichText.Replace("{\"id\":\"nano\",\"paint\":\"steel\",\"hp\":80},", "").Replace(",{\"id\":\"nano\",\"fit\":\"A100b101C102H103F104\"}", "");
            var d = Save.Read(text, Without("mili"));
            Assert.That((d.Flying, d.Ships.Single().Id, d.Ships.Single().Hp), Is.EqualTo(("nano", "nano", 0)), "HP 0 flown: the loader gives full HP");
            var engine = d.Setups.Single(s => s.Ship == "nano").Fitting.Single();
            Assert.That((engine.Module, engine.Mark, engine.Cell), Is.EqualTo(("thruster", 1, 3)));
            var back = Save.Read(Save.Write(d, Without("mili")), Full);
            Assert.That(back.Ships.Select(s => s.Id), Is.EquivalentTo(new[] { "nano", "mili" }));
        }

        [Test]
        public void AModuleSoldWhileTheShipWasKeptIsLeftOutOfItsFittingSoTheSaveStillLoads()
        {
            var rules = Without("mili");
            var d = Save.Read(SaveSamples.RichText, rules);
            var lasers = d.Stock.FindIndex(s => s.Module == "laser" && s.Mark == 4);
            d.Stock[lasers] = new Stocked("laser", 4, 1);   // the Mili's fitting uses two
            var back = Save.Read(Save.Write(d, rules), Full);
            Assert.That(back.Setups.Single(s => s.Ship == "mili").Fitting.Count(p => p.Module == "laser"), Is.EqualTo(1));
        }

        [TestCase("A100", null)]
        [TestCase("Z100", null)]   // a module letter of a newer version
        [TestCase("A10", "4 characters per module")]
        [TestCase("A500", "not a letter, a mark and a cell")]
        [TestCase("1100", "not a letter, a mark and a cell")]
        [TestCase("A1_0", "not a letter, a mark and a cell")]
        [TestCase("A100B100", "not a letter, a mark and a cell")]
        public void AKeptFittingIsCheckedForItsFormOnly(string fit, string says)
        {
            var text = SaveSamples.RichText.Replace("{\"id\":\"micro\",\"fit\":\"A100\"}", "{\"id\":\"micro\",\"fit\":\"" + fit + "\"}");
            if (says == null) Assert.That(Save.Read(text, Without("micro")).KeptSetups.Single().Fit, Is.EqualTo(fit));
            else Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Without("micro"))).Message, Does.Contain(says));
        }

        [Test]
        public void WhatIsKeptHasTheLimitsOfAHostileSave()
        {
            var cells = "0123456789abcdefghijklmnopqrstuvwxyz";
            var longest = string.Concat(Enumerable.Range(0, 36 * 36).Select(i => "A1" + cells[i / 36] + cells[i % 36]));
            void Refused(string text, string says) => Assert.That(Assert.Throws<FormatException>(() => Save.Read(text, Full)).Message, Does.Contain(says));
            string WithShips(int n) => SaveSamples.RichText.Replace("\"ships\":[", "\"ships\":[" + string.Concat(Enumerable.Range(0, n).Select(i => "{\"id\":\"new" + i + "\",\"paint\":\"steel\",\"hp\":1},")));
            string WithSetups(int n, string fit) => SaveSamples.RichText.Replace("\"setups\":[", "\"setups\":[" + string.Concat(Enumerable.Range(0, n).Select(i => "{\"id\":\"new" + i + "\",\"fit\":\"" + fit + "\"},")));
            Assert.That(Save.Read(WithShips(16), Full).KeptShips, Has.Count.EqualTo(16));
            Refused(WithShips(17), "more than 16 ships");
            Assert.That(Save.Read(WithSetups(16, "A100"), Full).KeptSetups, Has.Count.EqualTo(16));
            Refused(WithSetups(17, "A100"), "more than 16 fittings");
            Assert.That(Save.Read(WithSetups(1, longest), Full).KeptSetups.Single().Fit, Has.Length.EqualTo(longest.Length));
            Refused(WithSetups(1, longest + "A100"), "at most 5184");
            Refused(WithShips(2).Replace("new1", "new0"), "owned twice");
            Refused(WithSetups(2, "A100").Replace("new1", "new0"), "two setups");
            Refused(WithShips(1).Replace("new0", new string('a', 33)), "ship id must be");
        }

        [Test]
        public void WriteRefusesAnUnknownClassOutsideWhatIsKept()
        {
            Assert.Throws<FormatException>(() => Save.Write(SaveSamples.Rich(), Without("nano")));
            Assert.Throws<FormatException>(() => Save.Write(SaveSamples.Rich(), Without("mili")));
            var d = Save.Read(SaveSamples.RichText, Without("nano"));
            d.Flying = "nano";
            Assert.Throws<FormatException>(() => Save.Write(d, Without("nano")), "a kept ship is not flown");
        }

        [Test]
        public void WithoutAFreeShipAnUnknownShipFlownIsRefused() =>
            Assert.Throws<FormatException>(() => Save.Read(SaveSamples.RichText.Replace("mili", "ghost"), Full));

        static void AssertRest(SaveData d)
        {
            var rich = SaveSamples.Rich();
            Assert.That((d.Lode, d.Antimatter, d.Xp, d.Level), Is.EqualTo((rich.Lode, rich.Antimatter, rich.Xp, rich.Level)));
            Assert.That(d.Stock, Has.Count.EqualTo(rich.Stock.Count));
            Assert.That(d.Cargo.Take(3), Is.EqualTo(rich.Cargo.Take(3)));
            Assert.That((d.Lab.Cells, d.Missions.ContractsDone), Is.EqualTo((rich.Lab.Cells, rich.Missions.ContractsDone)));
        }
    }
}
