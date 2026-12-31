using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>Missions: the main mission "Night shift" and Earth's collect contracts (data/missions.json, data/contracts.json), handed in from the cargo at Earth Station, paid in lode and XP.</summary>
    public class MissionsTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);
            return sim;
        }

        static void Dock(Simulation sim, int player, bool docked) => sim.World.Bodies.Get(player) = Body.At(docked ? sim.World.Bodies.Get(2).Pos : new Vec2(0, 300));

        static void Do(Simulation sim, string type, int player)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Lode;   // Core's view of the purse, kept in step by Trade
        static Stock Hold(Simulation sim, int player) => sim.World.Find<Hold>().Get(player).Items;

        [Test]
        public void ANewGameIsOnNightShiftNothingTrackedYetAndEarthOffersCollectJobsAboveTheMarket()
        {
            var sim = Game(out var player);
            var o = Orders(sim, player);
            Assert.That(MissionsFeature.Current(AppSimTests.RepoData(), o).Id, Is.EqualTo("night-shift"));
            Assert.That((o.Track, o.Active.Count, o.Offers.Count(j => !j.Delivers)), Is.EqualTo(((string)null, 0, 4)), "the first step of the chain is taking the order; the Deliver offers come after the four collect ones (DeliverContractTests)");
            var t = ContractTuning.Of(AppSimTests.RepoData());   // data/contracts.json
            foreach (var j in o.Offers.Where(j => !j.Delivers))
            {
                Assert.That(j.Resource, Is.EqualTo("iron"));
                Assert.That(j.N % t.Step, Is.Zero);
                Assert.That(j.N, Is.InRange(150, 300), "0.3 to 0.6 holds of the Nano");
                Assert.That(j.Pay, Is.EqualTo((int)System.Math.Round(j.N * 1.2)), "Iron sells for 1, a contract pays 1.2 times that");
            }
            Assert.That(o.Offers.Where(j => !j.Delivers).Select(j => j.Pay), Is.Ordered, "cheapest first");
        }

        [Test]
        public void TheAmountsFollowTheShipsClassAndTheOresTheMissionsDone()
        {
            var data = AppSimTests.RepoData();
            var order = data.Get(MainMission.Topic()).Select(m => m.Id).ToArray();
            Job[] Table(string ship, string last)
            {
                var save = new SaveData { Level = 40, Xp = 220000, Flying = ship, Missions = new MissionsSave { Done = order.TakeWhile(id => id != last).Append(last).ToList() } };
                save.Ships.Add(new OwnedShip { Id = ship, Paint = "steel", Hp = 100 });
                var jobs = new System.Collections.Generic.List<Job>();
                var sim = NewGame.Create(1, data, out var player, save, 0);
                sim.Step(2);
                for (int k = 0; k < 12; k++) { jobs.AddRange(Orders(sim, player).Offers.Where(j => !j.Delivers && !j.Hunts)); Orders(sim, player).OffersAt = sim.Tick; sim.Step(1); }
                return jobs.ToArray();
            }
            Assert.That(Table("nano", order[0]).Select(j => j.Resource).Distinct(), Is.EqualTo(new[] { "iron" }), "before the Narrows Earth asks for Iron only");
            Assert.That(Table("mids", "copper").Select(j => j.Resource).Distinct(), Is.EquivalentTo(new[] { "iron", "cobalt", "copper" }));
            var far = Table("bigs", "burn");
            Assert.That(far.Select(j => j.Resource), Does.Contain("aurelite").And.Contain("cryonite"));
            Assert.That(far.Select(j => j.N), Is.All.InRange(2100, 4200), "0.3 to 0.6 holds of a Big Speed with Cargo M1 in a third of its 42 cells: a ship nobody fitted yet");
            Assert.That(Table("maxt", "burn").Select(j => j.N), Is.All.InRange(6750, 13500));
            var t = ContractTuning.Of(data);
            foreach (var s in data.Get(Ships.Topic()))
                Assert.That(MissionsSystem.Amount(t, GD.Core.Sim.Hold.Standard(data, s), t.Loads.Max()), Is.LessThanOrEqualTo(Loadout.Ceiling(data, s, s.Level)), s.Id + ": Cargo modules can hold the biggest order");
        }

        [Test]
        public void AnOreIsMinedWhereTheShipIsWhenItIsThereElseInAReachedSystem()
        {
            var data = AppSimTests.RepoData();
            var missions = data.Get(MainMission.Topic());
            var o = new Orders { MainDone = missions.Select(m => m.Id).ToList() };
            string In(string here, string ore, in Orders orders) => MissionsSystem.Source(ContractTuning.Of(data), missions, orders, "sol", here, ore)?.System;
            Assert.That(In("fence", "copper", o), Is.EqualTo("fence"));
            Assert.That(In("sol", "copper", o), Is.EqualTo("narrows"), "the first system a mission led to that has it");
            Assert.That(In("sol", "copper", new Orders { MainDone = new System.Collections.Generic.List<string>() }), Is.Null, "a new pilot has reached none");
        }

        [Test]
        public void OffersChangeAfterTenMinutesAndDoNotTouchTheWorldsRandomNumbers()
        {
            var with = Game(out var player);
            var first = Orders(with, player).Offers.Select(j => j.N).ToArray();
            with.Step(10 * 60 * Simulation.TickRate);
            Assert.That(Orders(with, player).OffersAt, Is.GreaterThan(10 * 60 * Simulation.TickRate));
            Assert.That(Orders(with, player).Version, Is.GreaterThan(1), "offered again");
            var again = Game(out _);
            Assert.That(Orders(again, player).Offers.Select(j => j.N), Is.EqualTo(first), "the same game offers the same");
        }

        [Test]
        public void AContractIsTakenAnywhereUpToThreeAndPaysWhenTheLastPieceIsHandedInAtTheStation()
        {
            var sim = Game(out var player);
            Dock(sim, player, false);
            var offer = Orders(sim, player).Offers[0];
            Do(sim, MissionsFeature.AcceptOf(0), player);
            Assert.That(Orders(sim, player).Active.Single().N, Is.EqualTo(offer.N));
            Do(sim, MissionsFeature.AcceptOf(0), player);
            Do(sim, MissionsFeature.AcceptOf(0), player);
            Do(sim, MissionsFeature.AcceptOf(0), player);
            Assert.That(Orders(sim, player).Message, Does.Contain("slots"));
            Assert.That(Orders(sim, player).Active.Count, Is.EqualTo(3));

            Hold(sim, player).Add("iron", offer.N - 10);
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Contract(0)), player);
            Assert.That(Orders(sim, player).Message, Is.EqualTo("Hand it in at Earth Station."));
            Dock(sim, player, true);
            var lode = Lode(sim, player);
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Contract(0)), player);
            Assert.That((Orders(sim, player).Active[0].Done, Hold(sim, player).Of("iron"), Lode(sim, player)), Is.EqualTo((offer.N - 10, 0, lode)), "a part handed in, nothing paid yet");
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Contract(0)), player);
            Assert.That(Orders(sim, player).Message, Is.EqualTo("No Iron in the hold."));

            var xp = GameSave.Capture(sim, player, null, 0).Xp;
            Hold(sim, player).Add("iron", 50);
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Contract(0)), player);
            Assert.That(Lode(sim, player), Is.EqualTo(lode + offer.Pay), "paid through the wallet, folded into the purse by Trade");
            Assert.That(Hold(sim, player).Of("iron"), Is.EqualTo(40), "only what was still wanted");
            Assert.That((Orders(sim, player).Active.Count, Orders(sim, player).ContractsDone), Is.EqualTo((2, 1)));
            Assert.That(GameSave.Capture(sim, player, null, 0).Xp, Is.EqualTo(xp + 40), "data/xp.json contract");
        }

        [Test]
        public void NightShiftTakesItsIronInPartsThenPastMarsIsTheMissionAndTheOrderOnTheHud()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Hold(sim, player).Add("iron", 60);
            var lode = Lode(sim, player);
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Main), player);
            Assert.That(Orders(sim, player).Progress, Is.EqualTo(60));
            Hold(sim, player).Add("iron", 100);
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Main), player);
            var o = Orders(sim, player);
            Assert.That((o.MainDone.Single(), o.Progress, Hold(sim, player).Of("iron")), Is.EqualTo(("night-shift", 0, 45)));
            Assert.That(Lode(sim, player), Is.EqualTo(lode + 600));
            Assert.That(sim.World.Find<Antimatter>().Get(player).Amount, Is.EqualTo(5), "data/missions.json night-shift");
            sim.Step(60);
            Assert.That(GameSave.Capture(sim, player, null, 0).Antimatter, Is.EqualTo(5), "paid once, and the save keeps it");
            Assert.That(MissionsFeature.Current(AppSimTests.RepoData(), o).Id, Is.EqualTo("past-mars"), "the next mission of the chapter");
            Assert.That(o.Track, Is.Null, "nothing was tracked, so nothing is now");
        }

        [Test]
        public void DroppingAContractKeepsTheTrackOnTheSameOrder()
        {
            var sim = Game(out var player);
            for (int i = 0; i < 3; i++) Do(sim, MissionsFeature.AcceptOf(0), player);
            Do(sim, MissionsFeature.TrackOf(MissionsFeature.Contract(2)), player);
            var tracked = Orders(sim, player).Active[2];
            Do(sim, MissionsFeature.DropOf(0), player);
            Assert.That(Orders(sim, player).Track, Is.EqualTo("c1"));
            Assert.That(Orders(sim, player).Active[1].N, Is.EqualTo(tracked.N));
            Do(sim, MissionsFeature.DropOf(1), player);
            Assert.That(Orders(sim, player).Track, Is.EqualTo("m"), "back to the main mission");
            Do(sim, MissionsFeature.TrackOf("c9"), player);
            Assert.That(Orders(sim, player).Message, Is.EqualTo("Nothing to track."));
        }

        [Test]
        public void TheSaveKeepsMissionsAndContractsAndALoadMakesThemFitTodaysData()
        {
            var sim = Game(out var player);
            Do(sim, MissionsFeature.AcceptOf(1), player);
            Dock(sim, player, true);
            Hold(sim, player).Add("iron", 25);
            Do(sim, MissionsFeature.GiveOf(MissionsFeature.Main), player);
            var save = GameSave.Capture(sim, player, null, 0);
            Assert.That((save.Missions.Progress, save.Missions.Contracts.Count, save.Missions.Track), Is.EqualTo((25, 1, "c0")), "the first contract taken is tracked while nothing is");

            save.Missions.Done.Add("no-such-mission");
            save.Missions.Contracts.Add(new SavedJob("unobtainium", 10, 0, 12, 0));
            save.Missions.Progress = 100000;
            var loaded = NewGame.Create(1, AppSimTests.RepoData(), out var p2, save, 0);
            loaded.Step(1);
            var o = Orders(loaded, p2);
            Assert.That((o.MainDone.Count, o.Progress, o.Active.Count, o.Offers.Count(j => !j.Delivers)), Is.EqualTo((0, 114, 1, 4)), "the game does not see the unknown, progress short of done, new offers");
            Assert.That(GameSave.Capture(loaded, p2, save, 0).Missions.Done, Is.EqualTo(new[] { "no-such-mission" }), "a newer version finds its finished mission again");
        }

        [Test]
        public void TheBriefingNumbersComeFromData()
        {
            var d = AppSimTests.RepoData();
            var m = d.Get(MainMission.Topic()).Single(x => x.Id == "pulse");
            Assert.That((m.Xp, m.Rec, m.BestShip), Is.EqualTo((60, 11, "Mid Speed")));
            var c = ContractTuning.Of(d);
            Assert.That((c.Xp, c.Rec, c.BestShip), Is.EqualTo((40, 3, "Transporter")));
        }
    }
}
