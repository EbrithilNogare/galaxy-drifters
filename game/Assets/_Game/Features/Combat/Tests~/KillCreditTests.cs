using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.DevTools.Scenarios;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>Whose kill it is (docs/design/04-combat-death.md → Two sides): a ship that falls in a tick in which your ship hurt it is yours, whoever else hurt it. Entity 3 (the Mining Operation's crew) is the one that falls, paid and looted
    /// as a Wakeful leader (it gives Antimatter and much loot); 4 is its neighbour; the hunter is a copy of the crew made after them, the other side that hurts the victim too.</summary>
    public class KillCreditTests
    {
        const int Victim = 3, Other = 4;
        static readonly Vec2 VictimAt = new Vec2(10, 0), OtherAt = new Vec2(14, 0), HunterAt = new Vec2(10, 6);
        Simulation sim;
        int player, hunter;

        /// <summary>What the last tick of the victim paid: who got the kill (0: nobody), the pieces in its wreck, the player's gain.</summary>
        struct Paid { public int Kills, Killer, Antimatter, Xp; public int[] Loot; }

        ref Fighter F(int id) => ref sim.World.Find<Fighter>().Get(id);

        /// <summary>The new game, or with <paramref name="module"/> a Mili with only that fitted (the fitting feature writes the ship's numbers every tick, so they cannot be set by hand).</summary>
        void Game(params string[] modules)
        {
            var data = AppSimTests.RepoData();
            SaveData save = null;
            if (modules.Length > 0)
            {
                var shape = Ships.Find(data, "mili").Shape;
                var setup = new ShipSetup { Ship = "mili" };
                save = new SaveData { Flying = "mili", Level = 40, Xp = 220000 };
                save.Ships[0].Id = "mili";
                foreach (var m in modules)
                {
                    save.Stock.Add(new Stocked(m, 3, 1));
                    setup.Fitting.Add(new Placed(m, 3, m == "prism" || m == "shield" ? 0 : shape.Inner + shape.Engines));
                }
                save.Setups.Add(setup);
            }
            sim = NewGame.Create(1, data, out player, save, 0);
            sim.Step(2);
            hunter = sim.World.Create();
            sim.World.Npcs.Set(hunter, sim.World.Npcs.Get(Victim));
            sim.World.Bodies.Set(hunter, Body.At(HunterAt));
            Step();
            sim.World.Npcs.Get(Victim).Foe = "maxf";
            F(Victim).Shield = F(Victim).ShieldMax = 0f;
        }

        void Step()
        {
            foreach (var (id, at) in new[] { (Victim, VictimAt), (Other, OtherAt), (hunter, HunterAt) })
                if (sim.World.Alive(id)) sim.World.Bodies.Get(id) = Body.At(at);
            sim.Step();
        }

        void Hunts(int id, int prey)
        {
            ref var f = ref F(id);
            f.Angry = true; f.Target = prey; f.Firing = true;
            sim.World.Npcs.Get(id).Follow = prey;
        }

        void Press(int target) => sim.Send(new Command(Combat.Sim.Combat.Fire, target));

        int Antimatter() => sim.World.Find<Antimatter>() is { } a && a.Has(player) ? a.Get(player).Amount : 0;
        int Xp() => (int)StateJson.Of(sim)["entities"].Items.First(e => (int)e["id"].AsFloat() == player)["xp"].AsFloat();

        /// <summary>One tick with everything as it is, to measure what the victim loses in one; then the victim is left <paramref name="share"/> of that, and the next tick is its last.</summary>
        Paid Last(float share)
        {
            var hp = F(Victim).Hp;
            Step();
            var loss = hp - F(Victim).Hp;
            Assert.That(loss, Is.GreaterThan(0f), "somebody hurts it");
            F(Victim).Hp = loss * share;
            var paid = new Paid { Antimatter = -Antimatter(), Xp = -Xp() };
            Step();
            Assert.That(sim.World.Alive(Victim), Is.False, "it fell");
            foreach (var e in sim.Events.Items)
            {
                if (e.Type == Combat.Sim.Combat.EnemyKilled && e.Other == Victim) { paid.Kills++; paid.Killer = e.Entity; }
                if (e.Type == Combat.Sim.Combat.Destroyed && e.Entity == Victim) paid.Loot = sim.World.Find<Wreck>().Get(e.Other).Pieces.ToArray();
            }
            paid.Antimatter += Antimatter(); paid.Xp += Xp();
            return paid;
        }

        [Test]
        public void ABigShipAndABossKilledFromASmallOneAreSaidByTheirSizeAndTheirName()
        {
            Game();
            ref var npc = ref sim.World.Npcs.Get(Victim);
            npc.Foe = "oru"; npc.Class = "maxf";
            Press(Victim);
            Last(.5f);
            var said = sim.Events.Items.ToArray();
            Assert.That(said.Count(e => e.Type == "boss.killed:oru" && e.Entity == player), Is.EqualTo(1));
            Assert.That(said.Single(e => e.Type == Combat.Sim.Combat.Bigger).Value, Is.EqualTo(3f), "a Max from a Nano");
        }

        /// <summary>For the achievement "Wrong size": the sizes are Small, Mid, Big, Max.</summary>
        [TestCase("nano", "bigs", 2)]
        [TestCase("mids", "maxt", 2)]
        [TestCase("micro", "mids", 1)]
        [TestCase("maxs", "nano", -3)]
        public void AShipsSizeIsComparedWithYours(string own, string other, int sizes)
        {
            var data = GD.App.Sim.Tests.AppSimTests.RepoData();
            Assert.That(Combat.Sim.Combat.SizesOver(Ships.Find(data, own), Ships.Find(data, other)), Is.EqualTo(sizes));
        }

        /// <summary>The same kill with nobody else in it: what a kill of yours pays.</summary>
        Paid Alone(params string[] modules)
        {
            Game(modules);
            Press(Victim);
            var paid = Last(.5f);
            Assert.That((paid.Kills, paid.Killer), Is.EqualTo((1, player)));
            Assert.That(paid.Antimatter, Is.GreaterThan(0));
            Assert.That(paid.Xp, Is.GreaterThan(0));
            Assert.That(paid.Loot.Sum(), Is.GreaterThan(1));
            return paid;
        }

        static void Yours(Paid paid, Paid full, int killer)
        {
            Assert.That((paid.Kills, paid.Killer), Is.EqualTo((1, killer)), "one kill, yours");
            Assert.That(paid.Antimatter, Is.EqualTo(full.Antimatter));
            Assert.That(paid.Loot, Is.EqualTo(full.Loot), "nothing burnt");
        }

        /// <summary>Your beam burns it first, the other side's beam in the same tick takes the last of its hull: the other side's share of the tick alone would not (and yours alone would not either).</summary>
        [Test]
        public void YourBeamAndTheOtherSidesInItsLastTickMakeItYourKill()
        {
            var full = Alone();
            Game();
            Press(Victim);
            Hunts(hunter, Victim);
            var mine = F(player).Dps * 1.2f * Simulation.Dt;   // data/combat.json: beamOn 1 s, beamOff 0.2 s
            var hp = F(Victim).Hp;
            Step();
            Assert.That(hp - F(Victim).Hp, Is.GreaterThan(mine * 1.05f), "both hurt it in one tick");
            var paid = Last(.97f);   // more than yours alone takes: the last of it goes to the other side's beam
            Yours(paid, full, player);
            Assert.That(paid.Xp, Is.EqualTo(full.Xp));
        }

        [Test]
        public void OnlyTheOtherSideInItsLastTickPaysNothingAndBurnsHalfEvenWhenYouHitItEarlier()
        {
            var full = Alone();
            Game();
            Press(Victim);
            Step();
            Assert.That(F(Victim).Hp, Is.LessThan(F(Victim).HpMax), "you hit it earlier");
            Press(Victim);   // fire again = stop
            Hunts(hunter, Victim);
            Step();
            var paid = Last(.5f);
            Assert.That((paid.Kills, paid.Antimatter, paid.Xp), Is.EqualTo((0, 0, 0)));
            Assert.That(paid.Loot, Is.EqualTo(full.Loot.Select(p => p / 2).ToArray()), "half of it burnt");
        }

        /// <summary>A beam that does no damage is no hit: a ship with no laser cannot collect the other side's kills by aiming.</summary>
        [Test]
        public void AShipWithNoLaserGetsNothingByFiring()
        {
            Game("shield");
            Assert.That(F(player).Dps, Is.Zero);
            Press(Victim);
            Hunts(hunter, Victim);
            var paid = Last(.5f);
            Assert.That((paid.Kills, paid.Antimatter, paid.Xp), Is.EqualTo((0, 0, 0)));
        }

        [Test]
        public void TheLaserAPrismPlateThrowsBackCountsAsYourHit()
        {
            var full = Alone("prism");
            Game("prism");
            Hunts(Victim, player);
            Hunts(hunter, Victim);
            var paid = Last(.97f);
            Assert.That(F(player).Firing, Is.False, "your own guns are silent");
            Yours(paid, full, player);
        }

        [Test]
        public void TheSecondBeamOfAShardLaserCountsAsYourHit()
        {
            var full = Alone("shard");
            Game("shard");
            Press(Other);
            Hunts(Victim, player);
            Hunts(hunter, Victim);
            var paid = Last(.97f);
            Assert.That((F(player).Target, F(player).Split), Is.EqualTo((Other, Victim)));
            Yours(paid, full, player);
        }

        /// <summary>A ship of yours made after the hunter (so the hunter's beam is worked out first) still gets the kill of the ship the hunter took down in that tick.</summary>
        [Test]
        public void TheOrderTheShipsAreWorkedOutInDoesNotMatter()
        {
            Game();
            var late = sim.World.Create();
            sim.World.Ships.Set(late, new Ship { Class = sim.World.Ships.Get(player).Class });
            sim.World.Bodies.Set(late, Body.At(Vec2.Zero));
            sim.World.Bodies.Get(player) = Body.At(new Vec2(-200, 0));   // out of reach: only the late one's beam lands
            Step();
            Press(Victim);
            Hunts(hunter, Victim);
            var hp = F(Victim).Hp;
            Step();
            Assert.That(F(late).Beaming && !F(player).Beaming, Is.True);
            var hunters = F(hunter).Dps * 1.2f * Simulation.Dt * .25f;   // data/combat.json warDamage
            Assert.That(hp - F(Victim).Hp, Is.GreaterThan(hunters));
            F(Victim).Hp = hunters * .5f;   // the hunter alone takes it down, before the late ship's turn
            Step();
            var kills = sim.Events.Items.ToArray().Where(e => e.Type == Combat.Sim.Combat.EnemyKilled).ToArray();
            Assert.That(kills.Select(e => (e.Entity, e.Other)), Is.EqualTo(new[] { (late, Victim) }));
        }
    }
}
