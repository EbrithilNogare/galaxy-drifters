using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>Combat: the order of damage, the shield's pause, anger and forgetting, loss of the ship, wrecks. Entities 3 and 4 are the Mining Operation's crew (Mid Transporters, data/foes.json), 5 to 7 are Earth traffic (Micro, Mili, Max Fighter) that cannot.</summary>
    public class CombatTests
    {
        const int Crew = 3, Other = 4, Traffic = 5;

        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);   // Sol makes the pilots in tick 1, Combat arms them in tick 2
            return sim;
        }

        static void Put(Simulation sim, int id, Vec2 at) => sim.World.Bodies.Get(id) = Body.At(at);

        /// <summary>Steps with the pilot held at <paramref name="at"/> (it would wander off) and collects the event types.</summary>
        static List<string> Run(Simulation sim, int ticks, int hold = 0, Vec2 at = default)
        {
            var seen = new List<string>();
            for (int i = 0; i < ticks; i++)
            {
                if (hold != 0 && sim.World.Alive(hold)) Put(sim, hold, at);
                sim.Step();
                foreach (var e in sim.Events.Items) seen.Add(e.Type);
            }
            return seen;
        }

        static void Aim(Simulation sim, int target, bool fire = true)
        {
            sim.Send(new Command(Combat.Sim.Combat.Focus, target));
            if (fire) sim.Send(new Command(Combat.Sim.Combat.Fire, target));
        }

        [Test]
        public void ShieldTakesTheHitsFirstThenHpAndAnEmptiedShieldWaitsBeforeItRecharges()
        {
            var sim = Game(out var player);
            var micro = sim.World.Find<Fighter>();   // the store of every fighter
            var at = new Vec2(10, 0);
            Put(sim, Crew, at);
            Aim(sim, Crew);
            Run(sim, 3, Crew, at);   // three ticks of the beam: 20 dps x 1.2 (on 1 s, off 0.2 s) / 30 ticks = 0.8 each
            Assert.That(micro.Get(Crew).Shield, Is.EqualTo(30f - 3 * 0.8f).Within(0.5f), "the shield takes it");
            Assert.That(micro.Get(player).Beaming, Is.True, "the beam burns");
            Assert.That(micro.Get(Crew).Hp, Is.EqualTo(micro.Get(Crew).HpMax), "HP is untouched while the shield has points");
            for (int i = 0; i < 300 && micro.Get(Crew).Shield > 0; i++) Run(sim, 1, Crew, at);   // bursts of 1 s with 0.2 s between: the shield (30, it recharges a little) goes in about 2 s
            ref var m = ref micro.Get(Crew);
            Assert.That(m.Shield, Is.EqualTo(0f), "no recharge while the pause runs");
            Assert.That(micro.Get(player).Shots, Is.GreaterThanOrEqualTo(2), "two bursts or more so far");
            Run(sim, 20, Crew, at);
            Assert.That(micro.Get(Crew).Hp, Is.LessThan(micro.Get(Crew).HpMax), "what the beam does after the shield is gone goes to HP");
            Aim(sim, Crew);   // fire again = stop
            Run(sim, 1);
            Assert.That(micro.Get(player).Firing, Is.False, "your guns are off");
            Run(sim, 4 * 30, Crew, at);
            Assert.That(micro.Get(Crew).Shield, Is.EqualTo(0f), "still paused 4 s after it hit zero");
            Run(sim, 2 * 30, Crew, at);
            Assert.That(micro.Get(Crew).Shield, Is.GreaterThan(0f), "recharging again after 5 s");
        }

        [Test]
        public void AHitPilotGetsAngryAndFollowsAloneAndForgetsWhenYouAreFarAway()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            Put(sim, Crew, new Vec2(10, 0)); Put(sim, Other, new Vec2(14, 0));
            Aim(sim, Crew);
            Run(sim, 20);
            Assert.That(fighters.Get(Crew).Angry, Is.True);
            Assert.That(sim.World.Npcs.Get(Crew).Follow, Is.EqualTo(player), "it follows the one it is angry at");
            Assert.That(fighters.Get(Other).Angry, Is.False, "its neighbour stays calm");
            Assert.That(sim.World.Npcs.Get(Other).Follow, Is.EqualTo(0));
            Put(sim, player, new Vec2(0, 3000 / Ships.PixelsPerCell + 50));   // beyond enemyForgets (the crew member is held where it is: it would fly after you)
            Run(sim, 9 * 30, Crew, new Vec2(10, 0));
            Assert.That(fighters.Get(Crew).Angry, Is.True, "data/combat.json forgetSeconds 10: nine seconds away is not long enough");
            Run(sim, 2 * 30, Crew, new Vec2(10, 0));
            Assert.That(fighters.Get(Crew).Angry, Is.False);
            Assert.That(sim.World.Npcs.Get(Crew).Follow, Is.EqualTo(0), "it lets go of you");
            Assert.That(fighters.Get(Crew).Beaming, Is.False);
        }

        [Test]
        public void EarthTrafficCannotBeFoughtAndNeverFightsBackAndAnAttackOnItDoesNothing()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            Assert.That(fighters.Has(Crew) && fighters.Has(Other), Is.True, "the Mining Operation's crew can be fought");
            foreach (var traffic in new[] { Traffic, Traffic + 1, Traffic + 2 })
            {
                Assert.That(sim.World.Npcs.Has(traffic) && !fighters.Has(traffic), Is.True, "own race: an NPC ship, but no fighter");
                Put(sim, traffic, new Vec2(10, 0));
                sim.Send(new Command(Combat.Sim.Combat.Focus, traffic));
                sim.Send(new Command(Combat.Sim.Combat.Fire, traffic));
            }
            Run(sim, 3 * 30);
            Assert.That(fighters.Get(player).Target, Is.EqualTo(0), "the player's guns took no aim");
            Assert.That(fighters.Get(player).Firing, Is.False);
            Assert.That(fighters.Get(player).Hp, Is.EqualTo(fighters.Get(player).HpMax), "and nobody shot at the player");
            Assert.That(sim.World.Alive(Traffic), Is.True);
        }

        [Test]
        public void WhileYourGunsFireYourShipIsInAFight()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            var far = new Vec2(-40, 0);   // out of the guns' reach: no beam lands, so nobody fights back
            Run(sim, 2, Crew, far);
            Assert.That(sim.World.Ships.Get(player).CombatUntil, Is.LessThanOrEqualTo(sim.Tick), "calm: not in a fight");
            Aim(sim, Crew);
            Run(sim, 3, Crew, far);
            Assert.That((fighters.Get(player).Hits, fighters.Get(Crew).Angry), Is.EqualTo((0, false)), "nobody was hit");
            Assert.That(sim.World.Ships.Get(player).CombatUntil, Is.GreaterThanOrEqualTo(sim.Tick), "your own guns firing put you in a fight (Core's mark the lab and the fitting read)");
            sim.Send(new Command(Combat.Sim.Combat.Fire, Crew));   // the guns stop
            Run(sim, 2, Crew, far);
            Assert.That(sim.World.Ships.Get(player).CombatUntil, Is.LessThanOrEqualTo(sim.Tick), "and the fight is over when they stop");
        }

        [Test]
        public void TheCrewStaysPassiveUntilHitThenFightsBackWithABeamOfItsOwn()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            Put(sim, Crew, new Vec2(10, 0));
            Run(sim, 5 * 30, Crew, new Vec2(10, 0));
            Assert.That((fighters.Get(Crew).Angry, fighters.Get(Crew).Firing, fighters.Get(player).Hits), Is.EqualTo((false, false, 0)), "close to the player and still it does nothing");
            Aim(sim, Crew);
            Run(sim, 5, Crew, new Vec2(10, 0));
            Assert.That((fighters.Get(Crew).Angry, fighters.Get(Crew).Firing, fighters.Get(Crew).Beaming), Is.EqualTo((true, true, true)));
            Assert.That(fighters.Get(player).Hits, Is.GreaterThan(0), "its beam reaches the player");
        }

        [Test]
        public void ABeamDealsTheDpsOnAverageNotMore()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            Put(sim, Crew, new Vec2(10, 0));
            fighters.Get(Crew).Shield = 0; fighters.Get(Crew).ShieldMax = 0;
            var hp = fighters.Get(Crew).Hp;
            Aim(sim, Crew);
            Run(sim, 36 * 10, Crew, new Vec2(10, 0));   // ten whole cycles of 1 s on and 0.2 s off: 12 s, 20 dps
            Assert.That(hp - fighters.Get(Crew).Hp, Is.EqualTo(20f * 12f).Within(2f), "the old shots did dps too: the balance holds");
        }

        [Test]
        public void StoppingAndStartingTheGunsInTheRestDoesNotSkipTheRest()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            var at = new Vec2(10, 0);
            Put(sim, Crew, at);
            Aim(sim, Crew);
            while (!fighters.Get(player).Beaming) Run(sim, 1, Crew, at);   // the burst begins ...
            while (fighters.Get(player).Beaming) Run(sim, 1, Crew, at);    // ... and ends: the first tick of the rest of 6
            Run(sim, 1, Crew, at);   // the second tick of the rest
            Assert.That(fighters.Get(player).Beaming, Is.False, "resting");
            sim.Send(new Command(Combat.Sim.Combat.Fire, Crew));   // off ...
            sim.Send(new Command(Combat.Sim.Combat.Fire, Crew));   // ... and on again in the same tick
            for (int i = 0; i < 4; i++) { Run(sim, 1, Crew, at); Assert.That(fighters.Get(player).Beaming, Is.False, $"tick {i} of the rest: the cycle went on, it was not restarted"); }
            Run(sim, 1, Crew, at);
            Assert.That(fighters.Get(player).Beaming, Is.True, "the rest is over: the next burst");
            Assert.That(fighters.Get(player).Shots, Is.EqualTo(2), "two bursts");
        }

        [Test]
        public void ABeamOnlyBurnsWhileTheTargetIsInRange()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            Put(sim, Crew, new Vec2(60, 0));   // beyond the laser (645 px, 32.25 cells)
            Aim(sim, Crew);
            Run(sim, 40, Crew, new Vec2(60, 0));
            Assert.That(fighters.Get(player).Beaming, Is.False);
            Assert.That(fighters.Get(Crew).Shield, Is.EqualTo(fighters.Get(Crew).ShieldMax));
            Run(sim, 40, Crew, new Vec2(20, 0));
            Assert.That(fighters.Get(player).Beaming || fighters.Get(player).Cycle > 0, Is.True, "in range: a burst starts");
        }

        [Test]
        public void AnAngryPilotHoversAtItsKeepingDistanceInsteadOfSittingOnTopOfYou()
        {
            var sim = Game(out var player);
            Put(sim, Crew, new Vec2(1, 1));   // right on top of the player when it gets hit
            Aim(sim, Crew);
            Run(sim, 1);
            sim.World.Find<Fighter>().Get(player).Firing = false;   // no more damage: only the chase is looked at
            Run(sim, 15 * 30);
            var far = (sim.World.Bodies.Get(Crew).Pos - sim.World.Bodies.Get(player).Pos).Length;
            Assert.That(far, Is.InRange(15f, 24f), "about 0.6 of the laser range (32.25 cells): it backed off and keeps its distance");
        }

        [Test]
        public void AnAngryPilotNeverOverlapsYouNotOnTheFirstTickNorWhenYouFlyIntoIt()
        {
            var sim = Game(out var player);
            Put(sim, Crew, new Vec2(1, 1));   // right on top of the player when it gets hit
            Aim(sim, Crew);
            float gap = 0, closest = float.MaxValue;
            int angryTicks = 0;
            for (int i = 0; i < 400; i++)
            {
                if (i == 1) sim.World.Find<Fighter>().Get(player).Firing = false;
                if (i > 60) sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(Crew).Pos));   // ram it
                sim.Step();
                if (sim.World.Npcs.Get(Crew).Follow == 0) continue;   // not angry yet: it is still on its rounds
                gap = 0.5f * sim.World.Npcs.Get(Crew).Keep;   // data/pilotflight.json "gap" x keep
                angryTicks++;
                closest = System.Math.Min(closest, (sim.World.Bodies.Get(Crew).Pos - sim.World.Bodies.Get(player).Pos).Length);
            }
            Assert.That(angryTicks, Is.GreaterThan(300));
            Assert.That(gap, Is.GreaterThan(5f));
            Assert.That(closest, Is.GreaterThan(gap * 0.97f), "never closer than the gap, whatever the player does");
        }

        [Test]
        public void ThePlayersDeathWakesTheNanoAtTheStationAndKeepsSalvage()
        {
            var sim = Game(out var player);
            var fighters = sim.World.Find<Fighter>();
            sim.World.Find<Salvage>().Get(player).Items.Add("scrap", 4);
            Put(sim, player, new Vec2(-60, 40));
            Put(sim, Crew, new Vec2(-70, 40));
            fighters.Get(player).Hp = 1; fighters.Get(player).Shield = 0; fighters.Get(player).ShieldDown = 1000;
            Aim(sim, Crew);   // you shoot it, it shoots back and you die
            var seen = Run(sim, 60);
            Assert.That(seen, Does.Contain(ShipEvents.Lost));
            var b = sim.World.Bodies.Get(player);
            Assert.That((b.Pos.X, b.Pos.Y), Is.EqualTo((89f, 6f)), "awake docked in the middle of Earth Station");
            Assert.That(Dock.At(sim.World, b.Pos, out _), Is.True, "the Garage deals at once");
            Assert.That(fighters.Get(player).Hp, Is.EqualTo(fighters.Get(player).HpMax), "a fresh ship");
            Assert.That(sim.World.Find<Salvage>().Get(player).Items.Of("scrap"), Is.EqualTo(4), "salvage is never lost");
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("nano"));
            Assert.That(fighters.Get(Crew).Angry, Is.False, "the killer forgets");
            Assert.That(fighters.Get(player).Target, Is.EqualTo(0));
        }

        [Test]
        public void AWreckWithSeveralDropsPaysEveryOneOfThemEachBetweenItsOwnLeastAndMost()
        {
            var sim = Game(out var player);
            var wreck = sim.World.Create();
            sim.World.Bodies.Set(wreck, Body.At(new Vec2(10, 0)));
            sim.World.Pickups.Set(wreck, new Pickup { Radius = 3 });
            sim.World.Find<Wreck>().Set(wreck, new Wreck { Class = "bigs", Loot = new[] { "boards", "lens" }, Pieces = new[] { 7, 5 }, Size = 6 });
            sim.Send(new Command(Pickups.Take, wreck));
            var seen = Run(sim, 20 * 30);
            var items = sim.World.Find<Salvage>().Get(player).Items;
            Assert.That((items.Of("boards"), items.Of("lens"), items.Of("scrap")), Is.EqualTo((7, 5, 0)));
            Assert.That(seen, Does.Contain(Combat.Sim.Combat.Looted));
        }

        [Test]
        public void ADestroyedPilotLeavesAWreckThatPaysSalvageNotCargo()
        {
            var sim = Game(out var player);
            sim.World.Find<Fighter>().Get(Crew).Hp = 5; sim.World.Find<Fighter>().Get(Crew).Shield = 0;
            Put(sim, Crew, new Vec2(10, 0));
            Aim(sim, Crew);
            var seen = Run(sim, 20);
            Assert.That(seen, Does.Contain(Combat.Sim.Combat.Destroyed));
            Assert.That(sim.World.Alive(Crew), Is.False);
            int wreck = 0;
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Find<Wreck>().Has(id)) wreck = id;
            Assert.That(wreck, Is.Not.EqualTo(0));
            sim.Send(new Command(Pickups.Take, wreck));
            Run(sim, 20 * 30);
            var scrap = sim.World.Find<Salvage>().Get(player).Items.Of("scrap");
            Assert.That(scrap, Is.InRange(1, 3), "a small ship's table");
            Assert.That(sim.World.Alive(wreck), Is.False, "the wreck breaks up and is gone");
        }

        [TestCase("kiter")] [TestCase(null)]
        public void TheWreckTheKillNamesSaysWhichEnemyDiedWhenItIsNotTheOneOfItsClass(string foe)
        {
            var sim = Game(out _);
            sim.World.Npcs.Get(Crew).Foe = foe;
            sim.World.Find<Fighter>().Get(Crew).Hp = 5; sim.World.Find<Fighter>().Get(Crew).Shield = 0;
            Put(sim, Crew, new Vec2(10, 0)); Aim(sim, Crew);
            var wreck = 0;
            for (int i = 0; i < 40 && wreck == 0; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == Combat.Sim.Combat.Destroyed && e.Entity == Crew) wreck = e.Other;
            }
            var said = System.Linq.Enumerable.First(GD.DevTools.Scenarios.StateJson.Of(sim)["entities"].Items, e => (int)e["id"].AsFloat() == wreck);   // the kill says its wreck
            Assert.That(sim.World.Find<Wreck>().Get(wreck).Foe, Is.EqualTo(foe));
            Assert.That(said["wreck"].AsString() + " " + said["foe"]?.AsString(), Is.EqualTo("midt " + foe), "the wreck is of the class, and says the foe only when it is not the class's own");
        }
    }
}
