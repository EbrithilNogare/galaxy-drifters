using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Webs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The named bounties (docs/design/08-progress.md → Named bounties) in the whole game: taken at a station of their race, the ship there only while taken, paid once and never again, kept through a lost ship and the save.</summary>
    public class BountyTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        const string Id = "shardback";

        Simulation sim;
        int player;

        static LairPlan Plan(string id) => Data.Get(LairPlan.Topic()).Single(p => p.Id == id);

        void Start(SaveData save)
        {
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(4);
        }

        /// <summary>Docked at that station, a pilot of that XP who reads these languages.</summary>
        void Docked(string system, string station, int xp, params string[] known)
        {
            var at = StarSystem.Find(Data, system).Stations.Single(s => s.Name == station).At;
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Xp = xp };
            save.Lab.Done.AddRange(known);
            Start(save);
        }

        /// <summary>In the Burn with the bounty taken, far from where it flies, in a ship that lasts.</summary>
        void Burn(params string[] won)
        {
            var save = new SaveData { System = "burn", Flying = "bigt", X = 360f, Y = 20f, Xp = 300000 };
            save.Ships.Add(new OwnedShip { Id = "bigt", Hp = 1500 });
            var shape = Ships.Find(Data, "bigt").Shape;
            var setup = new ShipSetup { Ship = "bigt" };
            for (var e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 3, shape.Inner + e));
            for (var l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("heavy", 3, shape.Inner + shape.Engines + l));
            save.Stock.Add(new Stocked("thruster", 3, shape.Engines));
            save.Stock.Add(new Stocked("heavy", 3, shape.Outer));
            save.Setups.Add(setup);
            if (won.Length == 0) save.Bounties.Taken.Add(Id);
            save.Bounties.Won.AddRange(won);
            Start(save);
        }

        string Say(string command)
        {
            sim.Send(new Command(command, player));
            sim.Step(2);
            return sim.World.Find<Orders>().Get(player).Message;
        }

        BountyLog Log => sim.World.Find<BountyLog>().Get(player);

        bool Lair(out Lair found)
        {
            var lairs = sim.World.Find<Lair>();
            for (var i = 1; i < sim.World.NextId; i++)
                if (lairs.Has(i) && lairs.Get(i).Id == Id) { found = lairs.Get(i); return true; }
            found = default;
            return false;
        }

        SaveData Capture() => GameSave.Capture(sim, player, new SaveData { System = "burn", Flying = "bigt" }, 0);

        /// <summary>Flies beside the boss and shoots it down (its hull held at 1), the player's ship held whole.</summary>
        List<string> Beat()
        {
            var said = new List<string>();
            var boss = Lair(out var l) ? l.Boss : 0;
            for (var i = 0; i < 20 * Simulation.TickRate && sim.World.Alive(boss); i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(boss).Pos + new Vec2(18f, 0f));
                ref var me = ref sim.World.Find<Fighter>().Get(player);
                me.Hp = me.HpMax; me.Shield = me.ShieldMax; me.Target = boss; me.Firing = true;
                if (sim.World.Find<Fighter>().Has(boss)) { ref var him = ref sim.World.Find<Fighter>().Get(boss); him.Hp = 1f; him.Shield = 0f; }
                sim.Step();
                foreach (var e in sim.Events.Items) said.Add(e.Type);
            }
            Assert.That(sim.World.Alive(boss), Is.False);
            return said;
        }

        [Test]
        public void TheFiveAreAsDecidedAndNoneIsABoss()
        {
            Start(new SaveData());
            var all = Bounties.Of(sim);
            Assert.That(all.Select(b => (b.Name, b.Race, b.System, b.Level, b.Lode, b.Antimatter, b.Model)), Is.EqualTo(new[]
            {
                ("Shardback", "krett", "burn", 18, 45000, 10, "krett_carrier"),
                ("Long Thread", "wenna", "senn", 23, 60000, 12, "wenna_carrier"),
                ("The Debtor", "tesk", "tessar", 32, 90000, 12, "tesk_carrier"),
                ("Pale Drift", "oolm", "uloh", 34, 100000, 12, "oolm_carrier"),
                ("The Deaf One", "umbra", "uloh", 38, 110000, 15, "umbra_warship"),
            }));
            var foes = Data.Get(Foe.Topic()).ToDictionary(f => f.Id);
            var givers = Data.Get(GD.Features.Skills.Sim.SkillTuning.Topic())[0].Givers;
            foreach (var b in all)
            {
                var boss = foes[Plan(b.Id).Boss.Foe];
                Assert.That((boss.Boss, boss.Antimatter, boss.Hears), Is.EqualTo((false, 0, false)), b.Id);
                Assert.That(givers.Select(g => g.Event), Does.Contain(LairsFeature.BeatenOf(b.Id)), "a skill point");
                Assert.That(Data.Get(GD.Features.Achievements.Sim.Counter.Topic()).Single(c => c.Id == "bounties").Events, Does.Contain(LairsFeature.BeatenOf(b.Id)));
            }
        }

        [Test]
        public void NoBountyLiesInAWeb()
        {
            float sight = Ships.Cells(CombatTuning.Of(Data).SensorRange);
            foreach (var plan in Data.Get(LairPlan.Topic()).Where(p => p.Poster != null))
                foreach (var w in Data.Get(Web.Topic()).Where(w => w.System == plan.System))
                    Assert.That((plan.At - w.At).Length - w.Radius - plan.Reach, Is.GreaterThan(sight), $"{plan.Id} and {w.Id}");
        }

        [Test]
        public void ItIsTakenAtAStationOfItsRaceByWhoReadsItAndHasTheLevel()
        {
            Docked("kilns", "Flint Station", 0, "krett");
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.EqualTo("From level 18."));
            Docked("kilns", "Flint Station", 300000);
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.EqualTo("They speak only Krett."));
            Docked("kilns", "Loom Station", 300000, "krett", "wenna");
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.EqualTo("Ask at a Krett station."));
            Docked("kilns", "Flint Station", 300000, "krett");
            sim.World.Bodies.Get(player) = Body.At(new Vec2(0f, 300f));
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.EqualTo("Ask at a Krett station."), "not over the dock");
            Docked("kilns", "Flint Station", 300000, "krett");
            sim.World.Find<Orders>().Get(player).Track = null;
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.Null);
            var o = sim.World.Find<Orders>().Get(player);
            Assert.That((Log.Taken.Single(), o.Track, o.Active.Count), Is.EqualTo((Id, "b:" + Id, 0)), "no contract slot");
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.EqualTo("Already taken."));
            Assert.That(Say(MissionsFeature.DropBountyOf(Id)), Is.Null);
            Assert.That((Log.Taken.Count, sim.World.Find<Orders>().Get(player).Track == "b:" + Id), Is.EqualTo((0, false)));
            Assert.That(Say(MissionsFeature.TakeOf(Id)), Is.Null, "taken again");
        }

        [Test]
        public void TheShipIsThereOnlyWhileTaken()
        {
            Start(new SaveData { System = "burn", X = 360f, Y = 20f });
            Assert.That(Lair(out _), Is.False);
            Burn();
            Assert.That(Lair(out var l), Is.True);
            Assert.That((l.Boss != 0, l.Escorts, l.Lying, l.Storm, l.DronesOut), Is.EqualTo((true, 3, 0, 0f, 0)));
            Assert.That(sim.World.Npcs.Get(l.Boss).FoeId, Is.EqualTo(Id));
            var ships = l.Escort.Append(l.Boss).ToArray();
            Assert.That(Say(MissionsFeature.DropBountyOf(Id)), Is.Null);
            Assert.That(ships.Any(sim.World.Alive), Is.False);
        }

        [Test]
        public void BeatingItPaysOnceWithASkillPointAndItNeverComesBack()
        {
            Burn();
            var before = Capture();
            var said = Beat();
            var after = Capture();
            Assert.That((after.Lode - before.Lode, after.Antimatter - before.Antimatter), Is.EqualTo((45000, 10)));
            Assert.That(said, Does.Contain(LairsFeature.BeatenOf(Id)).And.Contain(Combat.EnemyKilled).And.Not.Contain(Combat.BossKilled), "no boss");
            Assert.That((after.Bounties.Taken.Count, after.Bounties.Won.Single()), Is.EqualTo((0, Id)));
            Assert.That(after.Skills.Givers, Does.Contain(Id));
            Assert.That(after.Achievements.Counts.Where(c => c.Id == "bounties" || c.Id == "bosses").Select(c => (c.Id, c.N)), Is.EqualTo(new[] { ("bounties", 1) }));
            Assert.That(after.Lairs, Is.Empty, "it is not away: it is won");
            Assert.That(sim.World.Find<Orders>().Get(player).Track, Is.Not.EqualTo("b:" + Id));
            sim.World.Bodies.Get(player) = Body.At(new Vec2(360f, 20f));
            sim.Step(Simulation.Ticks(2 * 3600f));
            Assert.That(Lair(out var l) && l.Boss != 0, Is.False, "not after an hour");
            var text = Save.Write(Capture(), GameSave.Rules(Data));
            Start(Save.Read(text, GameSave.Rules(Data)));
            Assert.That(Lair(out _), Is.False, "not after a reload");
            Assert.That(Log.Won, Is.EqualTo(new[] { Id }));
        }

        [Test]
        public void ADropWhileItHuntsIsNoWayOutAndAKillAfterItPaysNothing()
        {
            Burn();
            Assert.That(Lair(out var l), Is.True);
            for (var i = 0; i < 30 * Simulation.TickRate && !l.Alarmed; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(l.Boss).Pos + new Vec2(18f, 0f));
                sim.Step();
                Lair(out l);
            }
            Assert.That(l.Alarmed, Is.True, "it hunts");
            var hunter = l.Boss;
            Assert.That(Say(MissionsFeature.DropBountyOf(Id)), Is.Null);
            for (var i = 0; i < 10; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(l.At + new Vec2(140f, 0f));   // far from its place, the hunters beside the ship
                sim.World.Bodies.Get(hunter) = Body.At(l.At + new Vec2(110f, 0f));
                sim.Step();
            }
            Assert.That(sim.World.Alive(hunter), Is.True, "still there");
            var before = Capture();
            Beat();
            var after = Capture();
            Assert.That((after.Lode - before.Lode, after.Antimatter - before.Antimatter, after.Bounties.Won.Count), Is.EqualTo((0L, 0, 0)));
            Assert.That(after.Skills.Givers, Does.Not.Contain(Id));
        }

        [Test]
        public void ALostShipKeepsItTaken()
        {
            Burn();
            Assert.That(Lair(out var l), Is.True);
            var lost = false;
            for (var i = 0; i < 60 * Simulation.TickRate && !lost; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(l.Boss).Pos + new Vec2(18f, 0f));
                ref var me = ref sim.World.Find<Fighter>().Get(player);
                me.Hp = 1f; me.Shield = 0f;
                sim.Step();
                foreach (var e in sim.Events.Items) lost |= e.Type == "ship.lost";
            }
            Assert.That(lost, Is.True);
            Assert.That(Log.Taken, Is.EqualTo(new[] { Id }));
        }

        [Test]
        public void TheSaveKeepsWhatWasTakenWonAndTrackedAndWhatItDoesNotKnow()
        {
            var save = new SaveData { System = "sol" };
            save.Bounties.Taken.AddRange(new[] { Id, "from-a-newer-game" });
            save.Bounties.Won.Add("debtor");
            save.Missions.Track = "b:" + Id;
            Start(save);
            Assert.That(sim.World.Find<Orders>().Get(player).Track, Is.EqualTo("b:" + Id));
            var rules = GameSave.Rules(Data);
            var text = Save.Write(GameSave.Capture(sim, player, save, 0), rules);
            Assert.That(text, Does.Contain("\"bounties\":\"shardback from-a-newer-game,debtor\"").And.Contain("\"tr\":\"b:shardback\""));
            Assert.That(Save.Write(Save.Read(text, rules), rules), Is.EqualTo(text));
            foreach (var bad in new[] { "shardback,shardback", "shardback", "Shard,", "a a," })
                Assert.Throws<System.FormatException>(() => Save.Read(text.Replace("shardback from-a-newer-game,debtor", bad), rules), bad);
            Start(new SaveData { System = "sol" });
            Assert.That(Save.Write(GameSave.Capture(sim, player, null, 0), rules), Does.Not.Contain("bounties"), "none: no key");
        }
    }
}
