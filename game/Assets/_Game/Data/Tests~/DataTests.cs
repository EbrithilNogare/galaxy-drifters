using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GD.Data;
using NUnit.Framework;

namespace GD.Data.Tests
{
    // Two made-up topics that prove the path until the first real one (ships, task m1-fly) arrives in data/.
    public sealed record Metal(string Id, float Weight) : IEntry;

    public sealed record Part(string Id, int Price, string[] Needs) : IEntry, ILinks
    {
        public IEnumerable<(string Topic, string Id)> Links() => Needs.Select(n => ("metal", n));
    }

    public class DataTests
    {
        static readonly Topic<Metal> Metals = new Topic<Metal>("metal");
        static readonly Topic<Part> Parts = new Topic<Part>("part");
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
            var wire = data.Get(Parts)[1];
            Assert.That(wire, Is.EqualTo(new Part("wire", 15, wire.Needs)));
            Assert.That(wire.Needs, Is.EqualTo(new[] { "copper", "iron" }));
            Assert.That(data.Get(Metals)[1].Weight, Is.EqualTo(1.2f));
        }

        [Test]
        public void NoTopicsAndAnEmptyMapIsFine() => Assert.That(DataSet.Check(new Dictionary<string, string>(), new Topic[0]), Is.Empty);

        [Test]
        public void ATopicNamesItsRecordType() => Assert.That(Parts.EntryType, Is.EqualTo(typeof(Part)));

        [TestCase("part", "[{\"id\":\"plate\",\"price\":\"cheap\",\"needs\":[]}]", "part.json: Could not convert string to integer")]
        [TestCase("part", "[{\"id\":\"plate\",\"prize\":4,\"needs\":[]}]", "part.json: Could not find member 'prize'")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4,\"needs\":[\"gold\"]}]", "part.json: plate points to metal \"gold\", which does not exist")]
        [TestCase("part", "[{\"id\":\"plate\",\"price\":4}]", "part.json: plate lacks a field its links need")]
        [TestCase("metal", "[{\"id\":\"iron\"},{\"id\":\"iron\"}]", "metal.json: two entries have the id \"iron\"")]
        [TestCase("metal", "[{\"weight\":2}]", "metal.json: entry 0 has no id")]
        [TestCase("metal", "[{\"id\":\"iron\"}] []", "metal.json: Additional text")]
        [TestCase("metal", "{\"id\":\"iron\"}", "metal.json: Cannot deserialize")]
        [TestCase("metal", "null", "metal.json: the file is empty or null")]
        [TestCase("ore", "[]", "ore.json: no topic of that name")]
        public void BadDataIsReportedWithItsFile(string topic, string json, string says)
        {
            var problems = CheckWith(topic, json);
            Assert.That(problems, Has.Some.StartsWith(says), string.Join("\n", problems));
        }

        [Test]
        public void AMissingTopicFileIsAProblemAndLoadThrowsWithAllOfThem()
        {
            var files = Fixtures();
            files.Remove("metal");
            var e = Assert.Throws<DataException>(() => DataSet.Load(files, Known));
            Assert.That(e.Problems, Has.Some.EqualTo("metal.json is missing"));
            Assert.That(e.Problems, Has.Some.Contains("which does not exist"));
        }
    }
}
