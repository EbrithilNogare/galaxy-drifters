using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>A lost ship is explained (docs/design/04-combat-death.md → Ship loss): who hurt it most, how many shot at it, and with what.</summary>
    public class DownfallTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static int Number(string foe) => Data.Get(Foe.Topic()).Select(f => f.Id).ToList().IndexOf(foe) + 1;

        /// <summary>A ship that stands still among those enemies until it is lost; the event that explains it and the tick's events in order.</summary>
        static (Event why, bool before) Lost(string foe, int count, string ship = "mids", int rocks = 0)
        {
            var kit = new LairKit { Ship = ship, Laser = "laser", Mark = 1, Inner = new (string, int)[0] };
            var at = new Vec2(250f, 250f);
            var sim = kit.Game(Data, 1, at, out var player, "breakers");
            sim.Step(4);
            for (int i = 0; i < count; i++)
            {
                var id = sim.World.Create();
                var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
                sim.World.Bodies.Set(id, Body.At(at + new Vec2(14f, 5f * i)));
                sim.World.Npcs.Set(id, new Npc { Class = f.ClassId, Foe = foe == f.ClassId ? null : foe });
            }
            sim.Step(2);
            for (int i = 0; i < 120 * Simulation.TickRate; i++)
            {
                for (int id = 1; id < sim.World.NextId && i == 0; id++) if (id != player && sim.World.Npcs.Has(id) && (sim.World.Bodies.Get(id).Pos - at).Length < 40f) sim.Emit(new Event(ShipEvents.Alarm, id, player));
                sim.World.Bodies.Get(player) = Body.At(at);
                if (rocks > 0) { sim.World.Find<Fighter>().Get(player).Hp = 1f; }
                sim.Step();
                var all = sim.Events.Items.ToArray().ToList();
                var lost = all.FindIndex(e => e.Type == ShipEvents.Lost);
                if (lost < 0) continue;
                var why = all.FindIndex(e => e.Type == CombatApi.Downfall);
                Assert.That(why, Is.GreaterThanOrEqualTo(0));
                return (all[why], why < lost);
            }
            Assert.Fail("never lost");
            return default;
        }

        [TestCase("mili", 1, Harm.Beam), TestCase("mili", 3, Harm.Beam), TestCase("oolm_warship", 1, Harm.Circle), TestCase("wenna_warship", 1, Harm.Lance)]
        public void ALossTellsWhoDidItAndHow(string foe, int count, Harm how)
        {
            var (why, before) = Lost(foe, count);
            Assert.That(before, "told before the loss, in the same tick");
            Assert.That(((Harm)(int)why.Value, why.Other, (int)why.Point.X), Is.EqualTo((how, Number(foe), count)));
        }
    }
}
