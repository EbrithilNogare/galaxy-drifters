using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Keys.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The fight keys on the real game (docs/design/04-combat-death.md → Keys in a fight): what each shot does to an enemy and what it costs, leech shots, the shield cell, the shop.</summary>
    public partial class KeyFightTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly FightKey[] All = FightKey.All(Data);
        static readonly Vec2 Empty = new Vec2(-125f, -150f);
        const int Cycle = 36, Burn = 30;   // ticks of a burst and its rest (data/combat.json beamOn, beamOff), and of its beam
        Simulation sim;
        int player, foe;
        Store<Fighter> fighters;

        static FightKey Key(string id) => All.Single(k => k.Id == id);
        ref Fighter Me => ref fighters.Get(player);
        ref Fighter It => ref fighters.Get(foe);
        int Count(string key) => KeysFeature.Count(sim.World, player, Key(key));
        bool Chosen(string key) => KeysFeature.Chosen(sim.World, player, Key(key));

        static LairKit Kit(string ship, int mark, string laser = "laser", params (string, int)[] inner) => new LairKit { Ship = ship, Mark = mark, Laser = laser, Inner = inner };

        /// <summary>That ship in an empty part of the Sieve with these charges, and one enemy of that kind 15 cells away; everybody else is far off.</summary>
        void Game(LairKit kit, string kind, params (string, int)[] keys)
        {
            sim = kit.Game(Data, 1, Empty, out player, "sieve", s => s.Keys = new KeysSave { Shot = "normal", Held = keys.Select(k => new SavedCount(k.Item1, k.Item2)).ToList() });
            sim.Step(2);
            fighters = sim.World.Find<Fighter>();
            foe = Add(kind);
            Step(1);
        }

        int Add(string kind)
        {
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(Empty + new Vec2(15f, 0f)));
            sim.World.Npcs.Set(id, new Npc { Class = Data.Get(Foe.Topic()).Single(f => f.Id == kind).ClassId, Foe = kind });
            return id;
        }

        /// <summary>Ticks with both ships held in place; <paramref name="before"/> runs ahead of each, <paramref name="after"/> behind it.</summary>
        void Step(int ticks, Action before = null, Action after = null, float away = 15f)
        {
            for (var i = 0; i < ticks; i++)
            {
                for (var id = 1; id < sim.World.NextId; id++) if (sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && id != foe) sim.World.Bodies.Get(id) = Body.At(new Vec2(4000f + 300f * id, 4000f));
                sim.World.Bodies.Get(player) = Body.At(Empty);
                if (sim.World.Bodies.Has(foe)) sim.World.Bodies.Get(foe) = Body.At(Empty + new Vec2(away, 0f));
                Charge = float.MaxValue;   // the generators keep up: lasers on an empty battery are weaker (FitSystem)
                before?.Invoke();
                sim.Step();
                after?.Invoke();
            }
        }

        float Charge { get => sim.World.Find<Battery>().Get(player).Charge; set => sim.World.Find<Battery>().Get(player).Charge = value; }

        /// <summary>The enemy hunts the player and shoots plain beams.</summary>
        void Hunts() { It.Angry = It.Firing = true; It.Target = player; It.LanceTick = 0; sim.World.Npcs.Get(foe).Follow = player; }

        void Send(string order) { sim.Send(new Command(order, player)); Step(1); }
        void Press(string key) => Send(KeysFeature.PressOf(key));
        void Fire() => sim.Send(new Command(Combat.Fire, foe));

        /// <summary>What the enemy loses in those ticks; it is whole again in each and shoots at nobody.</summary>
        float Damage(int ticks, float away = 15f)
        {
            var lost = 0f;
            Step(ticks, () => { It.Hp = It.HpMax; It.Shield = 0f; It.ShieldMax = 0f; It.Dps = 0f; Me.Hp = Me.HpMax; }, () => lost += It.HpMax - It.Hp, away);
            return lost;
        }

        // ---- the shots

        [TestCase("normal", 1f), TestCase("boost1", 1.2f), TestCase("boost2", 1.5f), TestCase("boost3", 2f), TestCase("dark", 3f)]
        public void AShotDoesItsShareOverAWholeFight(string key, float times)
        {
            Game(Kit("mids", 1), "krett_warship", ("boost1", 50), ("boost2", 50), ("boost3", 50), ("dark", 50));
            Press(key);
            Fire();
            Assert.That(Damage(10 * Cycle), Is.EqualTo(80f * times * 12f).Within(.5f), "ten bursts of 80 a second, 12 seconds");
            Assert.That(Count("boost1") + Count("boost2") + Count("boost3") + Count("dark"), Is.EqualTo(key == "normal" ? 200 : 200 - Me.Shots));
            Assert.That(Me.Shots, Is.InRange(10, 11));
        }

        [TestCase("nano", 1), TestCase("mids", 4), TestCase("maxf", 16)]
        public void ABurstCostsOneChargeHoweverManyGunsThereAre(string ship, int guns)
        {
            Assert.That(Ships.Find(Data, ship).Shape.Outer, Is.EqualTo(guns));
            Game(Kit(ship, 1), "krett_warship", ("boost1", 50));
            Press("boost1");
            Fire();
            Damage(5 * Cycle);
            Assert.That((50 - Count("boost1"), Me.Shots), Is.EqualTo((Me.Shots, Me.Shots)).And.Matches<(int, int)>(x => x.Item1 is 5 or 6));
        }

        [Test]
        public void ABeamThatHitsNothingUsesNoCharge()
        {
            Game(Kit("mids", 1), "krett_warship", ("boost1", 50));
            Press("boost1");
            Damage(3 * Cycle);
            Assert.That(Count("boost1"), Is.EqualTo(50), "guns off");
            Fire();
            Damage(3 * Cycle, 60f);
            Assert.That((Count("boost1"), Me.Shots), Is.EqualTo((50, 0)), "out of reach");
            Damage(3 * Cycle);
            Assert.That(Count("boost1"), Is.InRange(46, 47));
        }

        [Test]
        public void ABrokenBurstIsPaidOnceAndOneThatBurnsAlreadyStaysAsItIs()
        {
            Game(Kit("mids", 1), "krett_warship", ("boost1", 50), ("boost3", 50));
            Fire();
            while (Me.Cycle != 5) Damage(1);
            Press("boost1");
            var rest = Burn - Me.Cycle;
            Assert.That(Damage(rest), Is.EqualTo(80f * 1.2f * rest / 30f).Within(.05f), "the burst that burns is a normal one");
            Assert.That(Count("boost1"), Is.EqualTo(50));
            while (Me.Cycle != 5) Damage(1);
            Assert.That(Count("boost1"), Is.EqualTo(49));
            Fire(); Damage(2);   // off
            Assert.That(Me.Firing, Is.False);
            Fire(); Press("boost3"); Damage(3);   // on again, with another shot chosen, in the same burst
            Assert.That((Me.Beaming, Count("boost1"), Count("boost3")), Is.EqualTo((true, 49, 50)));
            while (Me.Cycle != 5) Damage(1);
            Assert.That((Count("boost1"), Count("boost3")), Is.EqualTo((49, 49)));
        }

        [Test]
        public void WithoutAChargeTheGunsGoOnWithNormalShotsWithNoBreak()
        {
            Game(Kit("mids", 1), "krett_warship", ("boost3", 2));
            while (Me.Cycle != 0) Step(1);
            Press("boost3");
            while (Me.Cycle != 0) Step(1);
            Fire();
            int beams = 0;
            var all = 0f;
            for (var i = 0; i < 5 * Cycle; i++) { all += Damage(1); if (Me.Beaming) beams++; }
            Assert.That(beams, Is.EqualTo(5 * Burn));
            Assert.That(all, Is.EqualTo(96f * (2 * 2 + 3)).Within(.5f));
            Assert.That((Count("boost3"), Chosen("normal"), Me.Firing), Is.EqualTo((0, true, true)));
        }

        /// <summary>A Shard Laser's second beam is boosted once, like the first.</summary>
        [Test]
        public void ASplitBeamFollowsTheShot()
        {
            (float First, float Second) Play(string shot)
            {
                Game(Kit("mili", 3, "shard"), "krett_scout", ("boost3", 50));
                var second = Add("krett_scout");
                Press(shot);
                Fire();
                float a = 0f, b = 0f;
                for (var i = 0; i < 3 * Cycle; i++)
                {
                    sim.World.Bodies.Get(player) = Body.At(Empty); sim.World.Bodies.Get(foe) = Body.At(Empty + new Vec2(12f, 0f)); sim.World.Bodies.Get(second) = Body.At(Empty + new Vec2(12f, 6f));
                    foreach (var id in new[] { foe, second }) { ref var f = ref fighters.Get(id); f.Hp = f.HpMax; f.Dps = 0f; f.Angry = f.Firing = true; f.Target = player; }
                    sim.Step();
                    a += It.HpMax - It.Hp; b += fighters.Get(second).HpMax - fighters.Get(second).Hp;
                }
                return (a, b);
            }
            var normal = Play("normal");
            var strong = Play("boost3");
            Assert.That(normal.Second, Is.GreaterThan(50f));
            Assert.That((strong.First / normal.First, strong.Second / normal.Second), Is.EqualTo((2f, 2f)).Within(.001f));
        }

        /// <summary>What a Prism Plate throws back is a share of the enemy's beam: your shot changes only your own.</summary>
        [Test]
        public void AThrownBackBeamIsNoShotOfYours()
        {
            float Play(string shot, bool fire)
            {
                Game(Kit("mids", 1, "laser", ("prism", 1)), "krett_warship", ("boost3", 50), ("leech", 5));
                Assert.That(sim.World.Stats.Get(player).Prism, Is.GreaterThan(0f));
                Press(shot);
                if (fire) Fire();
                var lost = 0f;
                Step(5 * Cycle, () => { It.Hp = It.HpMax; Hunts(); Me.Hp = Me.HpMax; }, () => lost += It.HpMax - It.Hp);
                return lost;
            }
            var thrown = Play("boost3", false);
            Assert.That(thrown, Is.GreaterThan(10f));
            var (normal, strong) = (Play("normal", true), Play("boost3", true));
            Assert.That(strong - thrown, Is.EqualTo(2f * (normal - thrown)).Within(1f));
        }

        // ---- the bosses (numbers: out of the ships, lasers and foes of the data)

        [TestCase("mids", 1, "oru", "normal", 36f), TestCase("mids", 1, "oru", "boost1", 30f), TestCase("maxs", 3, "auditor", "normal", 38f), TestCase("maxs", 3, "auditor", "boost3", 19f)]
        public void ABossFallsFasterForAShareOfWhatItPays(string ship, int mark, string boss, string shot, float seconds)
        {
            Game(Kit(ship, mark), boss, ("boost1", 100), ("boost3", 100));
            Press(shot);
            while (Me.Cycle != 0) Step(1);
            It.Hp = It.HpMax; It.Shield = It.ShieldMax;
            Fire();
            var ticks = 0;
            while (sim.World.Alive(foe) && ticks < 3000) { Step(1, () => { It.Dps = 0f; It.Regen = 0f; It.LanceTick = 0; Me.Hp = Me.HpMax; }); ticks++; }
            Assert.That(ticks / 30f, Is.EqualTo(seconds).Within(1f));
            if (shot == "normal") return;
            var share = (100 - Count(shot)) * Key(shot).Price / (float)Data.Get(LairPlan.Topic()).Single(l => l.Boss.Foe == boss).Lode;
            Assert.That(share, Is.InRange(.049f, .2f), "of the boss's Lode");
        }

        // ---- the shop and the whole game

        [Test]
        public void AtEarthStationThePurseFillsTheKeyAndTheShotIsMadeReady()
        {
            sim = NewGame.Create(1, Data, out player);
            sim.Step(2);
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(2).Pos);
            void Do(string order) { sim.Send(new Command(order, player)); sim.Step(2); }
            Do(KeysFeature.BuyOf("boost1"));
            Assert.That((Count("boost1"), sim.World.Find<Purse>().Get(player).Lode), Is.EqualTo((50, 0)), "500 lode: 50 charges of 10");
            Do(KeysFeature.PressOf("boost1"));
            Assert.That((Chosen("boost1"), KeysFeature.Answer(sim.World, player).Message, Count("boost1")), Is.EqualTo((true, (string)null, 50)), "chosen there, nothing spent");
            var saved = GameSave.Capture(sim, player, null, 0);
            Assert.That((saved.Lode, saved.Keys.Held.Single(h => h.Id == "boost1").N), Is.EqualTo((0, 50)));
            sim.Send(new Command(OneOfAll.Name, player)); sim.Step(2);
            Do(KeysFeature.PressOf("cell"));
            Assert.That(KeysFeature.Answer(sim.World, player).Message, Is.EqualTo("Not at a station."), "a cell is for a fight");
        }

        [Test]
        public void EveryStationOfTheKeysIsOneOfTheGame()
        {
            var stations = Data.Get(GD.Features.Sol.Sim.StarSystem.Topic()).SelectMany(s => s.Stations).Select(s => s.Name).ToArray();
            foreach (var k in All) Assert.That(k.Stations, Is.SubsetOf(stations), k.Id);
        }

        /// <summary>Only the rules give these orders: a View or a scenario that sends one by itself changes nothing.</summary>
        [Test]
        public void CombatTakesNoOrderFromOutside()
        {
            Game(Kit("mids", 1), "krett_warship");
            sim.Send(new Command(Combat.Load, player, new Vec2(5f, 0f)));
            Fire();
            Assert.That(Damage(2 * Cycle), Is.EqualTo(192f).Within(.1f));
        }

        [Test]
        public void AGameWithoutTheFeatureCarriesTheChargesThrough()
        {
            var basis = new SaveData { Keys = new KeysSave { Shot = "boost1", Held = new List<SavedCount> { new SavedCount("boost1", 9) } } };
            sim = new Simulation(1, FeatureList.Systems(Data).Where(s => !(s is KeysSystem)).ToArray());
            player = NewGame.Start(sim, Data, basis, 0);
            sim.Step(60);
            var keys = GameSave.Capture(sim, player, basis, 0).Keys;
            Assert.That((keys.Shot, keys.Held.Single().N), Is.EqualTo(("boost1", 9)));
        }

        [Test]
        public void ALostShipKeepsItsCharges()
        {
            Game(Kit("mids", 1), "krett_warship", ("boost1", 9), ("cell", 4));
            Press("boost1");
            sim.World.Bodies.Get(player) = Body.At(new Vec2(4000f, 0f));
            Me.Hp = 1f;
            for (var i = 0; i < 900 && sim.World.Ships.Get(player).Class != "nano"; i++) sim.Step();
            sim.Step(2);
            Assert.That((sim.World.Ships.Get(player).Class, Count("boost1"), Count("cell"), Chosen("normal")), Is.EqualTo(("nano", 9, 4, true)));
        }
    }
}
