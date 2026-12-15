using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>Nobody of the system is behind its rim (decisions 2026-12-15): an angry pilot that follows the player stops at the circle when the player flies out past it.</summary>
    public class SolChaseTests
    {
        [Test]
        public void AnAngryPilotThatChasesThePlayerOutStopsAtTheRim()
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player);
            sim.Step(2);
            var circle = sim.World.Find<Place>().Get(player);
            var pilots = sim.World.Find<Pilot>();
            int chaser = 0;
            for (int id = 1; id < sim.World.NextId && chaser == 0; id++)
                if (pilots.Has(id) && sim.World.Npcs.Has(id) && !sim.World.Npcs.Get(id).Friendly) chaser = id;
            Assert.That(chaser, Is.GreaterThan(0), "a crew ship of the Mining Operation");
            ref var npc = ref sim.World.Npcs.Get(chaser);
            npc.Follow = player; npc.Keep = 8f;   // what Combat sets when it is hit
            sim.Send(new Command(Commands.MoveTo, player, circle.Middle + new Vec2(circle.Radius * 1.4f, 0)));
            float most = 0f, nearest = float.MinValue, far = 0f;
            for (int t = 0; t < 160 * 30; t++)
            {
                if (t % 20 == 0) sim.Send(new Command("debug.heal", player));   // the storm beyond the rim would end the flight: the chase is what is tested
                sim.Step();
                var away = (sim.World.Bodies.Get(chaser).Pos - circle.Middle).Length;
                most = System.Math.Max(most, away);
                far = System.Math.Max(far, (sim.World.Bodies.Get(player).Pos - circle.Middle).Length);
                if (far > circle.Radius * 1.3f) nearest = System.Math.Max(nearest, (sim.World.Bodies.Get(chaser).Pos - circle.Middle).Length - circle.Radius);
            }
            Assert.That(far, Is.GreaterThan(circle.Radius * 1.3f), "the player flew well past the rim");
            Assert.That(most, Is.LessThanOrEqualTo(circle.Radius + 0.01f), "the chaser never went past the circle");
            Assert.That(nearest, Is.GreaterThan(-15f), "and it did follow all the way to the rim (it keeps its distance from the one it follows)");
        }
    }
}
