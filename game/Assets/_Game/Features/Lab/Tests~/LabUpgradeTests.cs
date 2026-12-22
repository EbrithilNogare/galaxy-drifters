using GD.Core.Sim;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>Upgrades (one at a time, paid in lode and gas, gated by the player's level) and research (one at a time, books and drops, the gather bonus), and the lab working while the game is closed.</summary>
    public class LabUpgradeTests
    {
        [Test]
        public void AnUpgradeNeedsTheLodeTheGasAndTheLevelAndTakesItsTimeThenTheLevelApplies()
        {
            var room = Room();
            Fill(room, "hydrogen", 150);
            var wallet = new Wallet { Lode = 4999 };
            room.Run("lab.upgrade:hydrogen", 1, ref wallet);
            Assert.That((room.Message, wallet.Spent, Units(room, "hydrogen")), Is.EqualTo(("Not enough Lode.", 0, 150)), "one Lode short: nothing is paid");
            wallet.Lode = 5000;
            room.Run("lab.upgrade:hydrogen", 1, ref wallet);
            Assert.That((room.Message, wallet.Spent, Units(room, "hydrogen"), room.UpLeft), Is.EqualTo(((string)null, 5000, 100, 18000)), "5000 lode, 50 of its own gas, 10 minutes");
            Assert.That(room.Level[0], Is.EqualTo(1), "the level comes when it is done");
            room.Advance(17999);
            Assert.That(room.Level[0], Is.EqualTo(1));
            room.Advance(1);
            Assert.That((room.Level[0], room.UpPart, room.Done, room.DoneCount), Is.EqualTo((2, -1, "Hydrogen collector is now level 2.", 1)));
            room.Run("lab.upgrade:hydrogen", 4, ref wallet);
            Assert.That(room.Message, Is.EqualTo("Needs level 5."), "the step to level 3 needs player level 5");
        }

        [Test]
        public void OnlyOneUpgradeRunsInTheWholeLabAndAMachineIsPaidInHelium()
        {
            var room = Room();
            room.Level[2] = 1;
            Fill(room, "hydrogen", 1000); Fill(room, "helium", 1000); Fill(room, "neon", 100);
            var wallet = new Wallet { Lode = 100000 };
            room.Run("lab.upgrade:crafter", 8, ref wallet);
            Assert.That((room.Message, Units(room, "helium"), Units(room, "hydrogen"), wallet.Spent), Is.EqualTo(((string)null, 950, 1000, 5000)), "50 helium, no hydrogen");
            room.Run("lab.upgrade:hydrogen", 8, ref wallet);
            Assert.That(room.Message, Is.EqualTo("Another upgrade is running."));
            room.Run("lab.craft:parts", 8, ref wallet);
            Assert.That((room.Message, room.CraftLeft), Is.EqualTo(((string)null, 36000)), "crafting goes on beside an upgrade");
            room.Advance(18000);
            Assert.That((room.Machine(LabPlan.Crafter), room.CraftLeft), Is.EqualTo((2, 18000)), "the job that was crafting keeps its time: the new level counts from the next job");
            room.Run("lab.craft:cell", 8, ref wallet);
            room.Advance(18000);
            Assert.That((room.Parts, room.CraftLeft), Is.EqualTo((1, 3060)), "the next job takes the crafter's new time");
            room.Run("lab.upgrade:hydrogen", 8, ref wallet);
            Assert.That(room.Message, Is.Null, "free again");
        }

        [Test]
        public void ACollectorThatIsNotOpenAndAMachineAtItsTopLevelCannotBeUpgraded()
        {
            var room = Room();
            var wallet = new Wallet { Lode = 1000000 };
            Fill(room, "helium", 1000);
            room.Run("lab.upgrade:neon", 20, ref wallet);
            Assert.That(room.Message, Is.EqualTo("Neon collector is not open yet."));
            room.Level[room.Plan.PartOf("rack")] = 5;
            room.Run("lab.upgrade:rack", 20, ref wallet);
            Assert.That(room.Message, Is.EqualTo("It is at its top level."));
            for (int level = 1; level <= 4; level++)
            {
                room.Level[room.Plan.PartOf("desk")] = level;
                Fill(room, "helium", 2000);
                room.Run("lab.upgrade:desk", 20, ref wallet);
                Assert.That((room.Message, room.UpTo, room.UpLeft), Is.EqualTo(((string)null, level + 1, new[] { 10, 30, 120, 360 }[level - 1] * 1800)), "the step to level " + (level + 1));
                room.Advance(room.UpLeft);
            }
            Assert.That(wallet.Spent, Is.EqualTo(5000 + 15000 + 40000 + 100000));
        }

        [Test]
        public void EveryCollectorGoesToTenStepByStepAndTheMachinesStopAtFive()
        {
            var room = Room();
            var plan = room.Plan;
            var wallet = new Wallet { Lode = 100_000_000 };
            var premium = new Antimatter { Amount = 1000 };
            for (var g = 0; g < plan.Gases; g++)
            {
                room.Level[g] = 1;
                for (var to = 2; to <= 10; to++)
                {
                    room.Gas[g] = room.Capacity(g);
                    room.Run("lab.upgrade:" + plan.GasId[g], 40, ref wallet, ref premium);
                    Assert.That((room.Message, room.UpTo), Is.EqualTo(((string)null, to)), plan.GasId[g] + " to level " + to);
                    room.Advance(room.UpLeft);
                    Assert.That(room.Level[g], Is.EqualTo(to));
                }
                room.Run("lab.upgrade:" + plan.GasId[g], 40, ref wallet, ref premium);
                Assert.That(room.Message, Is.EqualTo("It is at its top level."));
                Assert.That(room.Capacity(g), Is.EqualTo((long)plan.Tank[g][9] * LabPlan.Unit), "the tank grows with the collector");
            }
            Assert.That(premium.Amount, Is.EqualTo(1000 - 4 * (50 + 150)));
            Fill(room, "helium", 1800);
            room.Level[plan.PartOf("crafter")] = 5;
            room.Run("lab.upgrade:crafter", 40, ref wallet, ref premium);
            Assert.That(room.Message, Is.EqualTo("It is at its top level."), "a machine stops at level 5");
        }

        [Test]
        public void LevelsNineAndTenCostAntimatterAndTooLittleOfItIsItsOwnRefusal()
        {
            var room = Room();
            room.Level[0] = 8;
            Fill(room, "hydrogen", 6900);
            var wallet = new Wallet { Lode = 10_000_000 };
            var premium = new Antimatter { Amount = 49 };
            room.Run("lab.upgrade:hydrogen", 36, ref wallet, ref premium);
            Assert.That((room.Message, wallet.Spent, premium.Amount, Units(room, "hydrogen"), room.UpPart), Is.EqualTo((LabRoom.NoAntimatter, 0, 49, 6900, -1)), "nothing is paid");
            premium.Amount = 60;
            room.Run("lab.upgrade:hydrogen", 36, ref wallet, ref premium);
            Assert.That((room.Message, wallet.Spent, premium.Amount, Units(room, "hydrogen")), Is.EqualTo(((string)null, 350000, 10, 4400)));
        }

        [Test]
        public void TheAntimatterIsTakenFromCoresStore()
        {
            var sim = new Simulation(1, new ISystem[] { new Treasury(), new LabSystem(Repo()) });
            var ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.AddStore<Rank>(Rank.Hash).Set(ship, new Rank { Level = 40 });
            sim.World.AddStore<Wallet>(Wallet.Hash).Set(ship, new Wallet { Lode = 10_000_000 });
            sim.Step();
            var room = RoomOf(sim, ship);
            room.Level[0] = 9;
            Fill(room, "hydrogen", 9600);
            sim.Send(new Command(LabFeature.UpgradeOf("hydrogen"), ship));
            sim.Step();
            Assert.That(room.Message, Is.EqualTo(LabRoom.NoAntimatter), "none given yet");
            sim.Send(new Command(Treasury.Grant, ship, new Vec2(200, 0)));
            sim.Step();
            sim.Send(new Command(LabFeature.UpgradeOf("hydrogen"), ship));
            sim.Step();
            Assert.That((room.Message, room.UpTo, sim.World.Find<Antimatter>().Get(ship).Amount), Is.EqualTo(((string)null, 10, 50)));
        }

        [Test]
        public void ResearchRunsOneTopicAtATimeInOrderAndTheGatherBonusAppliesWhenItIsDone()
        {
            var room = Room();
            Assert.That(Run(room, "lab.study:faster1"), Is.Null);
            Assert.That((room.ResLeft, room.ResTopic), Is.EqualTo((216000, room.Plan.TopicOf("faster1"))), "120 minutes");
            Assert.That(Run(room, "lab.study:faster1"), Is.EqualTo("Another topic is being studied."));
            room.Advance(215999);
            Assert.That(room.GatherPercent, Is.EqualTo(0));
            room.Advance(1);
            Assert.That((room.GatherPercent, room.Done, room.ResTopic), Is.EqualTo((15, "Faster collecting I is done.", -1)));
            Assert.That(Run(room, "lab.study:faster1"), Is.EqualTo("You know that already."));
            Assert.That(Run(room, "lab.study:faster2", rank: 8), Is.Null, "the one before it is done");
            room.Advance(LabPlan.Ticks(480, 80, 1) + 0L);
            Assert.That(room.GatherPercent, Is.EqualTo(30));
            Assert.That(Run(room, "lab.study:faster3", rank: 14), Is.EqualTo("Needs level 15."));
        }

        [Test]
        public void ATopicNeedsItsOrderBeforeItsLevelOrItsBook()
        {
            var room = Room();
            Assert.That(Run(room, "lab.study:faster2", rank: 8), Is.EqualTo("Finish Faster collecting I first."));
            Assert.That(Run(room, "lab.study:faster3", rank: 20), Is.EqualTo("Finish Faster collecting II first."));
        }

        [Test]
        public void ABookOrADropStartsItsTopicAndIsUsedUp()
        {
            var room = Room();
            Assert.That(Run(room, "lab.study:krett"), Is.EqualTo("You need its book first."));
            Assert.That(Run(room, "lab.book:krett"), Is.Null);
            Assert.That(Run(room, "lab.study:krett"), Is.Null);
            Assert.That((room.ResLeft, room.Owned[room.Plan.TopicOf("krett")]), Is.EqualTo((240 * 1800, false)), "240 minutes; the book is gone");
            room.Advance(240 * 1800);
            Assert.That((room.Finished[room.Plan.TopicOf("krett")], room.GatherPercent), Is.EqualTo((true, 0)), "a language gathers nothing");
            Assert.That(Run(room, "lab.book:krett"), Is.EqualTo("You know that already."));
            Assert.That(Run(room, "lab.drop:teeth"), Is.Null);
            Assert.That(Run(room, "lab.study:teeth"), Is.Null);
            Assert.That(room.ResLeft, Is.EqualTo(45 * 1800));
        }

        [Test]
        public void TheLabWorksWhileTheGameIsClosedButOnlyUpToTheOfflineHours()
        {
            var eight = Dry();
            eight.Advance(8 * Hour);
            var away = Dry();
            Assert.That(Run(away, "lab.away:28800"), Is.Null);
            Assert.That(away.Gas, Is.EqualTo(eight.Gas), "8 hours at once is 8 hours of ticks");
            var thirty = Dry();
            Run(thirty, "lab.away:108000");
            Assert.That(thirty.Gas, Is.EqualTo(eight.Gas), "30 hours away works only 8");
            Assert.That((Units(eight, "hydrogen"), Units(eight, "helium")), Is.EqualTo((480, 240)));
            Assert.That(Run(room: thirty, "lab.away:0"), Is.Null);
            Assert.That(Run(thirty, "lab.away:99999999999"), Is.EqualTo("That is not a time."), "more than 10 digits is refused before it is parsed");
        }

        [Test]
        public void ACollectorOpensAtItsPlayerLevelAtLevelOneForFree()
        {
            var sim = Game(out var ship, rank: 7);
            var room = RoomOf(sim, ship);
            sim.Step();
            Assert.That(room.Level[2], Is.EqualTo(0));
            sim.World.Find<Rank>().Get(ship).Level = 8;
            sim.Step();
            Assert.That((room.Level[2], room.Level[3], room.Done), Is.EqualTo((1, 0, "Neon collector is open.")));
            sim.World.Find<Rank>().Get(ship).Level = 15;
            sim.Step();
            Assert.That((room.Level[3], room.DoneCount), Is.EqualTo((1, 2)));
            Assert.That(sim.Events.Items.ToArray(), Has.Some.Matches<Event>(e => e.Type == LabFeature.Finished && e.Entity == ship), "the screen hears about it");
        }
    }
}
