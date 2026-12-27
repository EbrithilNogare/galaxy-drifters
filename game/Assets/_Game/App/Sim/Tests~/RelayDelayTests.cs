using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The relay on the real data (data/contracts.json ores "relay"): every system has a delay, each galaxy is slower than the one before, and no delay contradicts Earth's words.</summary>
    public class RelayDelayTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly ContractTuning Tuning = ContractTuning.Of(Data);

        static float Of(string mission) => MissionsFeature.Relay(Tuning, MissionsFeature.Leads(Data.Get(MainMission.Topic()).Single(m => m.Id == mission)));

        [Test]
        public void EverySystemHasADelayAndEachGalaxyIsSlowerThanTheLast()
        {
            foreach (var s in Data.Get(StarSystem.Topic())) Assert.That(Tuning.OresOf(s.Id), Is.Not.Null, $"{s.Id}: the exchange does not know how long the relay takes");
            foreach (var m in Data.Get(MainMission.Topic())) if (MissionsFeature.Leads(m) != null) Assert.That(Tuning.OresOf(MissionsFeature.Leads(m)), Is.Not.Null, m.Id);
            float slowest = 0f;
            foreach (var g in new[] { "milky", "ember", "shroud" })
            {
                var there = Data.Get(StarSystem.Topic()).Where(s => Travel.Galaxy(Data, s.Id) == g).Select(s => MissionsFeature.Relay(Tuning, s.Id)).ToArray();
                Assert.That(there.Min(), Is.GreaterThan(slowest), g);
                slowest = there.Max();
            }
        }

        [Test]
        public void TheDelayFitsEarthsWords()
        {
            Assert.That(MissionsFeature.Delay(Of("night-shift")), Is.EqualTo("0.4 s"));
            Assert.That(Of("out-dark"), Is.InRange(7200f, 86400f), "The relay takes hours now");
            Assert.That(MissionsFeature.Delay(Of("to-keep-the-relay")), Is.EqualTo("2 days"), "Earth is two days behind you now");
        }

        [TestCase(.4f, "0.4 s")]
        [TestCase(25f, "25 s")]
        [TestCase(1500f, "25 min")]
        [TestCase(25200f, "7 h")]
        [TestCase(172800f, "2 days")]
        public void ADelayIsSaidInItsOwnUnit(float seconds, string words) => Assert.That(MissionsFeature.Delay(seconds), Is.EqualTo(words));
    }
}
