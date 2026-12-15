using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Features.Settings.Tests
{
    /// <summary>The Debug menu's load test in the whole game (the command <c>debug.load</c>, Core's <see cref="WorldLoad"/>): the real spawners of Mining (the ore field) and Sol (the pilots and the traffic) make the world N times as full,
    /// a few a tick, and give it back when the factor goes down; what they make is debug-only: not in the save, no XP, nothing to take, nobody to fight. Only Core's stores and strings are used, as the menu does.</summary>
    public class WorldLoadGameTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(5);
            return sim;
        }

        static int Ore(Simulation sim)
        {
            var n = 0;
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Alive(id) && sim.World.Pickups.Has(id) && sim.World.Pickups.Get(id).Taken == 0 && sim.World.Bodies.Has(id)) n++;
            return n;
        }

        static int Ships(Simulation sim)
        {
            var n = 0;
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Alive(id) && (sim.World.Npcs.Has(id) || sim.World.Ships.Has(id))) n++;   // docked and away traffic have no body for a while, they are still ships of the system
            return n;
        }

        static void Load(Simulation sim, int player, float factor) => sim.Send(new Command(WorldLoad.Name, player, new Vec2(factor, 0)));

        [Test]
        public void TheRealSpawnersMakeTheWorldNTimesAsFullAFewATickAndGiveItBack()
        {
            var sim = Game(out var player);
            int ore = Ore(sim), ships = Ships(sim);
            Assert.That(ore, Is.GreaterThan(30), "the normal Sol field");
            Load(sim, player, 4);
            sim.Step();
            Assert.That(Ore(sim), Is.LessThan(ore * 4), "it builds up over some ticks, not in one");
            sim.Step(40);
            Assert.That(Ore(sim), Is.InRange(ore * 3.5f, ore * 4.2f), "about four times the ore");
            Assert.That(Ships(sim), Is.InRange(ships * 3.2f, ships * 4.2f), "and about four times the ships (the player is one of them)");
            Load(sim, player, 1);
            sim.Step(40);
            Assert.That(Ore(sim), Is.EqualTo(ore), "back to the normal field");
            Assert.That(Ships(sim), Is.EqualTo(ships), "and the normal pilots");
        }

        [Test]
        public void WhatTheTestMakesIsNotSavedAndPaysNothing()
        {
            var sim = Game(out var player);
            var plain = Game(out var other);   // the same game with no load: what the save of a loaded one must equal at the same tick
            int first = sim.World.NextId;
            Load(sim, player, 6);
            sim.Step(60);
            for (int id = first; id < sim.World.NextId; id++)
                if (sim.World.Npcs.Has(id)) Assert.That(sim.World.Npcs.Get(id).Friendly, Is.True, $"pilot {id} can never be fought: no kill, no loot, no XP");
            sim.Step(4500);   // two minutes and more: the traffic has docked, left and sent its next pilots (a new pilot each trip)
            for (int id = first; id < sim.World.NextId; id++)
                if (sim.World.Npcs.Has(id)) Assert.That(sim.World.Npcs.Get(id).Friendly, Is.True, $"pilot {id} is still never fought after its next trip");
            plain.Step(60 + 4500);
            var rules = GameSave.Rules(AppSimTests.RepoData());
            var before = GameSave.Capture(plain, other, new SaveData(), GameSaveTests.Now);
            Assert.That(Save.Write(GameSave.Capture(sim, player, new SaveData(), GameSaveTests.Now), rules), Is.EqualTo(Save.Write(before, rules)), "the save is the same with or without the load");
            // fly to the nearest extra rock and wait: nothing is taken
            int rock = 0; float best = float.MaxValue;
            for (int id = first; id < sim.World.NextId; id++)
                if (sim.World.Pickups.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Npcs.Has(id) && (sim.World.Bodies.Get(id).Pos - sim.World.Bodies.Get(player).Pos).Length is var d && d < best) { rock = id; best = d; }
            Assert.That(rock, Is.GreaterThan(0), "there are extra rocks");
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(900);
            Assert.That(sim.World.Pickups.Get(rock).Taken, Is.EqualTo(0), "the ship reached it and took nothing");
            var after = GameSave.Capture(sim, player, new SaveData(), GameSaveTests.Now);
            Assert.That((after.Level, after.Xp, after.Lode), Is.EqualTo((before.Level, before.Xp, before.Lode)), "no XP, no coins");
            Assert.That(GameSave.Capture(sim, player, new SaveData(), GameSaveTests.Now).Cargo, Is.EqualTo(before.Cargo), "nothing in the hold");
        }

        [Test]
        public void TheFactorCanGoUpAndDownWithoutLeavingAnythingBehind()
        {
            var sim = Game(out var player);
            int ore = Ore(sim), ships = Ships(sim);
            foreach (var f in new[] { 2f, 8f, 3f, 5.5f, 1f })
            {
                Load(sim, player, f);
                sim.Step(120);
            }
            Assert.That((Ore(sim), Ships(sim)), Is.EqualTo((ore, ships)));
        }
    }
}
