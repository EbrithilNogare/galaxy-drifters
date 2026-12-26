using System.Collections.Generic;
using System.Linq;
using GD.Features.Map.Sim;
using GD.Features.Mining.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Ore rocks grow from galaxy to galaxy (docs/design/02-resources.md → Minerals): data/orefield.json gives each system its size, data/starmap.json its galaxy.</summary>
    public class OreSizeTests
    {
        [Test]
        public void EverySystemsRocksHaveTheSizeOfItsGalaxy()
        {
            var sizes = new Dictionary<string, float> { ["milky"] = .7f, ["ember"] = .8f, ["shroud"] = .9f, ["halo"] = 1f };
            var data = AppSimTests.RepoData();
            var galaxy = data.Get(StarNode.Topic()).ToDictionary(s => s.Id, s => s.Galaxy);
            foreach (var field in data.Get(OreField.Topic()))
                Assert.That(field.Size, Is.EqualTo(sizes[galaxy[field.System]]), field.Id);
        }
    }
}
