using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The Deliver contracts (data/contracts.json "deliver"; docs/design/08-progress.md → Contracts): offered next to the collect ones, only to the stations of other star systems; the goods are loaded at the exchange's dock with the hand-in command
    /// (when the hold has room) and handed over, with the same command, at the destination's dock in that system, which pays pieces x jumps x rate; they are lost with the ship; the save keeps them in two optional words.</summary>
    public class DeliverContractTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly ContractTuning Tuning = ContractTuning.Of(Data);
        static readonly DeliverTuning Deliver = Tuning.Deliver;

        /// <summary>A game in <paramref name="system"/>, over its first station when <paramref name="docked"/>.</summary>
        static Simulation Game(string system, out int player, bool docked = true, SaveData save = null, bool drive = true)
        {
            save = save ?? new SaveData();
            if (save.Setups.Count == 0) AppSimTests.WithCargo(save);
            if (drive)   // Deliver contracts come with the jump drive: the mission that gives it is done
            {
                save.Missions = save.Missions ?? new MissionsSave();
                if (!save.Missions.Done.Contains("past-mars")) save.Missions.Done.Add("past-mars");
            }
            save.System = system; save.Home = system;
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            if (docked) sim.World.Bodies.Get(player) = Body.At(DockPos(sim));
            return sim;
        }

        /// <summary>Where the first dock of the system is.</summary>
        static Vec2 DockPos(Simulation sim)
        {
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Docks.Has(id) && sim.World.Bodies.Has(id)) return sim.World.Bodies.Get(id).Pos;
            throw new System.InvalidOperationException("no dock");
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static Stock Hold(Simulation sim, int player) => sim.World.Find<Hold>().Get(player).Items;
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Lode;

        static void Do(Simulation sim, int player, string type)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        static int Deliveries(Simulation sim, int player) => Orders(sim, player).Offers.Count(j => j.Delivers);

        static Job Take(Simulation sim, int player, string to = "narrows", int n = 300)
        {
            ref var o = ref Orders(sim, player);
            var route = Deliver.Route(to);
            var job = new Job { Resource = "iron", N = n, Pay = MissionsFeature.DeliverPay(Deliver, n, route.Jumps), To = to };
            o.Active.Add(job);
            o.Version++;
            return job;
        }

        [Test]
        public void TheExchangeOffersTwoDeliveriesAfterTheFourCollectJobsToStationsOfOtherSystemsAndNeverToSol()
        {
            var sim = Game("sol", out var p);
            var offers = Orders(sim, p).Offers;
            Assert.That((offers.Count(j => !j.Delivers), offers.Count(j => j.Delivers)), Is.EqualTo((4, 2)));
            Assert.That(offers.Take(4).All(j => !j.Delivers), Is.True, "the collect offers come first, as they did");
            foreach (var j in offers.Where(j => j.Delivers))
            {
                var route = Deliver.Route(j.To);
                Assert.That(route, Is.Not.Null, j.To);
                Assert.That(j.To, Is.Not.EqualTo("sol"));
                Assert.That(Deliver.Amounts, Does.Contain(j.N));
                Assert.That(Deliver.Resources, Does.Contain(j.Resource));
                Assert.That(j.Pay, Is.EqualTo((int)System.Math.Round(j.N * route.Jumps * Deliver.Rate)), "pieces x jumps x rate");
                Assert.That((j.Done, j.Aboard), Is.EqualTo((0, false)));
                Assert.That(MissionsFeature.Line(Data, Tuning, j), Does.Contain(route.Station).Or.Contain(route.Name).Or.Contain(j.N.ToString()), "Earth's words are filled in");
                Assert.That(MissionsFeature.Line(Data, Tuning, j), Does.Not.Contain("{"));
            }
            Assert.That(offers.Where(j => j.Delivers).Select(j => j.Pay), Is.Ordered);
        }

        [Test]
        public void NoDeliverOfferComesBeforeTheJumpDriveAndTheyAreOfferedAtOnceWhenItIsGiven()
        {
            var sim = Game("sol", out var p, drive: false);
            Assert.That((Orders(sim, p).Offers.Count(j => !j.Delivers), Deliveries(sim, p)), Is.EqualTo((4, 0)), "no drive, no Deliver offer");
            sim.Step(Simulation.Ticks(Tuning.RefreshMinutes * 60f) + 1);
            Assert.That(Deliveries(sim, p), Is.EqualTo(0), "not after a refresh either");

            var main = Data.Get(MainMission.Topic()).Single(m => m.Gives == Deliver.Technology);
            Orders(sim, p).MainDone.Add(main.Id);
            sim.Step(Simulation.Ticks(Tuning.RefreshMinutes * 60f) + 1);
            Assert.That(Deliveries(sim, p), Is.EqualTo(Deliver.Offers), "with the drive they are offered");
        }

        [Test]
        public void NoOfferEverGoesToTheSystemTheShipIsInOrToTheExchangesOwn()
        {
            foreach (var system in new[] { "narrows", "shallows", "sieve", "greyfield" })
            {
                var sim = Game(system, out var p, docked: false);
                for (int refresh = 0; refresh < 12; refresh++)
                {
                    foreach (var j in Orders(sim, p).Offers.Where(j => j.Delivers)) Assert.That(j.To, Is.Not.EqualTo(system).And.Not.EqualTo("sol"), system);
                    sim.Step(Simulation.Ticks(Tuning.RefreshMinutes * 60f) + 1);
                }
                Assert.That(Deliveries(sim, p), Is.EqualTo(2), system);
            }
        }

        [Test]
        public void TheCollectOffersAreTheSameWithOrWithoutTheDeliverOnes()
        {
            var plain = new Dictionary<string, string>(AppSimTests.RepoFiles());
            var text = plain["contracts"];
            var cut = text.IndexOf(",\n    \"deliver\"");
            Assert.That(cut, Is.GreaterThan(0));
            plain["contracts"] = text.Substring(0, cut) + " }\n]\n";
            var without = DataSet.Load(plain, FeatureList.Topics());
            var a = NewGame.Create(1, without, out var pa, null, 0); a.Step(3);
            var b = Game("sol", out var pb, docked: false);
            Assert.That(Orders(a, pa).Offers.Count, Is.EqualTo(4));
            Assert.That(Orders(b, pb).Offers.Take(4).Select(j => (j.Resource, j.N, j.Pay, j.Line)), Is.EqualTo(Orders(a, pa).Offers.Select(j => (j.Resource, j.N, j.Pay, j.Line))));
        }

        [Test]
        public void LoadingNeedsTheExchangesDockAndRoomForAllThePiecesAndTakesNoSpaceOnceAboard()
        {
            var sim = Game("sol", out var p, docked: false);
            var cap = sim.World.Find<Hold>().Get(p).Capacity;   // the ship's one Cargo module (Mining writes it every tick)
            Assert.That(cap, Is.GreaterThan(10));
            Take(sim, p, "narrows", cap);
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Active[0].Aboard, Orders(sim, p).Message), Is.EqualTo((false, "Load the " + cap + " Iron at Earth Station.")), "not at the dock");

            sim = Game("sol", out p);
            Take(sim, p, "narrows", cap + 1);
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Active[0].Aboard, Orders(sim, p).Message), Is.EqualTo((false, "No room for " + (cap + 1) + " Iron: make " + (cap + 1) + " pieces of room in the hold.")));
            Orders(sim, p).Active.Clear();
            Take(sim, p, "narrows", cap);
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Active[0].Aboard, Orders(sim, p).Message), Is.EqualTo((true, (string)null)));
            Take(sim, p, "narrows", 1);
            Do(sim, p, MissionsFeature.GiveOf("c1"));
            Assert.That((Orders(sim, p).Active[1].Aboard, Orders(sim, p).Message.StartsWith("No room", System.StringComparison.Ordinal)), Is.EqualTo((false, true)), "the room of the goods already aboard is not counted twice");
            Orders(sim, p).Active.RemoveAt(1);
            Assert.That(Hold(sim, p).Total, Is.Zero, "the goods are no ore: nothing in the hold, nothing to sell");
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That(Orders(sim, p).Message, Is.EqualTo("Hand it over at Rime Station in The Narrows."), "aboard: the next press is for the destination");
        }

        [Test]
        public void AFullHoldOfOreStopsTheLoadingUntilRoomIsMade()
        {
            var sim = Game("sol", out var p);
            var cap = sim.World.Find<Hold>().Get(p).Capacity;
            Take(sim, p, "narrows", cap / 2);
            Hold(sim, p).Add("iron", cap - cap / 2 + 1);
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That(Orders(sim, p).Message, Does.StartWith("No room"));
            Hold(sim, p).Add("iron", -1);
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Active[0].Aboard, Hold(sim, p).Of("iron")), Is.EqualTo((true, cap - cap / 2)), "the ore stays, the goods ride beside it");
        }

        [Test]
        public void HandingOverIsOnlyAtTheDestinationStationInItsSystemAndPaysPiecesTimesJumpsTimesTheRate()
        {
            var save = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 300, 0, 450, 0, "narrows", true) } } };
            var sol = Game("sol", out var ps, save: save);
            Assert.That((Orders(sol, ps).Active.Single().To, Orders(sol, ps).Active.Single().Aboard), Is.EqualTo(("narrows", true)), "a save keeps them aboard");
            Do(sol, ps, MissionsFeature.GiveOf("c0"));
            Assert.That(Orders(sol, ps).Message, Is.EqualTo("Hand it over at Rime Station in The Narrows."), "the Earth Station dock is not the place");

            save = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 300, 0, 450, 0, "narrows", true) } } };
            var narrows = Game("narrows", out var pn, docked: false, save: save);
            Do(narrows, pn, MissionsFeature.GiveOf("c0"));
            Assert.That(Orders(narrows, pn).Message, Is.EqualTo("Hand it over at Rime Station in The Narrows."), "in the system, off the dock");

            narrows.World.Bodies.Get(pn) = Body.At(DockPos(narrows));
            var lode = Lode(narrows, pn);
            var seen = new List<Event>();
            narrows.Send(new Command(MissionsFeature.GiveOf("c0"), pn));
            for (int i = 0; i < 3; i++)
            {
                narrows.Step();
                for (int k = 0; k < narrows.Events.Count; k++) seen.Add(narrows.Events.Items[k]);
            }
            var o = Orders(narrows, pn);
            Assert.That((o.Active.Count, o.ContractsDone, o.Message), Is.EqualTo((0, 1, (string)null)));
            Assert.That(Lode(narrows, pn), Is.EqualTo(lode + 450), "what the contract carried: 300 pieces x 1 jump x the rate");
            Assert.That(seen.Exists(e => e.Type == MissionsFeature.ContractDone && e.Entity == pn && e.Other == 450), Is.True);
        }

        [Test]
        public void ADeliverContractToAnotherSystemThanTheOneAShipIsInCannotBeHandedOverEvenOnAStationOfTheSameName()
        {
            var save = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 100, 0, 150, 0, "shallows", true) } } };
            var sim = Game("narrows", out var p, save: save);
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Active.Count, Orders(sim, p).Message), Is.EqualTo((1, "Hand it over at Adit Station in The Shallows.")));
        }

        [Test]
        public void TheGoodsAreLostWithTheShipAndNothingIsPaid()
        {
            var save = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 300, 0, 450, 0, "narrows", true), new SavedJob("iron", 200, 0, 240, 0) } } };
            var sim = Game("sol", out var p, save: save);
            var lode = Lode(sim, p);
            sim.Emit(new Event(ShipEvents.Lost, p));
            foreach (var s in sim.Systems) if (s is MissionsSystem m) m.Tick(sim);
            var o = Orders(sim, p);
            Assert.That(o.Active.Select(j => j.N), Is.EqualTo(new[] { 200 }), "only the collect contract stays");
            Assert.That(o.Message, Does.Contain("lost with the ship"));
            Assert.That(Lode(sim, p), Is.EqualTo(lode));
        }

        [Test]
        public void DroppingAContractNeedsNothingBackAndTheChipAsksRoomAndOneCellForEveryJumpUntilTheGoodsAreAboard()
        {
            var sim = Game("sol", out var p);
            var job = Take(sim, p, "sieve", 500);
            Assert.That(job.Pay, Is.EqualTo((int)System.Math.Round(500 * 4 * Deliver.Rate)), "the Sieve is four jumps");
            var needs = Readiness.Of(Tuning, job);
            Assert.That((needs.Cargo, needs.Fuel), Is.EqualTo((500, 4)));
            job.Aboard = true;
            needs = Readiness.Of(Tuning, job);
            Assert.That((needs.Cargo, needs.Fuel), Is.EqualTo((0, 0)), "aboard they take no room, and the way is flown");
            Do(sim, p, MissionsFeature.DropOf(0));
            Assert.That(Orders(sim, p).Active, Is.Empty);
        }

        [Test]
        public void TheMapFlagIsAtTheExchangeUntilTheGoodsAreAboardThenAtTheDestinationAsADeliverFlag()
        {
            var o = new Orders { MainDone = new List<string>(), Active = new List<Job>(), Offers = new List<Job>() };
            o.Active.Add(new Job { Resource = "iron", N = 300, To = "narrows" });
            o.Active.Add(new Job { Resource = "iron", N = 300, To = "greyfield", Aboard = true });
            o.Active.Add(new Job { Resource = "iron", N = 300 });
            var flags = new List<OrderFlag>();
            OrderFlags.Of(Data, o, new Bearings("sol", null, _ => 0), flags);
            var c = flags.Where(f => f.Order.StartsWith("c", System.StringComparison.Ordinal)).ToList();
            Assert.That(c.Select(f => (f.System, f.Kind)), Is.EqualTo(new[] { ("sol", FlagKinds.Deliver), ("greyfield", FlagKinds.Deliver), ("sol", FlagKinds.Collect) }));
        }

        [Test]
        public void TheSaveWritesTwoMoreWordsOnlyForADeliverContractAndAnOldOneStillLoads()
        {
            var save = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 300, 120, 360, 1), new SavedJob("cobalt", 500, 0, 750, 2, "greyfield", true) } } };
            var text = Save.Write(save, GameSave.Rules(Data));
            Assert.That(text, Does.Contain("iron 300 120 360 1,cobalt 500 0 750 2 greyfield 1"));
            var back = Save.Read(text, GameSave.Rules(Data));
            Assert.That(back.Missions.Contracts.Select(j => (j.Resource, j.N, j.Done, j.To, j.Aboard)), Is.EqualTo(new[] { ("iron", 300, 120, (string)null, false), ("cobalt", 500, 0, "greyfield", true) }));
            Assert.That(Save.Write(back, GameSave.Rules(Data)), Is.EqualTo(text), "round trip");
            Assert.Throws<System.FormatException>(() => Save.Read(text.Replace("greyfield 1", "greyfield 2"), GameSave.Rules(Data)));
            Assert.Throws<System.FormatException>(() => Save.Read(text.Replace("greyfield 1", "greyfield 1 1"), GameSave.Rules(Data)));
            Assert.Throws<System.FormatException>(() => Save.Read(text.Replace(" 750 2 greyfield 1", " 750"), GameSave.Rules(Data)));
        }

        [Test]
        public void ALoadDropsADeliverContractToAPlaceTheExchangeNoLongerSendsToAndKeepsTheOthers()
        {
            var save = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 300, 0, 450, 0, "nowhere", true), new SavedJob("iron", 300, 0, 450, 0, "narrows", false) } } };
            var sim = Game("sol", out var p, save: save);
            Assert.That(Orders(sim, p).Active.Select(j => (j.To, j.Aboard)), Is.EqualTo(new[] { ("narrows", false) }));
        }

        [Test]
        public void TheDeliverDataIsCheckedLikeTheOtherFields()
        {
            void Bad(string from, string to)
            {
                var files = new Dictionary<string, string>(AppSimTests.RepoFiles());
                Assert.That(files["contracts"], Does.Contain(from), from);
                files["contracts"] = files["contracts"].Replace(from, to);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to);
            }
            Bad("\"rate\": 1.36", "\"rate\": -1");
            Bad("\"offers\": 2,", "\"offers\": 0,");
            Bad("\"jumps\": 5", "\"jumps\": 0");
            Bad("\"system\": \"sieve\"", "\"system\": \"narrows\"");   // twice
            Bad("\"resources\": [\"iron\", \"cobalt\", \"copper\"]", "\"resources\": [\"nope\"]");
            Bad("\"amounts\": [150,", "\"amounts\": [0,");
        }
    }
}
