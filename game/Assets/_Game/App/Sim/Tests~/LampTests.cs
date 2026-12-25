using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>data/lights.json: the lamp kinds the models' light_&lt;kind&gt;_&lt;n&gt; anchors use and the one intensity rule (intensity = power × range², range in world units).</summary>
    public class LampTests
    {
        [Test]
        public void TheRepoLampsHaveEveryKindTheModelsUse()
        {
            var lamps = LampTuning.Of(AppSimTests.RepoData());
            foreach (var kind in new[] { "warm", "cool", "lab", "red", "teal", "lamp", "gas", "hall" })   // art/shipkit.py, art/lab.py, art/places.py
                Assert.That(lamps.Of(kind), Is.Not.Null, kind);
            Assert.That(lamps.Of("nothing"), Is.Null);
            Assert.That(lamps.CellMetres, Is.EqualTo(7.27f).Within(1e-4f), "design/gdd-data.js art.scale.cell");
        }

        [Test]
        public void TheRuleKeepsALampAsBrightAtAShareOfItsRange()
        {
            var lamps = LampTuning.Of(AppSimTests.RepoData());
            var warm = lamps.Of("warm");
            var range = lamps.Range(warm, 2f);
            Assert.That(range, Is.EqualTo(warm.Metres / lamps.CellMetres * 2f).Within(1e-5f));
            Assert.That(lamps.Intensity(range) / (range * range), Is.EqualTo(lamps.Intensity(1f)).Within(1e-5f));
        }

        [Test]
        public void ATwiceNamedKindOrABadColourIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            var text = files["lights"];
            Assert.That(text, Does.Contain("\"kind\": \"cool\""), "the test changes this field of data/lights.json");
            files["lights"] = text.Replace("\"kind\": \"cool\"", "\"kind\": \"warm\"");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()));
            files["lights"] = text.Replace("\"#d9e4f1\"", "\"blue\"");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()));
            files["lights"] = text.Replace("\"kind\": \"cool\"", "\"kind\": \"cool_2\"");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()));
        }
    }
}
