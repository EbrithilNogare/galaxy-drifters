using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class LayersTests
    {
        const string Layers = "[{\"id\":\"play\",\"name\":\"Play plane\",\"parallax\":1,\"holds\":\"Ships\"}," +
            "{\"id\":\"grit\",\"name\":\"Near grit\",\"parallax\":0.8,\"holds\":\"Specks\",\"perScreen\":30,\"size\":1,\"color\":\"#aab4c4\",\"light\":0.8}," +
            "{\"id\":\"scrap\",\"name\":\"Near debris\",\"parallax\":0.75,\"holds\":\"Scrap\",\"kind\":\"debris\",\"perScreen\":8,\"size\":8,\"color\":\"#3c465a\",\"light\":0.8}]";

        static List<string> Check(string json) => DataSet.Check(new Dictionary<string, string> { ["layers"] = json }, new Topic[] { SpaceLayer.Topic() });

        [Test]
        public void SpecksAndDebrisAreOptionalAndRead()
        {
            Assert.That(Check(Layers), Is.Empty);
            var data = DataSet.Load(new Dictionary<string, string> { ["layers"] = Layers }, new Topic[] { SpaceLayer.Topic() });
            Assert.That(SpaceLayer.Find(data, "play").PerScreen, Is.Zero, "no specks");
            var grit = SpaceLayer.Find(data, "grit");
            Assert.That((grit.Kind, grit.Parallax, grit.PerScreen, grit.Size, grit.Color, grit.Light), Is.EqualTo((SpaceLayer.Specks, 0.8f, 30, 1f, "#aab4c4", 0.8f)));
            var scrap = SpaceLayer.Find(data, "scrap");
            Assert.That((scrap.Kind, scrap.PerScreen, scrap.Size), Is.EqualTo((SpaceLayer.Debris, 8, 8f)));
        }

        [TestCase("\"parallax\":0.8", "\"parallax\":1.5", "parallax: is 1.5")]
        [TestCase("\"perScreen\":30", "\"perScreen\":0", "perScreen: is 0")]
        [TestCase("\"size\":1,", "\"size\":99,", "size: is 99")]
        [TestCase("\"color\":\"#aab4c4\"", "\"color\":\"#aab4cz\"", "color: is \"#aab4cz\"")]
        [TestCase("\"light\":0.8}," , "\"light\":0}," , "light: is 0")]
        [TestCase("\"kind\":\"debris\"", "\"kind\":\"stars\"", "kind: is \"stars\"")]
        [TestCase(",\"light\":0.8}]", "}]", "light is missing")]
        public void OutOfRangeIsRefusedNamingTheFileAndField(string good, string bad, string message)
        {
            Assert.That(Layers, Does.Contain(good));
            Assert.That(Check(Layers.Replace(good, bad)), Has.Exactly(1).Contains("layers.json").And.Contains(message));
        }
    }
}
