using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class LayersTests
    {
        const string Layers = "[{\"id\":\"play\",\"name\":\"Play plane\",\"parallax\":1,\"holds\":\"Ships\"}," +
            "{\"id\":\"sky\",\"name\":\"Planets\",\"parallax\":0.01,\"push\":200,\"nearest\":420,\"holds\":\"Planets\"}," +
            "{\"id\":\"scrap\",\"name\":\"Debris\",\"holds\":\"Scrap\",\"kind\":\"debris\",\"from\":14,\"to\":220,\"falloff\":4,\"perScreen\":64," +
            "\"sizeNear\":0.8,\"sizeFar\":0.6,\"colorNear\":\"#3c465a\",\"colorFar\":\"#2b2e33\",\"lightNear\":0.8,\"lightFar\":0.3}]";

        static List<string> Check(string json) => DataSet.Check(new Dictionary<string, string> { ["layers"] = json }, new Topic[] { SpaceLayer.Topic() });
        static DataSet Load() => DataSet.Load(new Dictionary<string, string> { ["layers"] = Layers }, new Topic[] { SpaceLayer.Topic() });

        [Test]
        public void SheetsAndKindsOfDustAreRead()
        {
            Assert.That(Check(Layers), Is.Empty);
            var data = Load();
            var play = SpaceLayer.Find(data, "play");
            Assert.That((play.IsDust, play.Parallax, play.Push, play.Nearest), Is.EqualTo((false, 1f, 1f, 0f)), "a sheet, pushed nowhere");
            var sky = SpaceLayer.Find(data, "sky");
            Assert.That((sky.IsDust, sky.Push, sky.Nearest), Is.EqualTo((false, 200f, 420f)));
            var scrap = SpaceLayer.Find(data, "scrap");
            Assert.That((scrap.IsDust, scrap.Kind, scrap.From, scrap.To, scrap.Falloff, scrap.PerScreen), Is.EqualTo((true, SpaceLayer.Debris, 14f, 220f, 4f, 64)));
            Assert.That((scrap.SizeNear, scrap.SizeFar, scrap.ColorNear, scrap.ColorFar, scrap.LightNear, scrap.LightFar), Is.EqualTo((0.8f, 0.6f, "#3c465a", "#2b2e33", 0.8f, 0.3f)));
        }

        [TestCase("\"parallax\":0.01", "\"parallax\":1.5", "parallax: is 1.5")]
        [TestCase("\"push\":200", "\"push\":0.5", "push: is 0.5")]
        [TestCase("\"nearest\":420", "\"nearest\":-1", "nearest: is -1")]
        [TestCase("\"from\":14", "\"from\":0", "from: is 0")]
        [TestCase("\"to\":220", "\"to\":10", "to: is 10")]
        [TestCase("\"falloff\":4", "\"falloff\":1", "falloff: is 1")]
        [TestCase("\"perScreen\":64", "\"perScreen\":0", "perScreen: is 0")]
        [TestCase("\"sizeNear\":0.8", "\"sizeNear\":99", "sizeNear: is 99")]
        [TestCase("\"colorFar\":\"#2b2e33\"", "\"colorFar\":\"#2b2e3z\"", "colorFar: is \"#2b2e3z\"")]
        [TestCase("\"lightNear\":0.8", "\"lightNear\":0", "lightNear: is 0")]
        [TestCase("\"kind\":\"debris\"", "\"kind\":\"stars\"", "kind: is \"stars\"")]
        [TestCase(",\"lightFar\":0.3}]", "}]", "lightFar is missing")]
        public void OutOfRangeIsRefusedNamingTheFileAndField(string good, string bad, string message)
        {
            Assert.That(Layers, Does.Contain(good));
            Assert.That(Check(Layers.Replace(good, bad)), Has.Exactly(1).Contains("layers.json").And.Contains(message));
        }
    }
}
