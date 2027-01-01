using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Keys.Sim;
using NUnit.Framework;

namespace GD.Features.Keys.Tests
{
    /// <summary>The fight keys alone (data/keys.json): what the bar shows and in which order, what a station sells for what, the rest between two uses, and what is saved. What they do to a fight: App/Sim/Tests~ KeyFightTests.</summary>
    public partial class KeysTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly FightKey[] All = FightKey.All(Data);
        static FightKey Key(string id) => All.Single(k => k.Id == id);

        /// <summary>Does what the feature behind a key would: it answers every order in the next tick.</summary>
        sealed class Answers : ISystem
        {
            public readonly List<(string Type, Vec2 Point)> Heard = new List<(string, Vec2)>();
            public bool Full, Silent;

            public void Tick(Simulation sim)
            {
                foreach (var c in sim.Commands)
                {
                    if (!c.Type.StartsWith("combat.")) continue;
                    Heard.Add((c.Type, c.Point));
                    if (!Silent && c.Type != "combat.load") sim.Emit(new Event(c.Type == "combat.leech" ? "laser.leeches" : Full ? "shield.whole" : "shield.mends", c.Entity));
                }
                foreach (var c in sim.Commands) if (c.Type == "test.burst") sim.Emit(new Event("laser.loaded", c.Entity));
            }
        }

        Simulation sim;
        Answers answers;
        int ship, dock;

        [SetUp]
        public void AShipInOpenSpace() => Game(null);

        void Game(SaveData save, int lode = 1000, int antimatter = 0)
        {
            answers = new Answers();
            sim = new Simulation(1, new Treasury(), answers, new KeysSystem(Data));
            sim.World.AddStore<Wallet>(Wallet.Hash);
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.Find<Wallet>().Set(ship, new Wallet { Lode = lode });
            dock = sim.World.Create();
            sim.World.Bodies.Set(dock, Body.At(new Vec2(500, 0)));
            Antimatter.Give(sim.World, ship, antimatter);
            if (save != null) new List<ISystem>(sim.Systems.ToArray()).OfType<KeysSystem>().Single().Load(sim, ship, save, 0);
        }

        void Visit(string station) { sim.World.Docks.Set(dock, new Dock { Name = station, Radius = 5f }); sim.World.Bodies.Get(ship) = Body.At(sim.World.Bodies.Get(dock).Pos); }
        void Leave() => sim.World.Bodies.Get(ship) = Body.At(Vec2.Zero);
        string Do(string order) { var was = KeysFeature.Answer(sim.World, ship).Refused; sim.Send(new Command(order, ship)); sim.Step(); var a = KeysFeature.Answer(sim.World, ship); return a.Refused > was ? a.Message : null; }
        string Press(string key) => Do(KeysFeature.PressOf(key));
        int Count(string key) => KeysFeature.Count(sim.World, ship, Key(key));
        int Spent => sim.World.Find<Wallet>().Get(ship).Spent;
        int Antimatters => sim.World.Find<Antimatter>().Has(ship) ? sim.World.Find<Antimatter>().Get(ship).Amount : 0;
        string Bar() { var into = new List<FightKey>(); KeysFeature.Bar(sim.World, ship, All, into); return string.Join(" ", into.Select(k => k.Id)); }
        static SaveData With(string shot, params (string, int)[] held) => new SaveData { Keys = new KeysSave { Shot = shot, Held = held.Select(h => new SavedCount(h.Item1, h.Item2)).ToList() } };
        SaveData Saved(SaveData basis = null) => GameSave.Capture(sim, ship, basis, 0);

        // ---- the bar

        [Test]
        public void ANewPilotHasNoBarAndNothingIsKept()
        {
            var hash = sim.World.Hash(7, ship);
            Assert.That(Bar(), Is.Empty);
            Assert.That(KeysFeature.Chosen(sim.World, ship, Key("normal")), Is.True, "normal shots");
            sim.Step(5);
            Assert.That(sim.World.Hash(7, ship), Is.EqualTo(hash), "nothing in the state either");
            Assert.That((answers.Heard.Count, Saved().Keys.IsEmpty), Is.EqualTo((0, true)));
        }

        [Test]
        public void TheBarHasWhatThePilotOwnsAndNormalShotsOnlyBesideAnotherShot()
        {
            Game(With("normal", ("cell", 2), ("leech", 0)));
            Assert.That(Bar(), Is.EqualTo("cell"));
            Game(With("normal", ("cell", 2), ("boost1", 1)));
            Assert.That(Bar(), Is.EqualTo("cell boost1 normal"));
        }

        [TestCase("dark", 0, "dark normal boost1 boost2 cell")]
        [TestCase("normal", 2, "boost1 boost2 normal dark cell")]
        [TestCase("normal", 4, "boost1 boost2 dark cell normal")]
        [TestCase("cell", 99, "normal boost1 boost2 dark cell")]
        [TestCase("boost1", 1, "normal boost1 boost2 dark cell")]
        public void AKeyIsPutWhereThePlayerWantsIt(string key, int place, string bar)
        {
            Game(With("normal", ("normal", 0), ("boost1", 1), ("leech", 0), ("boost2", 1), ("dark", 1), ("boost3", 0), ("cell", 1)));
            Assert.That(Bar(), Is.EqualTo("normal boost1 boost2 dark cell"));
            Assert.That(Do(KeysFeature.MoveOf(key, place)), Is.Null);
            Assert.That(Bar(), Is.EqualTo(bar));
            var again = Saved();
            Game(again);
            Assert.That(Bar(), Is.EqualTo(bar), "and it is saved");
        }

        [Test]
        public void OnlyAKeyThatShowsIsMoved()
        {
            Game(With("normal", ("boost1", 1)));
            Assert.That(Do(KeysFeature.MoveOf("leech", 0)), Is.EqualTo("No charges left."));
            Assert.That(Do("keys.move:boost1:-1"), Is.EqualTo("There is no such key."));
            Assert.That(Do("keys.press:rocket"), Is.EqualTo("There is no such key."));
        }

        // ---- using them

        [Test]
        public void AChosenShotIsToldToTheGunsOnceAndEveryLoadedBurstTakesOneCharge()
        {
            Game(With("normal", ("boost2", 2)));
            Assert.That(Press("boost2"), Is.Null);
            sim.Step(10);
            Assert.That(answers.Heard, Is.EqualTo(new[] { ("combat.load", new Vec2(1.5f, 0f)) }));
            Assert.That(Count("boost2"), Is.EqualTo(2), "chosen, not yet fired");
            Do("test.burst");
            Assert.That(Count("boost2"), Is.EqualTo(1));
            Do("test.burst");
            Assert.That(sim.Events.Items.ToArray().Select(e => e.Type), Is.SupersetOf(new[] { KeysFeature.Used, KeysFeature.Empty }));
            Assert.That((Count("boost2"), KeysFeature.Chosen(sim.World, ship, Key("normal")), Bar()), Is.EqualTo((0, true, "")));
            sim.Step(2);
            Assert.That(answers.Heard.Last(), Is.EqualTo(("combat.load", new Vec2(1f, 0f))), "the guns go on with normal shots");
        }

        [Test]
        public void AUseTakesOneChargeWorksAndRestsAndNothingWithoutAnAnswer()
        {
            Game(With("normal", ("leech", 3), ("cell", 1)));
            var leech = Key("leech");
            Press("leech"); sim.Step();
            Assert.That(answers.Heard, Is.EqualTo(new[] { ("combat.leech", new Vec2(.5f, 6f)) }));
            Assert.That((Count("leech"), KeysFeature.RestShare(sim.World, ship, leech), KeysFeature.LeftShare(sim.World, ship, leech)), Is.EqualTo((2, 1f, 1f)));
            Assert.That(Press("leech"), Is.EqualTo("Not ready yet."));
            Assert.That(Press("cell"), Is.Null, "each key rests by itself");
            sim.Step(Simulation.Ticks(leech.Rest) - 4);
            Assert.That(KeysFeature.LeftShare(sim.World, ship, leech), Is.Zero);
            Assert.That(Press("leech"), Is.EqualTo("Not ready yet."), "a moment too early");
            sim.Step(2);
            Assert.That((Press("leech"), KeysFeature.RestShare(sim.World, ship, leech)), Is.EqualTo(((string)null, 0f)));
            sim.Step();
            Assert.That((Count("leech"), Count("cell")), Is.EqualTo((1, 0)));
            Game(With("normal", ("leech", 3)));
            answers.Silent = true;
            Press("leech"); sim.Step(3);
            Assert.That((Count("leech"), KeysFeature.RestShare(sim.World, ship, leech)), Is.EqualTo((3, 0f)), "nobody answers: nothing is taken");
        }

        [Test]
        public void TwoPressesInOneTickUseOne()
        {
            Game(With("normal", ("cell", 2)));
            sim.Send(new Command(KeysFeature.PressOf("cell"), ship));
            Press("cell"); sim.Step(3);
            Assert.That(Count("cell"), Is.EqualTo(1));
        }

        [Test]
        public void ACellThatWouldFillNothingIsKept()
        {
            Game(With("normal", ("cell", 2)));
            answers.Full = true;
            Press("cell"); sim.Step();
            Assert.That((Count("cell"), KeysFeature.Answer(sim.World, ship).Message, KeysFeature.RestShare(sim.World, ship, Key("cell"))), Is.EqualTo((2, "There is no shield to fill.", 0f)));
        }

        [TestCase("leech"), TestCase("cell")]
        public void NothingIsUsedAtAStationOrWithoutACharge(string key)
        {
            Game(With("normal", (key, 1)));
            Visit("Earth Station");
            Assert.That(Press(key), Is.EqualTo("Not at a station."));
            sim.Step(3);
            Assert.That((answers.Heard.Count, Count(key)), Is.EqualTo((0, 1)));
            Game(With("normal", ("dark", 1)));
            Assert.That(Press(key), Is.EqualTo("No charges left."));
        }

        [Test]
        public void AShotIsChosenAtAStationToo()
        {
            Game(With("normal", ("boost1", 1)));
            Visit("Earth Station");
            Assert.That(Press("boost1"), Is.Null);
            Assert.That(KeysFeature.Chosen(sim.World, ship, Key("boost1")), Is.True);
            sim.Step(3);
            Assert.That((answers.Heard.Single(), Count("boost1")), Is.EqualTo((("combat.load", new Vec2(1.2f, 0f)), 1)), "the guns know it, nothing is spent");
            Assert.That(Press("normal"), Is.Null);
            Assert.That(Press("boost2"), Is.EqualTo("No charges left."));
        }

        // ---- the save and a lost ship

        [Test]
        public void TheSaveKeepsChargesShotAndOrderAndWhatItDoesNotKnow()
        {
            var save = With("boost1", ("cell", 3), ("rocket9", 7), ("boost1", 57), ("leech", 5000));
            Game(save);
            Assert.That((Count("cell"), Count("boost1"), Count("leech"), Bar()), Is.EqualTo((3, 57, 100, "cell boost1 leech normal")), "never more than a key holds; the keys the save does not name come last");
            sim.Step(2);
            Assert.That(answers.Heard, Is.EqualTo(new[] { ("combat.load", new Vec2(1.2f, 0f)) }), "the guns are told after a load");
            var again = Saved(save).Keys;
            Assert.That(again.Shot, Is.EqualTo("boost1"));
            Assert.That(again.Held.Select(h => h.Id + h.N), Is.EqualTo(new[] { "cell3", "boost157", "leech100", "normal0", "boost20", "boost30", "dark0", "rocket97" }));
        }

        [TestCase("boost2"), TestCase("leech"), TestCase("ghost")]
        public void AShotThatCannotBeChosenIsTheNormalOne(string shot)
        {
            Game(With(shot, ("boost1", 5), ("leech", 5)));
            Assert.That(KeysFeature.Chosen(sim.World, ship, Key("normal")), Is.True);
        }

        /// <summary>Loses the ship in the next tick.</summary>
        sealed class Loses : ISystem { public void Tick(Simulation sim) { if (sim.Tick == 5) sim.Emit(new Event(ShipEvents.Lost, 1)); } }

        [Test]
        public void ALostShipLeavesTheChargesAndTheNextOneStartsWithNormalShots()
        {
            var keys = new KeysSystem(Data);
            sim = new Simulation(1, new Loses(), keys);
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero)); sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            keys.Load(sim, ship, With("boost1", ("boost1", 5), ("leech", 5)), 0);
            sim.Step(6);
            Assert.That((Count("boost1"), Count("leech"), KeysFeature.Chosen(sim.World, ship, Key("normal"))), Is.EqualTo((5, 5, true)));
        }

        // ---- the data

        [TestCase("\"kind\": \"shot\", \"power\": 1.2", "\"kind\": \"bomb\", \"power\": 1.2", "kind")]
        [TestCase("\"power\": 1.2", "\"power\": 0.5", "power")]
        [TestCase("\"rest\": 20", "\"rest\": 5", "rest")]
        [TestCase("\"price\": 60, ", "", "a price and stations")]
        [TestCase("\"power\": 1, ", "\"power\": 1, \"most\": 5, \"price\": 1, \"stations\": [\"x\"], ", "0 keys are free")]
        [TestCase("\"event\": \"laser.leeches\"", "\"event\": \"shield.mends\"", "the same event")]
        public void WrongDataIsRefused(string good, string bad, string says)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["keys"], Does.Contain(good));
            files["keys"] = files["keys"].Replace(good, bad);
            Assert.That(() => FightKey.All(DataSet.Load(files, App.Sim.FeatureList.Topics())), Throws.TypeOf<DataException>().With.Message.Contains(says));
        }
    }
}
