using System.Linq;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>What an hour of hunting is in every system, with the ship the year plan has by then (HUNT lines in the test output; tools/balance.js uses them as its guess of how long an enemy is looked for).</summary>
    public class HuntTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static readonly TestCaseData[] Systems = HuntPilot.Path.Select(p => new TestCaseData(p.System)).ToArray();

        [TestCaseSource(nameof(Systems)), Explicit("measures, about ten seconds a system: dotnet test --filter Name~Measure")]
        public void MeasureHunting(string system)
        {
            var kit = HuntPilot.Path.Single(p => p.System == system).Kit;
            if (System.Environment.GetEnvironmentVariable("HUNT_KIT") != "fight") kit = HuntPilot.Everyday(kit);   // HUNT_KIT=fight: nothing but shields and generators
            var r = new HuntPilot().Hunt(Data, kit, system, 20, 1);
            TestContext.Out.WriteLine($"HUNT {system,-10} {kit.Ship,-5} {r.PerHour(r.Kills),5:0} kills/h {r.PerHour(r.Lode),8:0} Lode/h {r.Fights,4} fights, most {r.Most} at once, {r.MeanLeft * 100,4:0} % left, {r.Gap,5:0} s between; search {r.Searching / r.Seconds * 100:0} % fight {r.Fighting / r.Seconds * 100:0} % rest {r.Resting / r.Seconds * 100:0} % loot {r.Looting / r.Seconds * 100:0} %, {r.Repairs} repairs, {r.Deaths} deaths");
        }
    }
}
