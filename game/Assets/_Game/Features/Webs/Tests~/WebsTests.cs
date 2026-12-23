using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Webs.Sim;
using NUnit.Framework;

namespace GD.Features.Webs.Tests
{
    /// <summary>A web alone (data/webs.json): it takes speed over its limit off a ship inside, not from its own, not outside; the data refuses what makes no sense.</summary>
    public class WebsTests
    {
        const string One = @"{ ""id"": ""t"", ""system"": ""t"", ""x"": 100, ""y"": 0, ""radius"": 20, ""slow"": 0.25, ""grip"": 8, ""color"": ""#d8b0f0"", ""seed"": 1, ""free"": [""friend""] }";

        static DataSet With(string web)
        {
            var files = AppSimTests.RepoFiles();
            files["webs"] = "[" + web + "]";
            return DataSet.Load(files, App.Sim.FeatureList.Topics());
        }

        static float SpeedAfter(string system, Vec2 at, string foe, int ticks = 30)
        {
            var data = With(One);
            var sim = new Simulation(1, WebsFeature.Systems(data, system));
            var id = sim.World.Create();
            sim.World.Npcs.Set(id, new Npc { Class = "micro", Foe = foe });
            for (int i = 0; i < ticks; i++) { sim.World.Bodies.Set(id, new Body { Pos = at, Vel = i == 0 ? new Vec2(50f, 0f) : sim.World.Bodies.Get(id).Vel }); sim.Step(); }
            return sim.World.Bodies.Get(id).Vel.Length;
        }

        [Test]
        public void ItHoldsAShipInsideDownToItsShareOfTheTopSpeed()
        {
            var top = new ShipSpeeds(With(One)).Cells("micro");
            Assert.That(SpeedAfter("t", new Vec2(110, 0), "stranger", 90), Is.EqualTo(top * .25f).Within(.2f));
        }

        [Test]
        public void ItLeavesItsOwnShipsAndEverythingOutsideAlone()
        {
            Assert.That(SpeedAfter("t", new Vec2(110, 0), "friend"), Is.EqualTo(50f));
            Assert.That(SpeedAfter("t", new Vec2(121, 0), "stranger"), Is.EqualTo(50f));
            Assert.That(SpeedAfter("other", new Vec2(110, 0), "stranger"), Is.EqualTo(50f));
        }

        [TestCase("\"slow\": 0.25", "\"slow\": 0")]
        [TestCase("\"radius\": 20", "\"radius\": 1")]
        [TestCase("#d8b0f0", "lilac")]
        public void WrongDataIsRefused(string good, string bad) => Assert.Throws<DataException>(() => With(One.Replace(good, bad)));
    }
}
