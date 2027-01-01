using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Leaving (docs/design/03-universe-zones.md), the first system of Shroud: the Swallow's hole leads on to it for a pilot with the second Sunlighter map, it is dark, and the Oolm drift there unseen.</summary>
    public class LeavingTests
    {
        const string Id = "leaving";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Leaving => StarSystem.Find(Data, Id);

        /// <summary>In the warning ring of <paramref name="system"/>'s hole, with the crossing, and with the second map or not.</summary>
        static Simulation AtHole(string system, bool map, int cells, out int player)
        {
            var save = new SaveData { System = system, Home = "narrows", X = 30, Y = 0, Level = 40, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse" } } };
            if (map) save.Missions.Done.Add("map-wrecks");
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.World.Find<Cells>().Get(player).Count = cells;
            sim.Step(5);
            return sim;
        }

        /// <summary>The save the crossing after this answer leads to, or null when none begins.</summary>
        static SaveData Cross(Simulation sim, int player, string answer)
        {
            sim.Send(new Command(answer, player));
            sim.Step();
            sim.World.Bodies.Get(player) = Body.At(Vec2.Zero);
            for (var i = 0; i < 400; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) return Travel.After(Data, sim, player, null, e, 0);
            }
            return null;
        }

        static int CellsOf(Simulation sim, int player) => sim.World.Find<Cells>().Get(player).Count;

        [Test]
        public void WithTheSecondMapTheSwallowLeadsOnForACellAndStillBackForNothing()
        {
            var sim = AtHole("swallow", true, 2, out var p);
            Assert.That((JumpFeature.StateOf(sim.World, p).Value.Asking, JumpFeature.Of(sim).LeadsOn(sim.World, p)), Is.EqualTo((true, true)));
            var save = Cross(sim, p, JumpFeature.ConfirmOn);
            Assert.That((save?.System, save?.X, save?.Y, CellsOf(sim, p)), Is.EqualTo((Id, (float?)Leaving.Start.X, (float?)Leaving.Start.Y, 1)));
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.On, Is.False, "the choice ends with the crossing");

            sim = AtHole("swallow", true, 2, out p);
            Assert.That((Cross(sim, p, JumpFeature.Confirm)?.System, CellsOf(sim, p)), Is.EqualTo(("drain", 2)));
        }

        [TestCase(false, 2)]
        [TestCase(true, 0)]
        public void WithoutTheMapOrACellThereIsNoWayOnOnlyBack(bool map, int cells)
        {
            var sim = AtHole("swallow", map, cells, out var p);
            Assert.That(JumpFeature.Of(sim).LeadsOn(sim.World, p), Is.EqualTo(map));
            Assert.That(Cross(sim, p, JumpFeature.ConfirmOn), Is.Null);
            sim = AtHole("swallow", map, cells, out p);
            Assert.That(Cross(sim, p, JumpFeature.Confirm)?.System, Is.EqualTo("drain"));
        }

        [Test]
        public void TheLeavingLeadsBackToTheSwallowWithoutACell()
        {
            var sim = AtHole(Id, true, 0, out var p);
            Assert.That(JumpFeature.Of(sim).LeadsOn(sim.World, p), Is.False, "the Seal Key's way is not built");
            Assert.That(Cross(sim, p, JumpFeature.Confirm)?.System, Is.EqualTo("swallow"));
        }

        [Test]
        public void ItIsADarkHoleInTheDeepVoidWithoutAStation()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = Leaving;
            Assert.That((s.Name, s.Zone, s.Stationless, Travel.Rule(Data, Id)), Is.EqualTo(("The Leaving", "void", true, "dark")));
            Assert.That(s.Backdrop.Single(b => b.Model == "hole_black").Size, Is.EqualTo(s.Hole.Radius * 2f), "the picture is as wide as the hole");
            Assert.That(Data.Get(OreField.Topic()).Single(o => o.System == Id).Ores, Is.EqualTo(new[] { "pyrax", "voidglass" }));
        }

        [Test]
        public void TheOolmDriftUnseenAndLeaveWhoArrivesInPeace()
        {
            var s = Leaving;
            var t = CombatTuning.Of(Data);
            foreach (var h in s.Homes)
            {
                Assert.That((h.At - s.Start).Length, Is.GreaterThan(t.SensorRange / Ships.PixelsPerCell + h.Radius), h.Id + " does not see you arrive");
                foreach (var o in s.Homes.Where(o => o != h)) Assert.That((h.At - o.At).Length, Is.GreaterThan(t.PackReach / Ships.PixelsPerCell + h.Radius + o.Radius), "two packs, not one");
            }
            var sim = NewGame.Create(1, Data, out var p, new SaveData { System = Id, Home = "narrows", X = s.Start.X, Y = s.Start.Y, Level = 40 }, 0);
            sim.Step(3);
            var oolm = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId.StartsWith("oolm", System.StringComparison.Ordinal)).ToArray();
            Assert.That(oolm, Has.Length.EqualTo(s.Cast.Count(c => c.Kind == CastKind.Crew)).And.Length.GreaterThan(30));
            var fighters = sim.World.Find<Fighter>();
            for (var i = 0; i < 60 * Simulation.TickRate; i++)
            {
                sim.Step();
                if (i % 30 == 0) Assert.That(oolm.Any(id => fighters.Has(id) && (fighters.Get(id).Angry || fighters.Get(id).Alert > 0)), Is.False, "after " + i + " ticks");
            }
            foreach (var id in oolm.Where(id => fighters.Has(id))) Assert.That(Cloaked.Is(sim.World, id), Is.True, "nobody sees it");
        }
    }
}
