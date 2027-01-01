using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Krett packs (docs/design/04-combat-death.md → Packs): a pack wakes together, calls the nearest calm pack when it is not beaten in time, and that one the next. Cross-feature (Sol places them, Combat
    /// fights them); the system with three packs in a row is made up in memory, never in data/.</summary>
    public class PackTests
    {
        const string Id = "packtest";

        const string Entry = @"{
            ""id"": ""packtest"", ""name"": ""Packtest"", ""star"": ""red"", ""zone"": ""badlands"",
            ""bodies"": [ { ""name"": ""Ash b"", ""type"": ""rocky"", ""au"": 1.0, ""station"": ""disc"" } ],
            ""startX"": 0, ""startY"": 0, ""starX"": 0, ""starY"": 0, ""crossSeconds"": 600, ""orbitsTo"": 0.9,
            ""stations"": [ { ""name"": ""Ash Dock"", ""body"": ""Ash b"", ""model"": ""station_disc"", ""x"": -500, ""y"": 0, ""cells"": 30 } ],
            ""backdrop"": [ { ""id"": ""ash-b"", ""body"": ""Ash b"", ""model"": ""planet_rocky"", ""layer"": ""planets"", ""x"": 20, ""y"": 60, ""depth"": 150, ""size"": 8, ""tint"": ""#b0602c"", ""mute"": 0.3 } ],
            ""homes"": [ { ""id"": ""a"", ""x"": 200, ""y"": 0, ""radius"": 12 }, { ""id"": ""b"", ""x"": 350, ""y"": 0, ""radius"": 12 }, { ""id"": ""c"", ""x"": 350, ""y"": 200, ""radius"": 12 } ],
            ""cast"": [ PACK_a, PACK_b, PACK_c, { ""class"": ""mili"", ""kind"": ""crew"", ""home"": ""b"" } ],
            ""trafficFrom"": 400
        }";

        static string Pack(string home) => string.Join(", ", Enumerable.Repeat($"{{ \"class\": \"micro\", \"foe\": \"krett_scout\", \"kind\": \"crew\", \"home\": \"{home}\" }}", 3));

        static string Append(string array, string entry)
        {
            var end = array.LastIndexOf(']');
            return array.Substring(0, end).TrimEnd() + ",\n" + entry + "\n]";
        }

        static Simulation Game(out int player, out List<int>[] packs, out CombatTuning t, out Foe scout)
        {
            var files = AppSimTests.RepoFiles();
            var entry = Entry;
            foreach (var h in new[] { "a", "b", "c" }) entry = entry.Replace("PACK_" + h, Pack(h));
            files["systems"] = Append(files["systems"], entry);
            // the ore field of an existing system, for this one: the test needs none, the game wants one for each system
            files["orefield"] = Append(files["orefield"], OreField(files["orefield"]));
            var data = DataSet.Load(files, FeatureList.Topics());
            t = CombatTuning.Of(data);
            scout = data.Get(Foe.Topic()).Single(f => f.Id == "krett_scout");
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id }, 0);
            sim.Step(5);
            var at = new[] { new Vec2(200, 0), new Vec2(350, 0), new Vec2(350, 200) };
            packs = at.Select(p => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_scout" && (sim.World.Bodies.Get(id).Pos - p).Length < 40f).ToList()).ToArray();
            foreach (var p in packs) Assert.That(p, Has.Count.EqualTo(3));
            return sim;
        }

        static string OreField(string fields)
        {
            var from = fields.IndexOf("{ \"id\": \"kilns\"", System.StringComparison.Ordinal);
            Assert.That(from, Is.GreaterThan(0), "orefield.json has the Kilns");
            var line = fields.Substring(from, fields.IndexOf('\n', from) - from).TrimEnd().TrimEnd(',');
            return line.Replace("\"kilns\"", "\"packtest\"");
        }

        static Fighter F(Simulation sim, int id) => sim.World.Find<Fighter>().Get(id);
        static int Angry(Simulation sim, List<int> pack) => pack.Count(id => sim.World.Alive(id) && F(sim, id).Angry);

        /// <summary>Steps with a player who never dies, parked at <paramref name="at"/>; returns how often a pack called.</summary>
        static int Run(Simulation sim, int player, Vec2 at, int ticks)
        {
            var calls = 0;
            for (int i = 0; i < ticks; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(at);
                ref var f = ref sim.World.Find<Fighter>().Get(player);
                f.Hp = f.HpMax;
                sim.Step(1);
                foreach (var e in sim.Events.Items) if (e.Type == Combat.Called) calls++;
            }
            return calls;
        }

        [Test]
        public void AScoutHasAHullAndNoShield()
        {
            var sim = Game(out _, out var packs, out _, out var scout);
            Assert.That((F(sim, packs[0][0]).Hp, F(sim, packs[0][0]).ShieldMax), Is.EqualTo((scout.Hull, 0f)));
        }

        [Test]
        public void OneThatAttacksBringsItsPackAndNobodyElse()
        {
            var sim = Game(out var player, out var packs, out var t, out _);
            Run(sim, player, new Vec2(180, 0), Simulation.Ticks(t.AlertSeconds) + 5);
            Assert.That(packs.Select(p => Angry(sim, p)), Is.EqualTo(new[] { 3, 0, 0 }));
        }

        [Test]
        public void APackNotBeatenInTimeCallsTheNearestAndThatOneTheNext()
        {
            var sim = Game(out var player, out var packs, out var t, out var scout);
            var at = new Vec2(180, 0);
            var call = Simulation.Ticks(scout.CallSeconds);
            Assert.That(Run(sim, player, at, call - 30), Is.EqualTo(0), "not yet");
            Assert.That(Run(sim, player, at, 90 + Simulation.Ticks(t.AlertSeconds)), Is.EqualTo(1), "three ships, one call");
            Assert.That(packs.Select(p => Angry(sim, p)), Is.EqualTo(new[] { 3, 3, 0 }), "the nearest pack comes, whole");
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Any(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "mili" && F(sim, id).Angry), Is.False, "a Wakeful beside them minds its own business");
            Run(sim, player, at, call * 3);
            Assert.That(packs.Select(p => Angry(sim, p)), Is.EqualTo(new[] { 3, 3, 3 }), "and calls the next");
            foreach (var id in packs[1]) Assert.That((sim.World.Bodies.Get(id).Pos - at).Length, Is.LessThan(60f), "it has flown in");
        }

        [Test]
        public void ThreeThatAttackTogetherRamOneAfterAnother()
        {
            var sim = Game(out var player, out var packs, out _, out _);
            var rams = new List<(long tick, int id)>();
            for (int i = 0; i < 11 * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(new Vec2(185, 0));
                ref var f = ref sim.World.Find<Fighter>().Get(player);
                f.Hp = f.HpMax;
                sim.Step(1);
                foreach (var e in sim.Events.Items) if (e.Type == Combat.LanceRams) rams.Add((sim.Tick, e.Entity));
            }
            TestContext.Out.WriteLine("RAMS " + string.Join(" ", rams));
            Assert.That(rams.Take(3).Select(r => r.id), Is.EquivalentTo(packs[0]), "each of them once");
            for (int i = 1; i < 3; i++) Assert.That(rams[i].tick - rams[i - 1].tick, Is.GreaterThan(Simulation.TickRate), "more than a second apart, never all at once");
        }

        [Test]
        public void APackBeatenInTimeCallsNobody()
        {
            var sim = Game(out var player, out var packs, out var t, out var scout);
            var call = Simulation.Ticks(scout.CallSeconds);
            Run(sim, player, new Vec2(180, 0), call / 2);
            foreach (var id in packs[0]) sim.World.Destroy(id);
            Assert.That(Run(sim, player, new Vec2(180, 0), call * 2), Is.EqualTo(0));
            Assert.That(packs.Skip(1).Select(p => Angry(sim, p)), Is.EqualTo(new[] { 0, 0 }));
        }

        [Test]
        public void ThePlayerWhoLeavesIsForgottenAlsoByThePackThatWasCalled()
        {
            var sim = Game(out var player, out var packs, out var t, out var scout);
            Run(sim, player, new Vec2(180, 0), Simulation.Ticks(scout.CallSeconds + t.AlertSeconds + 2f));
            Assert.That(Angry(sim, packs[1]), Is.EqualTo(3));
            Run(sim, player, new Vec2(-500, 300), Simulation.Ticks(t.PackPatience + t.ForgetSeconds + 60f));
            Assert.That(packs.Select(p => Angry(sim, p)), Is.EqualTo(new[] { 0, 0, 0 }));
        }

        [Test]
        public void TheSameFightIsTheSameFight()
        {
            ulong Play() { var sim = Game(out var player, out _, out _, out _); Run(sim, player, new Vec2(180, 0), 1500); return sim.Hash(); }
            Assert.That(Play(), Is.EqualTo(Play()));
        }

        [Test]
        public void AFoeWithItsOwnModelIsDrawnAsItAndItsClassKeepsItsLook()
        {
            var data = AppSimTests.RepoData();
            Assert.That(Crew.Of(data, "micro", CastKind.Crew, "krett_scout").Model, Is.EqualTo("krett_scout"));
            Assert.That(Crew.Of(data, "micro", CastKind.Crew).Model, Is.Not.EqualTo("krett_scout"));
            Assert.That(Crew.Of(data, "micro", CastKind.Pilot, "krett_scout").Model, Is.Not.EqualTo("krett_scout"), "only an enemy flies it");
        }
    }
}
