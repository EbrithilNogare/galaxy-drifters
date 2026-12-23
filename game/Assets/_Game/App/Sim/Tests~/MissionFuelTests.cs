using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Features.Map.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The fuel the main missions name (data/missions.json "needs": one cell a jump) is the jumps on the Map from the start system: there and back for a mission handed in at Earth, there for a find or a hunt.
    /// Missions knows no map, so the two features meet here.</summary>
    public class MissionFuelTests
    {
        static int Jumps(MapPlan plan, string from, string to)
        {
            var seen = new Dictionary<int, int> { [plan.SystemIndex(from)] = 0 };
            var queue = new Queue<int>(seen.Keys);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var n in plan.Neighbours(at)) if (n >= 0 && seen.TryAdd(n, seen[at] + 1)) queue.Enqueue(n);
            }
            return seen.TryGetValue(plan.SystemIndex(to), out var way) ? way : 0;   // no jump leads there (another galaxy, across a black hole): the way from home is not counted
        }

        [Test]
        public void ThePlacesOfTheMainMissionsAskOneCellForEveryJumpOfTheWay()
        {
            var data = AppSimTests.RepoData();
            var plan = new MapPlan(data);
            var home = StartKit.Of(data).SystemId;
            foreach (var m in data.Get(MainMission.Topic()))
            {
                var place = m.Delivers ? m.Goal.SystemId : m.PlaceSystem;
                if (place == null || place == home) { Assert.That(m.Needs.Fuel, Is.Zero, m.Id); continue; }
                var way = Jumps(plan, home, place);
                Assert.That(m.Needs.Fuel, Is.EqualTo(m.Kind == MainMission.Collect ? 2 * way : way), m.Id);
            }
        }
    }
}
