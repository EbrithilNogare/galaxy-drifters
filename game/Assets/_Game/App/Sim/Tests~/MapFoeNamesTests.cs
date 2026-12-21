using GD.Features.Map.Sim;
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
        }
    }
}
