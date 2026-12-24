using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Map.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>A jump in the whole game (docs/design/05-energy-flight.md → Jumps between systems): the arcs come from the star map's neighbours that systems.json lays out, and a finished jump becomes a save that builds the next
    /// system with the ship in its arc that faces back. The Narrows and the Shallows are real (data/systems.json); a neighbour the data lacks is made up from SecondSystemTests' system under its star map name, added in memory, never to data/.</summary>
    public class JumpTravelTests
    {
        static Dictionary<string, string> Files(params string[] ids)
        {
            var files = AppSimTests.RepoFiles();
            foreach (var id in ids)
            {
                if (files["systems"].Contains("\"id\": \"" + id + "\"")) continue;   // already laid out by data/ (the Narrows)
                files["systems"] = SecondSystemTests.Append(files["systems"], SecondSystemTests.Entry.Replace("testbed", id));
                files["orefield"] = SecondSystemTests.Append(files["orefield"], SecondSystemTests.Field.Replace("testbed", id));
                files["rocks"] = SecondSystemTests.Append(files["rocks"], SecondSystemTests.Rock1.Replace("testbed", id));
            }
            return files;
        }

        static DataSet Data(params string[] ids) => DataSet.Load(Files(ids), FeatureList.Topics());

        /// <summary>The direction the map draws the line from one system to another (its y is down; north up), worked out here on its own.</summary>
        static double Line(MapPlan plan, string from, string to)
        {
            var (x0, y0) = plan.Position(plan.SystemIndex(from));
            var (x1, y1) = plan.Position(plan.SystemIndex(to));
            return System.Math.Atan2(y0 - y1, x1 - x0) * 180.0 / System.Math.PI;
        }

        /// <summary>A game in that system with the drive and, if asked, the skill Earth and back.</summary>
        static Simulation Far(DataSet data, SaveData save, out int player, bool skill = true)
        {
            save.JumpDrive = true;
            if (skill && !save.Skills.Learned.Contains("earth-jump")) save.Skills.Learned.Add("earth-jump");
            var sim = NewGame.Create(1, data, out player, save, 0);
            sim.Step(2);
            return sim;
        }

        static Event? Jumped(Simulation sim, int player, int most)
        {
            for (int i = 0; i < most; i++)
            {
                sim.Step(1);
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done && e.Entity == player) return e;
            }
            return null;
        }

        [Test]
        public void TheDebugJumpPutsTheShipAtAnySystemsStartWithoutACell()
        {
            var data = AppSimTests.RepoData();
            var sim = Far(data, new SaveData { System = "narrows" }, out var p);
            var save = Travel.To(data, sim, p, null, "sol", 0);
            Assert.That((save.System, save.X, save.Y), Is.EqualTo(("sol", StarSystem.Find(data, "sol").Start.X, StarSystem.Find(data, "sol").Start.Y)));
            Assert.That(save.Lab.Cells, Is.EqualTo(GameSave.Capture(sim, p, null, 0).Lab.Cells), "no fuel cell spent");
            Assert.That(Travel.To(data, sim, p, null, "nowhere", 0), Is.Null);
        }

        [Test]
        public void EarthAndBackGoesToTheStationAndReturnsToThePlaceItBegan()
        {
            var data = AppSimTests.RepoData();
            var out1 = Far(data, new SaveData { System = "narrows", X = 9f, Y = -7f }, out var p);
            Assert.That(JumpFeature.Of(out1).FarTarget(out1.World, p), Is.EqualTo("sol"));
            SetCells(out1, p, 2);
            var began = out1.World.Bodies.Get(p).Pos;
            out1.Send(new Command(JumpFeature.Earth, p));
            var done = Jumped(out1, p, JumpFeature.Of(out1).ChargeTicks + 5);
            Assert.That(done.HasValue, Is.True, "it charges anywhere, with no arc");
            var save = Save.Read(Save.Write(Travel.After(data, out1, p, null, done.Value, 0), GameSave.Rules(data)), GameSave.Rules(data));
            Assert.That((save.System, save.Back, save.BackX, save.BackY), Is.EqualTo(("sol", "narrows", began.X, began.Y)), "the way back is saved");
            var home = Far(data, save, out p);
            var station = SolFeature.Home(data).Stations[0].At;
            Assert.That((home.World.Bodies.Get(p).Pos - station).Length, Is.LessThan(3f), "over Earth's station");
            Assert.That(JumpFeature.Of(home).FarTarget(home.World, p), Is.EqualTo("narrows"));
            home.Send(new Command(JumpFeature.Earth, p));
            done = Jumped(home, p, JumpFeature.Of(home).ChargeTicks + 5);
            Assert.That(done.HasValue, Is.True);
            save = Travel.After(data, home, p, save, done.Value, 0);
            Assert.That((save.System, save.X, save.Y, save.Back), Is.EqualTo(("narrows", began.X, began.Y, "")), "there and back once");
        }

        /// <summary>A charge to Earth that runs, in that system.</summary>
        static Simulation Charging(string system, out int p)
        {
            var sim = Far(AppSimTests.RepoData(), new SaveData { System = system }, out p);
            SetCells(sim, p, 2);
            sim.Send(new Command(JumpFeature.Earth, p)); sim.Step(5);
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.Far, Is.True);
            return sim;
        }

        [Test]
        public void TakingTheSkillBackStopsTheChargeAndCostsNoCell()
        {
            var sim = Charging("narrows", out var p);
            sim.World.Perks.Set(p, new Perks { Percent = new int[Perks.Ids().Length] });
            sim.Step(1);
            Assert.That((JumpFeature.StateOf(sim.World, p).Value.Charging, sim.World.Find<Cells>().Get(p).Count), Is.EqualTo((false, 2)));
        }

        [Test]
        public void TheHoleAsksOnlyWhenTheChargeToEarthIsOver()
        {
            var sim = Far(AppSimTests.RepoData(), new SaveData { System = "drain" }, out var p);
            SetCells(sim, p, 2);
            var jumps = JumpFeature.Of(sim);
            sim.World.Find<JumpDrive>().Get(p).Crosses = true;
            var at = jumps.Hole.Middle + new Vec2(jumps.Hole.Radius * (1f + jumps.Tuning.WarnFactor) / 2f, 0f);
            sim.World.Bodies.Set(p, Body.At(at));
            sim.Step(1);
            JumpDrive Now() => JumpFeature.StateOf(sim.World, p).Value;
            Assert.That(Now().Asking, Is.True);
            sim.Send(new Command(JumpFeature.Earth, p)); sim.Step(3);
            Assert.That((Now().Far, Now().Asking), Is.EqualTo((true, false)), "the panel shows the charge and its Stop");
            sim.Send(new Command(JumpFeature.Charge, p)); sim.Step(2);
            Assert.That((Now().Charging, Now().Asking), Is.EqualTo((false, true)), "then it asks again");
        }

        static void SetCells(Simulation sim, int player, int count) => sim.World.Find<Cells>().Get(player).Count = count;

        [Test]
        public void EarthAndBackNeedsTheSkillACellAndQuiet()
        {
            var data = AppSimTests.RepoData();
            var none = Far(data, new SaveData { System = "narrows" }, out var p, false);
            Assert.That(JumpFeature.Of(none).FarTarget(none.World, p), Is.Null);
            none.Send(new Command(JumpFeature.Earth, p)); none.Step(1);
            Assert.That(JumpFeature.StateOf(none.World, p).Value.Charging, Is.False);
            var sim = Far(data, new SaveData { System = "narrows" }, out p);
            sim.Send(new Command(JumpFeature.Earth, p)); sim.Step(1);
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.Notice, Is.EqualTo(JumpFeature.NoCell));
            SetCells(sim, p, 1);
            sim.Send(new Command(JumpFeature.Earth, p)); sim.Step(5);
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.Far, Is.True);
            sim.Send(new Command(JumpFeature.Charge, p)); sim.Step(1);
            var d = JumpFeature.StateOf(sim.World, p).Value;
            Assert.That((d.Charging, d.Far, d.Notice), Is.EqualTo((false, false, JumpFeature.Stopped)), "the panel's Stop");
            var atHome = Far(data, new SaveData(), out p);
            Assert.That(JumpFeature.Of(atHome).FarTarget(atHome.World, p), Is.Null, "at Earth with nowhere to go back to");
        }

        [Test]
        public void SolHasAnArcForEachNeighbourTheDataLaysOutFacingWhereTheMapDrawsIt()
        {
            Assert.That(Travel.Gates(AppSimTests.RepoData(), "sol").Select(g => g.Target), Is.EqualTo(new[] { "narrows", "shallows" }), "both neighbours are built: Sol has both arcs");
            Assert.That(Travel.Uncharted(AppSimTests.RepoData(), "sol"), Is.Empty);
            var data = Data();
            var plan = new MapPlan(data);
            var both = Travel.Gates(data, "sol");
            Assert.That(both.Select(g => (g.Target, g.Name)), Is.EqualTo(new[] { ("narrows", "The Narrows"), ("shallows", "The Shallows") }));
            Assert.That(both.Select(g => (double)g.Degrees), Is.EqualTo(new[] { 25.0, 164.0 }).Within(1.0), "where the map draws them: the Narrows up and right of Sol, the Shallows to its left");
            foreach (var g in both) Assert.That(JumpFeature.Between(g.Degrees, Line(plan, "sol", g.Target)), Is.EqualTo(0).Within(1e-3), g.Target);
            Assert.That(Travel.Gates(data, "shallows").Select(g => g.Target), Is.EqualTo(new[] { "sol" }), "the end of the arm");
            var back = Travel.Gates(Data(), "narrows");
            Assert.That(back.Select(g => g.Target), Is.EquivalentTo(new[] { "sol", "fence" }), "the Fence is built too: the Narrows leads on to it");
            Assert.That(JumpFeature.Between(back.Single(g => g.Target == "sol").Degrees, both[0].Degrees + 180.0), Is.EqualTo(0).Within(1e-3), "the arc back is the same line the other way");
            Assert.That(Travel.Gates(Data(), "nowhere"), Is.Empty);
        }

        /// <summary>Where two neighbours are drawn closer than an arc is wide, their arcs share part of the ring (the first gate wins there). Only the Shroud has such systems today (its irregular map is shaken); no rule for them yet:
        /// reported to the orchestrator (2026-12-19). Any other overlap, or a change of these, fails here.</summary>
        static readonly string[] KnownOverlaps =
        {
            "shroud/leaving: scar and tessar 56° apart", "shroud/leaving: scar and lohun 46° apart", "shroud/leaving: setik and hollow 58° apart", "shroud/scar: tessar and leaving 50° apart", "shroud/scar: leaving and lohun 42° apart",
            "shroud/lohun: leaving and uloh 52° apart", "shroud/hollow: leaving and setik 56° apart", "shroud/hollow: leaving and uloh 44° apart", "shroud/tessar: setik and leaving 50° apart",
        };

        [Test]
        public void TheArcsOfOneSystemNeverOverlapOutsideTheShroud()
        {
            var data = AppSimTests.RepoData();
            var plan = new MapPlan(data);
            var arc = JumpTuning.Of(data).ArcDegrees;
            var overlaps = new List<string>();
            for (int i = 0; i < plan.Systems.Length; i++)
            {
                var lines = plan.Neighbours(i).Where(n => n >= 0).Select(n => (id: plan.Systems[n].Id, deg: Travel.Drawn(plan, i, n))).ToList();
                for (int a = 0; a < lines.Count; a++)
                    for (int b = a + 1; b < lines.Count; b++)
                    {
                        var apart = System.Math.Abs(JumpFeature.Between(lines[a].deg, lines[b].deg));
                        if (apart < arc) overlaps.Add($"{plan.Systems[i].Galaxy}/{plan.Systems[i].Id}: {lines[a].id} and {lines[b].id} {apart:0}° apart");
                    }
            }
            Assert.That(overlaps, Is.EqualTo(KnownOverlaps), "two arcs of one system share the ring: the Milky Way, Ember Reach and the Halo have none");
        }

        [Test]
        public void AJumpFromSolArrivesInTheNarrowsAtTheArcFacingBackWithTheCargoAndOneCellLess()
        {
            var data = Data();
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(3);
            var sol = StarSystem.Find(data, "sol");
            var way = JumpFeature.Of(sim).Gates[0].Degrees;   // the Narrows, as the map draws it from Sol
            var start = sol.Middle + JumpFeature.Direction(way) * (0.9f * Chart.Radius(data, sol));
            sim.World.Bodies.Set(player, Body.At(start));
            sim.Send(new Command(JumpFeature.DebugGrant, player));
            sim.Send(new Command("debug.cargo", player));   // the Debug menu's Fill cargo (Mining)
            sim.World.Find<Cells>().Get(player).Count = 2;   // a new game has gas for one cell, none made: two bought (Trade adds to the store the same way)
            sim.Step(2);
            var cargo = sim.World.Find<Hold>().Get(player).Items.Total;
            var cells = sim.World.Find<Cells>().Get(player).Count;
            Assert.That(cargo, Is.GreaterThan(0), "a full hold");
            Assert.That(cells, Is.GreaterThan(0), "two cells in the store");

            sim.Send(new Command(JumpFeature.Charge, player));
            Event done = default;
            for (int i = 0; i < 400 && done.Type == null; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) done = e;
            }
            Assert.That(done.Type, Is.EqualTo(JumpFeature.Done), "about ten seconds of charge");

            var save = Travel.After(data, sim, player, null, done, 0);
            var narrows = StarSystem.Find(data, "narrows");
            var arrival = narrows.Middle + JumpFeature.Direction(way + 180.0) * (0.9f * Chart.Radius(data, narrows));
            Assert.That((save.System, save.X, save.Y), Is.EqualTo(("narrows", arrival.X, arrival.Y)));
            Assert.That(save.Head, Is.EqualTo(Heading.Of(done.Point)).Within(1e-4f), "the nose stays the way of the jump");
            var there = NewGame.Create(1, data, out var arrived, Save.Read(Save.Write(save, GameSave.Rules(data)), GameSave.Rules(data)), 0);
            there.Step(2);
            Assert.That(GameSave.Capture(there, arrived, null, 0).Head, Is.EqualTo(save.Head).Within(1e-4f), "after the load, and saved again");
            Assert.That(save.Achievements.Counts.Single(c => c.Id == "jumps").N, Is.EqualTo(1), "data/achcounts.json counts the jump");
            var text = Save.Write(save, GameSave.Rules(data));

            var next = NewGame.Create(1, data, out var p2, Save.Read(text, GameSave.Rules(data)), 0);
            next.Step(2);
            Assert.That(SolFeature.Of(next).Id, Is.EqualTo("narrows"), "the next system is built, not Sol");
            Assert.That((next.World.Bodies.Get(p2).Pos - arrival).Length, Is.LessThan(0.5f), "in its arc that faces back, at 0.9 of its radius");
            Assert.That(JumpFeature.Of(next).GateOf(next.World, p2), Is.EqualTo(System.Array.FindIndex(JumpFeature.Of(next).Gates, g => g.Target == "sol")), "standing in the arc back to Sol");
            Assert.That(next.World.Find<Hold>().Get(p2).Items.Total, Is.EqualTo(cargo), "cargo stays");
            Assert.That(next.World.Find<Cells>().Get(p2).Count, Is.EqualTo(cells - 1), "one cell a jump");
            Assert.That(JumpFeature.StateOf(next.World, p2).Value.Owned, Is.True, "the drive is the pilot's");
        }

        [Test]
        public void ARealFoeFiringAtTheChargingShipCancelsTheJumpWithinOneBeamCycle()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(60);
            var crew = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Class == "midt" && sim.World.Bodies.Has(id));
            var place = sim.World.Find<Place>().Get(player);
            JumpFeature.Of(sim).Chart(new[] { new JumpGate("sol", "Sol", 300) });   // an arc to stand in (Sol has none in the data)
            var at = place.Middle + JumpFeature.Direction(300) * (0.9f * place.Radius);
            sim.World.Bodies.Get(player) = Body.At(at);
            sim.World.Bodies.Get(crew) = Body.At(at + new Vec2(4f, 0f));
            sim.World.Find<Cells>().Get(player).Count = 2;
            sim.Send(new Command(JumpFeature.DebugGrant, player));
            sim.Step(1);
            sim.Send(new Command(JumpFeature.Charge, player));
            sim.Step(1);
            Assert.That(JumpFeature.StateOf(sim.World, player).Value.Charging, Is.True);

            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, crew));   // the player fires first: the Mining crew (Frontier) fights back
            Assert.That(JumpTuning.Of(data).ShotEvents, Does.Contain(GD.Features.Combat.Sim.Combat.Shot), "jump.json names Combat's beam event");
            var fighters = sim.World.Find<GD.Features.Combat.Sim.Fighter>();
            var tuning = GD.Features.Combat.Sim.CombatTuning.Of(data);
            var cycle = (int)(tuning.BeamOn * Simulation.TickRate + 0.5f) + (int)(tuning.BeamOff * Simulation.TickRate + 0.5f);
            int angryAt = -1, cancelAt = -1;
            bool shotAtPlayer = false, ownShot = false;
            for (int i = 0; i < 120 + cycle && cancelAt < 0; i++)
            {
                sim.Step(1);
                if (angryAt < 0 && fighters.Get(crew).Angry) angryAt = i;
                foreach (var e in sim.Events.Items)
                {
                    if (e.Type == GD.Features.Combat.Sim.Combat.Shot && e.Entity == player) ownShot = true;
                    if (e.Type == GD.Features.Combat.Sim.Combat.Shot && e.Entity == crew && e.Other == player) shotAtPlayer = true;
                    if (e.Type == JumpFeature.Refused && e.Entity == player) { cancelAt = i; Assert.That(shotAtPlayer, Is.True, "cancelled by the crew's beam on the ship"); }
                }
            }
            Assert.That((ownShot, angryAt >= 0), Is.EqualTo((true, true)), "the player fired and the crew got angry");
            var drive = JumpFeature.StateOf(sim.World, player).Value;
            Assert.That((drive.Charging, drive.Notice), Is.EqualTo((false, JumpFeature.WasHit)), "the foe's beam on the ship (jump.json shotEvents: laser.shot) cancels the charge; the player's own beam does not");
            Assert.That(cancelAt - angryAt, Is.InRange(0, cycle), $"within one beam cycle ({cycle} ticks) of the crew turning on the ship");
        }
    }
}
