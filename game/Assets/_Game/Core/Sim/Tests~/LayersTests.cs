using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class LayersTests
    {
        const string Layers = "[{\"id\":\"play\",\"name\":\"Play plane\",\"parallax\":1,\"holds\":\"Ships\"}," +
            "{\"id\":\"motes\",\"name\":\"Near motes\",\"parallax\":0.7,\"holds\":\"Specks\",\"perScreen\":36,\"size\":1,\"color\":\"#8fa3c2\",\"light\":0.45}]";

        static List<string> Check(string json) => DataSet.Check(new Dictionary<string, string> { ["layers"] = json }, new Topic[] { SpaceLayer.Topic() });

        [Test]
        public void SpecksAreOptionalAndRead()
        {
            Assert.That(Check(Layers), Is.Empty);
            var data = DataSet.Load(new Dictionary<string, string> { ["layers"] = Layers }, new Topic[] { SpaceLayer.Topic() });
            Assert.That(SpaceLayer.Find(data, "play").PerScreen, Is.Zero, "no specks");
            var motes = SpaceLayer.Find(data, "motes");
            Assert.That((motes.Parallax, motes.PerScreen, motes.Size, motes.Color, motes.Light), Is.EqualTo((0.7f, 36, 1, "#8fa3c2", 0.45f)));
        }

        [TestCase("\"parallax\":0.7", "\"parallax\":1.5", "parallax: is 1.5")]
        [TestCase("\"perScreen\":36", "\"perScreen\":0", "perScreen: is 0")]
        [TestCase("\"size\":1", "\"size\":9", "size: is 9")]
        [TestCase("\"color\":\"#8fa3c2\"", "\"color\":\"#8fa3cz\"", "color: is \"#8fa3cz\"")]
        [TestCase("\"light\":0.45", "\"light\":0", "light: is 0")]
        [TestCase(",\"light\":0.45", "", "light is missing")]
        public void OutOfRangeIsRefusedNamingTheFileAndField(string good, string bad, string message)
        {
            Assert.That(Layers, Does.Contain(good));
            Assert.That(Check(Layers.Replace(good, bad)), Has.Exactly(1).Contains("layers.json").And.Contains(message));
        }
    }
}
