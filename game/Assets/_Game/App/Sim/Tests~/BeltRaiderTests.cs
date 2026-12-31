using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The first side mission always has somebody to hunt: the lone Wakeful near Mars, killed before it opens, is back while the pilot sits at Earth Station.</summary>
    public class BeltRaiderTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        [Test]
        public void KilledEarlyHeIsBackWithinFourMinutesWhileTheShipIsAtEarthStation()
        {
            var earth = StarSystem.Find(Data, "sol").Stations[0].At;
            var home = Data.Get(MainMission.Topic()).Single(m => m.Id == "raiders-belt").Goal.At;
            var shape = Ships.Find(Data, "nano").Shape;
            var save = new SaveData { System = "sol", X = earth.X, Y = earth.Y };
            save.Stock.Add(new Stocked("laser", 1, 1));
            save.Setups.Add(new ShipSetup { Ship = "nano", Fitting = new List<Placed> { new Placed("laser", 1, shape.Inner + shape.Engines) } });
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(3);
            int Lone()
            {
                for (var id = 1; id < sim.World.NextId; id++)
                    if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "mili" && !sim.World.Npcs.Get(id).Friendly && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - home).Length < 90f) return id;
                return 0;
            }
            var first = Lone();
            Assert.That(first, Is.Not.Zero);
            for (var i = 0; i < 600 && sim.World.Alive(first); i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(first).Pos + new Vec2(0f, -8f));
                var fighters = sim.World.Find<Fighter>();
                if (fighters.Has(first)) { fighters.Get(first).Shield = 0f; fighters.Get(first).Hp = System.Math.Min(fighters.Get(first).Hp, 1f); sim.Send(new Command(Combat.Fire, first)); }
                sim.Step();
            }
            Assert.That(sim.World.Alive(first), Is.False, "destroyed before the mission is open");
            sim.World.Bodies.Get(player) = Body.At(earth);
            sim.Step(Simulation.Ticks(4 * 60f));
            Assert.That(Lone(), Is.Not.Zero.And.Not.EqualTo(first), "back, 3 minutes later");
        }
    }
}
