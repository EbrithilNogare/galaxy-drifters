using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class ShipsTests
    {
        const string Nano = "[{\"id\":\"nano\",\"name\":\"Nano\",\"size\":\"Small\",\"role\":\"Starter\",\"level\":1,\"price\":0,\"floors\":1,\"w\":1,\"h\":3," +
            "\"engines\":1,\"outer\":1,\"hull\":100,\"cargo\":200,\"speed\":100,\"mass\":4,\"length\":6.6}]";

        static List<string> Check(string json) => DataSet.Check(new Dictionary<string, string> { [Ships.Name] = json }, new Topic[] { Ships.Topic() });

        [Test]
        public void TheNanoReads()
        {
            Assert.That(Check(Nano), Is.Empty);
            var nano = DataSet.Load(new Dictionary<string, string> { [Ships.Name] = Nano }, new Topic[] { Ships.Topic() }).Get(Ships.Topic())[0];
            Assert.That((nano.Shape.Inner, nano.Speed, nano.Mass), Is.EqualTo((3, 100f, 4f)));
        }

        [TestCase("\"speed\":100", "\"speed\":0", "speed: is 0")]
        [TestCase("\"mass\":4", "\"mass\":-1", "mass: is -1")]
        [TestCase("\"floors\":1", "\"floors\":0", "floors: is 0")]
        [TestCase("\"w\":1", "\"w\":0", "w: is 0")]
        [TestCase("\"h\":3", "\"h\":-2", "h: is -2")]
        public void OutOfRangeIsRefusedNamingTheFileAndField(string good, string bad, string message)
        {
            Assert.That(Nano, Does.Contain(good));
            Assert.That(Check(Nano.Replace(good, bad)), Has.Exactly(1).Contains("ships.json").And.Contains(message));
        }
    }
}
