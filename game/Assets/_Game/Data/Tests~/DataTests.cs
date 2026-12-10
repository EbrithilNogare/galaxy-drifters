using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GD.Data;
using NUnit.Framework;

namespace GD.Data.Tests
{
    // Two made-up topics that test the loader on its own (the real ones, data/ships.json and data/flight.json, are read by the App and flight tests).
    // This is all a feature writes for a topic: a record and one function that reads it.
    public sealed record Metal(string Id, float Weight) : IEntry;

    public sealed record Slot(string Name, int Count);

    public sealed record Part(string Id, int Price, string[] Needs, Slot[] Slots) : IEntry, ILinks
    {
        public IEnumerable<(string Topic, string Id)> Links() => Needs.Select(n => ("metal", n));
    }

    public class DataTests
    {
        static readonly Topic<Metal> Metals = new Topic<Metal>("metal", f => new Metal(f.String("id"), f.Has("weight") ? f.Float("weight") : 1f));
        static readonly Topic<Part> Parts = new Topic<Part>("part", f => new Part(f.String("id"), f.Int("price"), f.Strings("needs"),
            f.Has("slots") ? f.Records("slots", s => new Slot(s.String("name"), s.Int("count"))) : new Slot[0]));
        static readonly Topic[] Known = { Metals, Parts };

        /// <summary>The fixture files, read the way the dotnet runner reads data/: a map of topic name → JSON text.</summary>
        static Dictionary<string, string> Fixtures([CallerFilePath] string here = "") =>
            Directory.GetFiles(Path.Combine(Path.GetDirectoryName(here), "fixtures"), "*.json")
                .ToDictionary(Path.GetFileNameWithoutExtension, File.ReadAllText);

        static List<string> CheckWith(string topic, string json)
        {
            var files = Fixtures();
            files[topic] = json;
            return DataSet.Check(files, Known);
        }

        [Test]
        public void LoadsTopicsIntoRecords()
        {
            var data = DataSet.Load(Fixtures(), Known);
            Assert.That(data.Get(Metals).Select(m => m.Id), Is.EqualTo(new[] { "iron", "copper" }));
            var plate = data.Get(Parts)[0];
            Assert.That(plate.Price, Is.EqualTo(40));
            Assert.That(plate.Needs, Is.EqualTo(new[] { "iron" }));
            Assert.That(plate.Slots, Is.EqualTo(new[] { new Slot("bolt", 4) }));
            var wire = data.Get(Parts)[1];
            Assert.That(wire.Needs, Is.EqualTo(new[] { "copper", "iron" }));
            Assert.That(wire.Slots, Is.Empty, "an optional field left out");
            Assert.That(data.Get(Metals)[1].Weight, Is.EqualTo(1.2f));
        }

        [Test]
        public void NoTopicsAndAnEmptyMapIsFine() => Assert.That(DataSet.Check(new Dictionary<string, string>(), new Topic[0]), Is.Empty);

        [TestCase("part", "[{\"id\":\"plate\",\"price\":\"cheap\",\"needs\":[]}]", "part.json: [0].price: expected a number, found a string")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4.5,\"needs\":[]}]", "part.json: [0].price: 4.5 is not a whole number")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4,\"needs\":[],\"prize\":4}]", "part.json: [0]: unknown field \"prize\"")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4,\"needs\":[],\"slots\":[{\"name\":\"a\",\"count\":1,\"size\":2}]}]", "part.json: [0].slots[0]: unknown field \"size\"")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4,\"needs\":[\"gold\"]}]", "part.json: plate points to metal \"gold\", which does not exist")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4}]", "part.json: [0].needs is missing")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4,\"needs\":[1]}]", "part.json: [0].needs[0]: expected a string, found a number")]
        [TestCase("metal", "[{\"id\":\"iron\"},{\"id\":\"iron\"}]", "metal.json: two entries have the id \"iron\"")]
        [TestCase("metal", "[{\"weight\":2}]", "metal.json: [0].id is missing")]
        [TestCase("metal", "[{\"id\":\"\"}]", "metal.json: entry 0 has no id")]
        [TestCase("metal", "[{\"id\":\"iron\"}] []", "metal.json: there is more text after the value")]
        [TestCase("metal", "[{\"id\":\"iron\",\"id\":\"gold\"}]", "metal.json: the name \"id\" is twice in one object")]
        [TestCase("metal", "{\"id\":\"iron\"}", "metal.json: the top level: expected an array, found an object")]
        [TestCase("metal", "null", "metal.json: the top level: expected an array, found null")]
        [TestCase("metal", "[5]", "metal.json: [0]: expected an object, found a number")]
        [TestCase("metal", "[{\"id\":\"iron\",\"weight\":1e999}]", "metal.json: [0].weight: 1e999 is too big")]
        [TestCase("metal", "", "metal.json: the text ends too soon")]
        [TestCase("ore", "[]", "ore.json: no topic of that name")]
        public void BadDataIsReportedWithItsFile(string topic, string json, string says)
        {
            var problems = CheckWith(topic, json);
            Assert.That(problems, Has.Some.StartsWith(says), string.Join("\n", problems));
        }

        [Test]
        public void AFileWithABomIsFine() => Assert.That(CheckWith("metal", "\uFEFF[{\"id\":\"iron\"},{\"id\":\"copper\"}]"), Is.Empty);

        [Test]
        public void AMissingTopicFileIsAProblemAndLoadThrowsWithAllOfThem()
        {
            var files = Fixtures();
            files.Remove("metal");
            var e = Assert.Throws<DataException>(() => DataSet.Load(files, Known));
            Assert.That(e.Problems, Has.Some.EqualTo("metal.json is missing"));
            Assert.That(e.Problems, Has.Some.Contains("which does not exist"));
        }

        [Test]
        public void ARecordFunctionThatThrowsAnythingButAJsonProblemIsNotHidden()
        {
            var bad = new Topic<Metal>("metal", _ => throw new InvalidOperationException("a bug in a feature"));
            Assert.Throws<InvalidOperationException>(() => DataSet.Check(new Dictionary<string, string> { ["metal"] = "[{\"id\":\"a\"}]" }, new Topic[] { bad }));
        }
    }
}
