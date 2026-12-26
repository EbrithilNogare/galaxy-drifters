using System;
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
    /// <summary>The Scar (docs/design/03-universe-zones.md → The Scar; 04-combat-death.md → Two sides): three fronts where the Oolm and the Tesk fight each other while a player is near, radiation that takes the Tesk's shields too, a pulsar, no station.</summary>
    public class ScarTests
    {
        const string Id = "scar";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Scar => StarSystem.Find(Data, Id);
        static Vec2 Home(string id) => Scar.Homes.Single(h => h.Id == id).At;
        static Vec2 Front(string name) => (Home("oolm-" + name) + Home("tesk-" + name)) * .5f;
        /// <summary>A place near that front, toward the middle, out of everybody's sight.</summary>
        static Vec2 Watch(string front) => Front(front) * (1f - 90f / Front(front).Length);
        Simulation sim;
        int player;

        void Game(Vec2 at)
        {
            sim = NewGame.Create(1, Data, out player, new SaveData { System = Id, X = at.X, Y = at.Y, Level = 40, Xp = 220000 }, 0);
            sim.Step(3);
        }

        int[] All(string pack) => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId.StartsWith(pack, StringComparison.Ordinal)).ToArray();
        ref Fighter F(int id) => ref sim.World.Find<Fighter>().Get(id);
        Vec2 Pos(int id) => sim.World.Bodies.Get(id).Pos;
        int Kinds(string foe, string front) => All(foe).Count(id => (Pos(id) - Front(front)).Length < 100f);

        void Stay(Vec2 at, float seconds)
        {
            for (int i = 0; i < seconds * Simulation.TickRate; i++) { sim.World.Bodies.Get(player) = Body.At(at); F(player).Hp = F(player).HpMax; sim.Step(); }
        }

        static Vec2 Arc(string system, string to)
        {
            var here = StarSystem.Find(Data, system);
            return here.Middle + JumpFeature.Direction(Travel.Gates(Data, system).Single(g => g.Target == to).Degrees) * (0.9f * Chart.Radius(Data, here));
        }

        [Test]
        public void ItIsAStationlessBattlefieldInRadiationBetweenTheOolmAndTheTesk()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Scar.Name, Scar.Star, Scar.Zone, Scar.Stationless, Scar.Stations.Length, Travel.Rule(Data, Id)), Is.EqualTo(("The Scar", "pulsar", "badlands", true, 0, "radiation")));
            Assert.That(Travel.Gates(Data, Id).ToDictionary(g => g.Target, g => g.Toll), Is.EquivalentTo(new System.Collections.Generic.Dictionary<string, int> { ["leaving"] = 0, ["lohun"] = 0, ["tessar"] = 1000 }));
            foreach (var n in new[] { "leaving", "lohun", "tessar" }) Assert.That(Travel.Gates(Data, n).Select(g => g.Target), Does.Contain(Id), n);
            Assert.That(Data.Get(OreField.Topic()).Single(o => o.System == Id).Ores, Is.EqualTo(new[] { "pyrax", "aurelite" }));
        }

        [Test]
        public void YouArriveInPeaceByEveryArc()
        {
            var sight = CombatTuning.Of(Data).SensorRange / Ships.PixelsPerCell;
            var war = CombatTuning.Of(Data).WarReach / Ships.PixelsPerCell;
            foreach (var at in Travel.Gates(Data, Id).Select(g => Arc(Id, g.Target)).Append(Scar.Start))
                foreach (var h in Scar.Homes) Assert.That((h.At - at).Length, Is.GreaterThan(war + sight + h.Radius), h.Id + ": no war wakes where you arrive");
        }

        [Test]
        public void ThePulsarHasTwoBeamsThatTurnSlowlyAndNoOtherStarHas()
        {
            var looks = Data.Get(SunLook.Topic());
            var star = looks.Single(l => l.Id == Scar.Backdrop.Single(b => b.Sun != null).Sun);
            Assert.That((star.Id, star.Beams > 0f), Is.EqualTo(("pulsar", true)));
            Assert.That(star.BeamSeconds, Is.InRange(6f, 10f), "a slow turn, never a flash");
            Assert.That(looks.Where(l => l != star).All(l => l.Beams == 0f), Is.True);
        }

        [Test]
        public void OldWrecksOfBothSidesLieAmongTheHulksFarFromTheFronts()
        {
            var sight = CombatTuning.Of(Data).SensorRange / Ships.PixelsPerCell;
            foreach (var race in new[] { "oolm", "tesk" })
            {
                var places = Data.Get(BookRace.Topic()).Single(b => b.Id == race).Places.Where(p => p.System == Id).ToArray();
                Assert.That(places.Length, Is.EqualTo(4), race);
                foreach (var p in places)
                {
                    Assert.That(Scar.Backdrop.Count(b => b.Id.StartsWith("hulk", StringComparison.Ordinal) && (b.At - p.At).Length < 60f), Is.GreaterThanOrEqualTo(5), p.Id);
                    foreach (var h in Scar.Homes) Assert.That((h.At - p.At).Length, Is.GreaterThan(sight + h.Radius), p.Id + " can be searched in peace");
                }
            }
        }

        [Test]
        public void RadiationLeavesTheTeskNoShieldAndTheOolmTheirGelAndNobodyHides()
        {
            Game(Scar.Start);
            Stay(Scar.Start, 1f);
            Assert.That((All("oolm").Length, All("tesk").Length), Is.EqualTo((10, 14)));
            foreach (var id in All("tesk")) Assert.That((F(id).Shield, F(id).ShieldMax), Is.EqualTo((0f, 0f)));
            foreach (var id in All("oolm")) Assert.That((F(id).Gel, F(id).Shield > 0f, Cloaked.Is(sim.World, id)), Is.EqualTo((true, true, false)));
            foreach (var foe in new[] { "oolm_warship", "tesk_warship" }) Assert.That(Kinds(foe, "east"), Is.GreaterThan(0), foe + " stands on the strongest front");
        }

        [Test]
        public void NobodyFightsWhileNobodyIsThereToSeeIt()
        {
            Game(Scar.Start);
            Stay(Scar.Start, 40f);
            Assert.That((All("oolm").Length, All("tesk").Length), Is.EqualTo((10, 14)));
            Assert.That(All("").Any(id => F(id).Angry), Is.False);
        }

        [TestCase("north")]
        [TestCase("east")]
        [TestCase("south")]
        public void TheTwoSidesFightEachOtherWhenYouWatchFromAfar(string front)
        {
            Game(Watch(front));
            Stay(Watch(front), 30f);
            var near = All("").Where(id => (Pos(id) - Front(front)).Length < 120f).ToArray();
            foreach (var side in new[] { "oolm", "tesk" }) Assert.That(near.Any(id => sim.World.Npcs.Get(id).FoeId.StartsWith(side, StringComparison.Ordinal) && F(id).Angry && F(id).Target != player), Is.True, side + " fights");
            Assert.That(near.Any(id => F(id).Target == player), Is.False, "and they leave you alone");
        }

        [Test]
        public void WhoYouShootTurnsOnYouAndNoPackIsCalledAgainstTheOtherSide()
        {
            Game(Watch("north"));
            var calls = 0;
            for (int i = 0; i < 40 * Simulation.TickRate; i++) { Stay(Watch("north"), .03f); calls += sim.Events.Items.ToArray().Count(e => e.Type == Combat.Called); }
            Assert.That(calls, Is.EqualTo(0));
            var one = All("").First(id => F(id).Angry && F(id).Target != player);
            F(one).Hp = F(one).HpMax;
            sim.World.Bodies.Get(player) = Body.At(Pos(one) + new Vec2(10f, 0f));
            sim.Send(new Command(Combat.Fire, one));
            for (int i = 0; i < 60 && F(one).Target != player; i++) { F(player).Hp = F(player).HpMax; sim.Step(); }
            Assert.That(F(one).Target, Is.EqualTo(player));
        }

        /// <summary>Who holds the front when nobody helps: the player comes at another moment each time and watches from afar.</summary>
        [TestCase("north")]
        [TestCase("east")]
        [TestCase("south")]
        public void NeitherSideWinsAFrontNearlyAlways(string front)
        {
            const int Fights = 16;
            int oolm = 0, tesk = 0;
            for (var n = 0; n < Fights; n++)
            {
                Game(Scar.Start);
                Stay(Scar.Start, 5f + 9.1f * n);
                int Left(string side) => All(side).Count(id => (Pos(id) - Front(front)).Length < 250f);
                for (var s = 0; s < 600 && Left("oolm") > 0 && Left("tesk") > 0; s++) Stay(Watch(front), 1f);
                if (Left("tesk") == 0) oolm++; else if (Left("oolm") == 0) tesk++;   // one that never ends is nobody's
            }
            Assert.That(Math.Min(oolm, tesk), Is.GreaterThanOrEqualTo(3), $"of {Fights} fights the Oolm won {oolm}, the Tesk {tesk}");
        }

        [TestCase("scar", "tessar", 1000)]
        [TestCase("tessar", "scar", 1000)]
        [TestCase("scar", "leaving", 0)]
        [TestCase("lohun", "scar", 0)]
        public void OnlyTheWayToAndFromTessarCostsItsToll(string from, string to, int toll)
        {
            var at = Arc(from, to);
            sim = NewGame.Create(1, Data, out player, new SaveData { System = from, Home = "narrows", X = at.X, Y = at.Y, Level = 40, Xp = 220000, JumpDrive = true, Lode = 5000 }, 0);
            sim.World.Find<Cells>().Get(player).Count = 1;
            sim.Step(3);
            sim.Send(new Command(JumpFeature.Charge, player));
            SaveData there = null;
            for (var i = 0; i < 400 && there == null; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) there = Travel.After(Data, sim, player, null, e, 0);
            }
            Assert.That((there?.System, there?.Lode), Is.EqualTo((to, (int?)(5000 - toll))));
        }
    }
}
