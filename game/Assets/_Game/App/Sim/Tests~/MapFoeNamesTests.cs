using GD.Features.Map.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Map's plate names every enemy of data/foes.json (data/maptuning.json foeNames): a new foe without a name would not show in a system's DANGER.</summary>
    public class MapFoeNamesTests
    {
        [Test]
        public void EveryFoeOfTheDataHasANameOnTheMapPlate()
        {
            var data = AppSimTests.RepoData();
            var tune = MapTuning.Of(data);
            var named = new System.Collections.Generic.List<string>();
            foreach (var w in tune.FoeNames) named.Add(w.Id);
            foreach (var id in data.Ids("foes")) Assert.That(named, Does.Contain(id), "foes.json \"" + id + "\" is not in maptuning.json foeNames");
            foreach (var id in named) Assert.That(data.Ids("foes"), Does.Contain(id), "foeNames \"" + id + "\" is no foe");
            foreach (var id in tune.OtherPlayers) Assert.That(data.Ids("foes"), Does.Contain(id), "otherPlayers \"" + id + "\" is no foe");
        }

        [TestCase("sol", "1 Wakeful raider", TestName = "SolCountsItsWakefulAndNotItsMiningCrews")]
        [TestCase("narrows", "1 Wakeful hunter, 4 kiters, 5 raiders", TestName = "TheNarrowsCountsItsWakeful")]
        [TestCase("sieve", "3 Wakeful hunters, 6 kiters, 25 raiders", TestName = "TheSieveCountsItsWakeful")]
        public void ThePlateOfASystemCountsItsEnemiesNotTheCrewsThatStandForPlayers(string system, string danger)
        {
            var data = AppSimTests.RepoData();
            var foes = new System.Collections.Generic.List<string>();
            foreach (var c in StarSystem.Find(data, system).AllCast()) if (c.Kind == CastKind.Crew) foes.Add(c.FoeId);   // what Sol's View tells the Map (HudSlots.Foes)
            Assert.That(SystemFacts.Danger(foes, MapTuning.Of(data)), Is.EqualTo(danger));
        }
    }
}
