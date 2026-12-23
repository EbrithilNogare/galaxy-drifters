using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Silk Cargo (Wenna, the user's pick 2026-12-23): a T of four cells that holds twice as much as Cargo of its size; its technology comes from the web in Wehla, Skein Station sells it for silk.</summary>
    public class SilkCargoTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        readonly FitRules rules = new FitRules(Data);

        float Hold(params Placed[] fitting) => rules.Report("mili", fitting.ToList()).Stats.Cargo - rules.Report("mili", new List<Placed>()).Stats.Cargo;

        [Test]
        public void ItHoldsTwiceAsMuchAsCargoOnFourCells()
        {
            for (var mark = 3; mark <= 4; mark++) Assert.That(Hold(new Placed("silkcargo", mark, 0)), Is.EqualTo(2f * Hold(new Placed("cargo", mark, 0))).Within(.01f), "M" + mark + ": both take four cells");
            Assert.That(Hold(new Placed("silkcargo", 2, 0)), Is.EqualTo(4f * Hold(new Placed("cargo", 2, 0))).Within(.01f), "M2 Cargo takes two cells");
            Assert.That(Hold(new Placed("silkcargo", 1, 0)), Is.EqualTo(8f * Hold(new Placed("cargo", 1, 0))).Within(.01f), "M1 Cargo takes one");
        }

        [Test]
        public void ItIsATAndTurnedItsStemPointsToTheRight()
        {
            var mili = rules.Ship("mili").Shape;   // 3 x 3 cells
            int[] Covered(bool turned) => Enumerable.Range(0, 9).Where(c => rules.At(mili, new List<Placed> { new Placed("silkcargo", 1, 0, turned) }, c) == 0).ToArray();
            Assert.That(Covered(false), Is.EqualTo(new[] { 0, 1, 2, 4 }));
            Assert.That(Covered(true), Is.EqualTo(new[] { 0, 3, 4, 6 }));
        }

        [TestCase("slowly-wehla", false)] [TestCase("burn", true)]
        public void SkeinStationSellsItForSilkOnceTheHeartOfTheWebWasFound(string next, bool known)
        {
            var at = StarSystem.Find(Data, "wehla").Stations[0].At;
            var save = new SaveData { System = "wehla", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Lode = 1_000_000 };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != next).ToList(), Track = MissionsFeature.Main };
            save.Lab.Done.Add("wenna");
            save.Lab.Parts = 9;
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(5);
            sim.World.Find<Salvage>().Get(player).Items.Add("silk", 30);
            sim.Send(new Command(TradeFeature.BuyOf("silkcargo", 3), player));
            sim.Step(2);
            Assert.That(sim.World.Find<Purse>().Get(player).Message, Is.EqualTo(known ? null : ModuleCosts.BuyTerms.NoTech + "."));
            Assert.That(Locker.Of(sim.World, player).Items.Count("silkcargo", 3), Is.EqualTo(known ? 1 : 0));
        }
    }
}
