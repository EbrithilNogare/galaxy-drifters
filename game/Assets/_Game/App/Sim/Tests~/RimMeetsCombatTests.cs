using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Rim.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Where the rim and Combat meet through Core's <see cref="ShipEvents.Struck"/>, in the whole game (the features' own tests never use each other): the asteroids beyond the rim go through the shield and then the hull of the
    /// fitted Nano and the Max Transporter (the same share of their points: hull plus fitted shield), the ship is lost like in a fight, and nothing else (pilots, traffic, ore rocks) is ever outside the circle.</summary>
    public class RimMeetsCombatTests
    {
        /// <summary>A new game with the Nano of the start kit, or (with <paramref name="ship"/>) a save that flies that class with a standard engine in every engine slot and nothing else (speed comes only from engines).</summary>
        static Simulation Game(out int player, string ship = null)
        {
            SaveData save = null;
            if (ship != null)
            {
                save = new SaveData { Flying = ship };
                save.Ships.Clear();
                save.Ships.Add(new OwnedShip { Id = "nano", Hp = 100 });
                if (ship != "nano") save.Ships.Add(new OwnedShip { Id = ship, Hp = AppSimTests.RepoData().Get(Ships.Topic()).First(c => c.Id == ship).Hull });
            }
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player, save, 0);
            sim.Step(3);
            if (ship != null && ship != "nano")
            {
                var shape = AppSimTests.RepoData().Get(Ships.Topic()).First(c => c.Id == ship).Shape;
                Locker.Of(sim.World, player).Items.Add("thruster", 1, shape.Engines);
                for (var e = 0; e < shape.Engines; e++) sim.Send(new Command("fit.place:thruster:1", player, new Vec2(shape.Inner + e, 0)));
                sim.Step(2);
            }
            return sim;
        }

        static Place Circle(Simulation sim, int player) => sim.World.Find<Place>().Get(player);

        static float Points(Simulation sim, int player) { var f = sim.World.Find<Fighter>().Get(player); return f.Hp + f.Shield; }

        /// <summary>Flies the ship to the point <paramref name="cells"/> past the rim, east of the star, and then (after <paramref name="stay"/> seconds out there, or at once when 0) back to the star.
        /// Returns the lowest hp + shield on the way (of <c>total</c>), the seconds spent outside and whether the ship was lost.</summary>
        static (float lowest, float total, float seconds, bool lost) Trip(string ship, float cells, float stay)
        {
            var sim = Game(out var player, ship == "nano" ? null : ship);   // the Nano is the start kit (shield, thruster), the others fly with engines only
            var c = Circle(sim, player);
            sim.World.Bodies.Set(player, Body.At(c.Middle + new Vec2(c.Radius - 3f, 0)));
            sim.Send(new Command(Commands.MoveTo, player, c.Middle + new Vec2(c.Radius + cells, 0)));
            var total = Points(sim, player);
            float lowest = total; int out_ = 0, outAt = 0; bool lost = false, back = false;
            for (int t = 0; t < 240 * 30 && !lost; t++)
            {
                sim.Step();
                var d = (sim.World.Bodies.Get(player).Pos - c.Middle).Length;
                if (d > c.Radius) out_++;
                if (!back && d >= c.Radius + cells - 1f) { if (outAt == 0) outAt = t; if (t - outAt >= stay * 30) { back = true; sim.Send(new Command(Commands.MoveTo, player, c.Middle)); } }
                lowest = System.Math.Min(lowest, Points(sim, player));
                foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Lost) lost = true;
                if (back && d < c.Radius - 10f && t > outAt + 60) break;
            }
            return (lowest, total, out_ / 30f, lost);
        }

        /// <summary>The storm by distance (decisions 2026-12-19: cells beyond the rim, no timer; the system is 975 cells of radius, but nothing here depends on that): what a trip costs a ship, in a table of cells out and seconds there.</summary>
        [Test]
        public void TheDamageByDistanceOfANanoAndAMaxTransporter()
        {
            var rows = new List<string>();
            var results = new Dictionary<(string, float, float), (float lowest, float total, float seconds, bool lost)>();
            foreach (var ship in new[] { "nano", "maxt" })
                foreach (var (cells, stay) in new[] { (2f, 0f), (10f, 0f), (20f, 0f), (50f, 0f), (10f, 5f), (10f, 20f), (10f, 35f), (2f, 20f), (2f, 60f) })
                {
                    var r = results[(ship, cells, stay)] = Trip(ship, cells, stay);
                    rows.Add($"{ship,-4} {cells,3:0} cells out, back after {stay,3:0} s there: {r.seconds,5:0.0} s outside, lost {100f * (r.total - r.lowest) / r.total,5:0.0} % of {r.total:0} points, {(r.lost ? "LOST" : "survives")}");
                }
            TestContext.Out.WriteLine(string.Join("\n", rows));
            float Share((string, float, float) key) => (results[key].total - results[key].lowest) / results[key].total;
            Assert.That(Share(("nano", 2f, 0f)), Is.LessThan(0.06f), "a Nano that touches the rim and turns loses almost nothing");
            Assert.That(Share(("nano", 20f, 0f)), Is.InRange(0.12f, 0.22f), "the fitted Nano: back at once from 20 cells out costs about 15 to 20 % of its points");
            Assert.That(Share(("maxt", 20f, 0f)), Is.InRange(0.25f, 0.55f), "the Max Transporter (4 cells a second with six engines, nothing else fitted): the same share a second, but it is out longer");
            foreach (var ship in new[] { "nano", "maxt" })
            {
                Assert.That(results[(ship, 10f, 0f)].lost, Is.False, ship + ": 10 cells out and straight back survives");
                Assert.That(results[(ship, 20f, 0f)].lost, Is.False, ship + ": 20 cells out and straight back: hurt, not lost");
                Assert.That(results[(ship, 10f, 5f)].lost, Is.False, ship + ": five seconds there as well: hurt, not lost");
                Assert.That(results[(ship, 10f, 20f)].lost, Is.False, ship + ": 20 s just outside: hurt, not lost");
                Assert.That(results[(ship, 10f, 35f)].lost, Is.True, ship + ": 35 s just outside: lost");
                Assert.That(results[(ship, 50f, 0f)].lost, Is.True, ship + ": 50 cells out: lost, whenever it turns back");
            }
            Assert.That(Share(("nano", 2f, 20f)), Is.LessThan(Share(("nano", 10f, 20f))), "the same 20 s, further out: more damage");
            Assert.That(results[("maxt", 2f, 60f)].lost, Is.True, "a minute even at 2 cells: a big ship with engines only is lost");
            Assert.That(Share(("nano", 2f, 60f)), Is.LessThan(0.5f), "while the Nano's shield regenerates about as fast as the storm hits at 2 cells");
        }

        [Test]
        public void TheShieldTakesTheRocksFirstThenTheHullAndALostShipWakesAtTheStation()
        {
            var sim = Game(out var player);
            var c = Circle(sim, player);
            var fighters = sim.World.Find<Fighter>();
            var full = fighters.Get(player);
            sim.World.Bodies.Set(player, Body.At(c.Middle + new Vec2(c.Radius * 1.3f, 0)));
            bool hullHurt = false, shieldGoneFirst = true, lost = false;
            for (int t = 0; t < 60 * 30 && !lost; t++)
            {
                sim.Step();
                var f = fighters.Get(player);
                if (f.Hp < full.Hp && !hullHurt) { hullHurt = true; shieldGoneFirst = f.Shield < full.ShieldMax * 0.3f; }
                foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Lost && e.Entity == player) lost = true;
            }
            Assert.That(lost, Is.True, "30 % out for a minute: lost");
            Assert.That(hullHurt && shieldGoneFirst, Is.True, "the hull is hurt only when the shield is nearly gone");
            sim.Step(60);
            Assert.That((sim.World.Bodies.Get(player).Pos - c.Middle).Length, Is.LessThan(c.Radius), "it wakes inside, at the station");
            Assert.That(sim.World.Find<Storm>().Get(player).Beyond, Is.EqualTo(0f));
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("nano"), "the free ship");
        }

        [Test]
        public void NoShipOfTheSystemLeavesTheCircleButTheNanoMay()
        {
            var sim = Game(out var player);
            var c = Circle(sim, player);
            sim.Send(new Command(Commands.MoveTo, player, c.Middle + new Vec2(c.Radius * 1.05f, 0)));
            float outermost = 0f, nanoMax = 0f;
            for (int t = 0; t < 400 * 30; t++)
            {
                sim.Step();
                if (t % 30 != 0) continue;
                for (int id = 1; id < sim.World.NextId; id++)
                {
                    if (!sim.World.Bodies.Has(id) || !sim.World.Alive(id)) continue;
                    var d = (sim.World.Bodies.Get(id).Pos - c.Middle).Length;
                    if (id == player) nanoMax = System.Math.Max(nanoMax, d); else outermost = System.Math.Max(outermost, d);
                }
                if (sim.World.Find<Fighter>().Get(player).Hp <= 0) break;
            }
            Assert.That(outermost, Is.LessThan(c.Radius), "pilots, traffic, ore rocks, the station: all inside");
            Assert.That(nanoMax, Is.GreaterThan(c.Radius), "the player flew through the rim");
        }
    }
}
