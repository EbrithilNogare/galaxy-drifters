using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Tessar and the Tesk (docs/design/03-universe-zones.md → Tessar, 04-combat-death.md → Keeping distance): a Frontier under a ringed star where every jump in and out costs a toll, and ships that shoot from their longest reach once you shoot them.</summary>
    public class TessarTests
    {
        const string Id = "tessar";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Tessar => StarSystem.Find(Data, Id);
        static int Toll => Tessar.Toll;
        static Foe Kind(string id) => Data.Get(Foe.Topic()).Single(f => f.Id == id);
        Simulation sim;
        int player;

        /// <summary>A game in <paramref name="system"/>, the ship in the arc to <paramref name="to"/>, with the drive, cells and that much Lode.</summary>
        void InArc(string system, string to, int lode, SaveData from = null)
        {
            var gate = Travel.Gates(Data, system).Single(g => g.Target == to);
            var here = StarSystem.Find(Data, system);
            var at = here.Middle + JumpFeature.Direction(gate.Degrees) * (0.9f * Chart.Radius(Data, here));
            var save = from ?? new SaveData { System = system, Home = "narrows", X = at.X, Y = at.Y, Level = 40, Xp = 220000, JumpDrive = true, Lode = lode };
            sim = NewGame.Create(1, Data, out player, save, 0);
            if (from == null) sim.World.Find<Cells>().Get(player).Count = 3;
            sim.Step(3);
        }

        int Lode => GameSave.Capture(sim, player, null, 0).Lode;
        JumpDrive Drive => JumpFeature.StateOf(sim.World, player).Value;

        /// <summary>Presses Jump and steps until the jump is done: the save it leads to, or null when none came.</summary>
        SaveData Jump(string command = JumpFeature.Charge)
        {
            sim.Send(new Command(command, player));
            for (var i = 0; i < 400; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) return Travel.After(Data, sim, player, null, e, 0);
            }
            return null;
        }

        [Test]
        public void ItIsAStationlessFrontierBehindTheLeavingUnderAStarInARing()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Tessar.Name, Tessar.Zone, Tessar.Stationless, Travel.Rule(Data, Id)), Is.EqualTo(("Tessar", "frontier", true, "")));
            Assert.That(Travel.Gates(Data, Id).Select(g => g.Target), Is.EquivalentTo(new[] { "leaving", "scar", "setik" }));
            Assert.That(Data.Get(OreField.Topic()).Single(o => o.System == Id).Ores, Is.EqualTo(new[] { "pyrax", "cryonite" }));
            var star = Tessar.Backdrop.Single(b => b.Sun != null);
            var ring = Tessar.Backdrop.Single(b => b.Model != null && b.Model.StartsWith("ringwork", System.StringComparison.Ordinal));
            Assert.That((ring.At, ring.Depth), Is.EqualTo((star.At, star.Depth)), "the ring stands round the star");
            Assert.That(ring.Size, Is.GreaterThan(2f * star.Size));
        }

        [Test]
        public void FourWrecksAndAnArchiveHoldPiecesOfTheirBooks()
        {
            var books = Data.Get(BookRace.Topic()).Single(b => b.Id == "tesk");
            Assert.That(books.Places.Where(p => p.System == Id).Count(p => !p.Archive), Is.EqualTo(4));
            Assert.That(books.Places.Count(p => p.System == Id && p.Archive), Is.EqualTo(1));
        }

        [Test]
        public void TheTeskLiveFarFromTheArrivalAndLeaveYouAlone()
        {
            var t = CombatTuning.Of(Data);
            InArc(Id, "leaving", 0);
            var arrival = sim.World.Bodies.Get(player).Pos;
            foreach (var h in Tessar.Homes)
            {
                foreach (var from in new[] { arrival, Tessar.Start }) Assert.That((h.At - from).Length, Is.GreaterThan(t.SensorRange / Ships.PixelsPerCell + h.Radius), h.Id + " is far from the arrival");
                foreach (var o in Tessar.Homes.Where(o => o != h)) Assert.That((h.At - o.At).Length, Is.GreaterThan(t.PackReach / Ships.PixelsPerCell + h.Radius + o.Radius), "two packs, not one");
            }
            var tesk = Tesk();
            Assert.That((tesk.Length, tesk.Count(id => sim.World.Npcs.Get(id).FoeId == "tesk_warship")), Is.EqualTo((35, 10)));
            for (var i = 0; i < 20 * Simulation.TickRate; i++) { Hold(tesk[0], 12f); sim.Step(); }
            foreach (var id in tesk) Assert.That((sim.World.Find<Fighter>().Get(id).Angry, sim.World.Find<Fighter>().Get(id).Alert), Is.EqualTo((false, 0)));
        }

        int[] Tesk() => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId.StartsWith("tesk", System.StringComparison.Ordinal)).ToArray();

        /// <summary>That ship held so far east of the player's, both whole.</summary>
        void Hold(int foe, float apart)
        {
            sim.World.Bodies.Get(player) = Body.At(Tessar.Start);
            sim.World.Bodies.Get(foe) = Body.At(Tessar.Start + new Vec2(apart, 0f));
            foreach (var id in new[] { player, foe }) { ref var f = ref sim.World.Find<Fighter>().Get(id); f.Hp = f.HpMax; }
        }

        [TestCase("tesk_scout")]
        [TestCase("tesk_warship")]
        public void AShotTeskFightsFromTheEndOfItsReach(string kind)
        {
            InArc(Id, "leaving", 0);
            var foe = Tesk().First(id => sim.World.Npcs.Get(id).FoeId == kind);
            foreach (var id in Tesk()) if (id != foe) sim.World.Bodies.Get(id) = Body.At(new Vec2(5000f + 100f * id, 5000f));
            Hold(foe, 20f);
            var fighter = sim.World.Find<Fighter>().Get(foe);
            Assert.That((fighter.Shield, fighter.ShieldMax, fighter.Silk, fighter.Gel, fighter.Hides, fighter.Hears), Is.EqualTo((Kind(kind).Shield, Kind(kind).Shield, false, false, false, false)), "a shield like a human ship's");
            sim.Send(new Command(Combat.Fire, foe));
            for (var i = 0; i < 2 * Simulation.TickRate; i++) { Hold(foe, 20f); sim.Step(); }
            sim.Send(new Command(Combat.Fire, foe));   // stop: only its own flight counts
            var hits = sim.World.Find<Fighter>().Get(player).Hits;
            for (var i = 0; i < 25 * Simulation.TickRate; i++) { var at = sim.World.Bodies.Get(foe); Hold(foe, 20f); sim.World.Bodies.Get(foe) = at; sim.Step(); }
            var reach = CombatTuning.Of(Data).LaserRange / Ships.PixelsPerCell;
            Assert.That((sim.World.Bodies.Get(foe).Pos - Tessar.Start).Length, Is.InRange(0.85f * reach, reach), "it backs off to where only just its guns reach");
            Assert.That(sim.World.Find<Fighter>().Get(player).Hits, Is.GreaterThan(hits), "and fires from there");
        }

        [TestCase("tesk_scout", "oolm_scout")]
        [TestCase("tesk_warship", "oolm_warship")]
        public void TheyAreAboutAsStrongAsTheOolmAndDropTheirGlyphsTheSameWay(string tesk, string oolm)
        {
            var (a, b) = (Kind(tesk), Kind(oolm));
            Assert.That((a.Hull + a.Cover) / (b.Hull + b.Cover), Is.InRange(0.9f, 1.1f));
            Assert.That(a.Dps / b.Dps, Is.InRange(0.9f, 1.1f));
            string Loot(string id) => string.Join(" ", Data.Get(LootTable.Topic()).Single(l => l.Id == id).Drops.Select(d => d.Resource + d.Min + "-" + d.Max));
            Assert.That(Loot(tesk), Is.EqualTo(Loot(oolm).Replace("gel", "glyphs")));
        }

        [Test]
        public void EveryJumpInAndEveryJumpOutCostsTheTollAndNoOtherJumpDoes()
        {
            InArc("leaving", Id, 5000);
            Assert.That(JumpFeature.Of(sim).Gates.ToDictionary(g => g.Target, g => g.Toll), Is.EquivalentTo(new System.Collections.Generic.Dictionary<string, int> { [Id] = Toll, ["lohun"] = 0, ["uloh"] = 0, ["scar"] = 0, ["setik"] = 0, ["hollow"] = 0 }));
            var there = Jump();
            Assert.That((there.System, there.Lode, there.Lab.Cells, Drive.Toll, Drive.Paid), Is.EqualTo((Id, 5000 - Toll, 2, Toll, Toll)));
            InArc(Id, "leaving", 0, Save.Read(Save.Write(there, GameSave.Rules(Data)), GameSave.Rules(Data)));
            sim.Step(30);
            Assert.That(Lode, Is.EqualTo(5000 - Toll), "paid once");
            var back = Jump();
            Assert.That((back.System, back.Lode), Is.EqualTo(("leaving", 5000 - 2 * Toll)));
            InArc("leaving", "lohun", 5000);
            Assert.That((Jump().Lode, Drive.Toll), Is.EqualTo((5000, 0)));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(240)]
        public void WhoHasLessPaysWhatThereIsAndStillJumps(int lode)
        {
            Assert.That(lode, Is.LessThan(Toll));
            foreach (var (from, to) in new[] { ("leaving", Id), (Id, "leaving") })
            {
                InArc(from, to, lode);
                Assert.That(JumpFeature.Of(sim).PaysOf(sim.World, player, Toll), Is.EqualTo(lode));
                var save = Jump();
                Assert.That((save?.System, save?.Lode, Drive.Toll, Drive.Paid), Is.EqualTo((to, (int?)0, Toll, lode)));
            }
        }

        [TestCase("press")]
        [TestCase("left")]
        [TestCase("loaded")]
        public void AJumpThatIsNotDoneCostsNothing(string how)
        {
            InArc("leaving", Id, 5000);
            sim.Send(new Command(JumpFeature.Charge, player));
            sim.Step(200);
            Assert.That((Drive.Charging, Lode), Is.EqualTo((true, 5000)));
            if (how == "press") sim.Send(new Command(JumpFeature.Charge, player));
            if (how == "left") sim.World.Bodies.Get(player) = Body.At(Vec2.Zero + new Vec2(100f, 0f));
            if (how == "loaded")
            {
                var save = Save.Read(Save.Write(GameSave.Capture(sim, player, null, 0), GameSave.Rules(Data)), GameSave.Rules(Data));
                InArc("leaving", Id, 0, save);
            }
            for (var i = 0; i < 400; i++) { sim.Step(); foreach (var e in sim.Events.Items) Assert.That(e.Type, Is.Not.EqualTo(JumpFeature.Done)); }
            Assert.That((Lode, sim.World.Find<Cells>().Get(player).Count), Is.EqualTo((5000, 3)));
        }

        [Test]
        public void EarthAndBackPaysTheTollBothWays()
        {
            var save = new SaveData { System = Id, Home = "narrows", X = Tessar.Start.X, Y = Tessar.Start.Y, Level = 40, Xp = 220000, JumpDrive = true, Lode = 5000 };
            save.Skills.Learned.Add("earth-jump");
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.World.Find<Cells>().Get(player).Count = 3;
            sim.Step(3);
            Assert.That(JumpFeature.Of(sim).FarToll(sim.World, player), Is.EqualTo(Toll));
            var earth = Jump(JumpFeature.Earth);
            Assert.That((earth.System, earth.Lode), Is.EqualTo(("sol", 5000 - Toll)));
            sim = NewGame.Create(1, Data, out player, earth, 0);
            sim.World.Find<Cells>().Get(player).Count = 3;
            sim.Step(3);
            var back = Jump(JumpFeature.Earth);
            Assert.That((back.System, back.Lode), Is.EqualTo((Id, 5000 - 2 * Toll)));
        }

        [Test]
        public void AShipLostInTessarWakesAtItsLastStationWithoutAToll()
        {
            InArc(Id, "leaving", 5000);
            sim.World.Find<Fighter>().Get(player).Hp = 1f;
            var foe = Tesk()[0];
            sim.Send(new Command(Combat.Fire, foe));
            SaveData woke = null;
            for (var i = 0; i < 60 * Simulation.TickRate && woke == null; i++)
            {
                if (SolFeature.FarWake(sim) == null)
                {
                    sim.World.Bodies.Get(player) = Body.At(Tessar.Start); sim.World.Bodies.Get(foe) = Body.At(Tessar.Start + new Vec2(15f, 0f));
                    ref var f = ref sim.World.Find<Fighter>().Get(player); f.Shield = 0f; f.Hp = System.Math.Min(f.Hp, 1f);
                }
                sim.Step();
                woke = Travel.Respawn(Data, sim, player, null, 0);
            }
            Assert.That((woke?.System, woke?.Lode), Is.EqualTo(("narrows", (int?)5000)));
        }

        [Test]
        public void NoBlackHoleLeadsPastAToll()
        {
            foreach (var s in Data.Get(StarSystem.Topic()).Where(s => s.Hole != null))
                foreach (var to in new[] { s.Hole.To, s.Hole.On?.To }.Where(to => to != null))
                    Assert.That((s.Toll, StarSystem.Find(Data, to).Toll), Is.EqualTo((0, 0)), "the hole's question names no toll");
        }
    }
}
