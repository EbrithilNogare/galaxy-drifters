using System.Collections.Generic;
using System.Linq;
using System;
using GD.Data;
using GD.Data.Tests;
using GD.RemoteConfig.Sim;
using NUnit.Framework;

namespace GD.RemoteConfig.Tests
{
    // The rules for numbers from the server (task remote-config), on made-up topics and fake JSON: no network, no files.
    public class RemoteDataTests
    {
        static readonly Topic<Metal> Metals = new Topic<Metal>("metal", f => new Metal(f.String("id"), f.Has("weight") ? f.Float("weight") : 1f));
        static readonly Topic<Part> Parts = new Topic<Part>("part", f => new Part(f.String("id"), f.Int("price"), f.Strings("needs"), new Slot[0]));
        static readonly Topic[] Known = { Metals, Parts };
        static readonly string[] Fixed = { "metal" };

        const string MetalText = "[{\"id\":\"iron\",\"weight\":1.0},{\"id\":\"copper\",\"weight\":1.2}]";
        const string PartText = "[{\"id\":\"plate\",\"price\":40,\"needs\":[\"iron\"]},{\"id\":\"wire\",\"price\":15,\"needs\":[\"copper\"]}]";

        static Dictionary<string, string> Bundled() => new Dictionary<string, string> { ["metal"] = MetalText, ["part"] = PartText };

        static ServerConfig Config(string release, params (string topic, string text)[] files) =>
            new ServerConfig("abc", release, files.ToDictionary(f => f.topic, f => f.text));

        static string Part(string price = "41", string extra = "", string id = "plate") => "[{\"id\":\"" + id + "\",\"price\":" + price + ",\"needs\":[\"iron\"]" + extra + "},{\"id\":\"wire\",\"price\":15,\"needs\":[\"copper\"]}]";

        static List<string> Refused(string topic, string text)
        {
            var e = Assert.Throws<DataException>(() => RemoteData.Merge(Bundled(), new Dictionary<string, string> { [topic] = text }, Known, new string[0]));
            return e.Problems.ToList();
        }

        [Test]
        public void AChangedValueIsAccepted()
        {
            var merged = RemoteData.Merge(Bundled(), new Dictionary<string, string> { ["part"] = Part("41") }, Known, new string[0]);
            Assert.That(merged["part"], Is.EqualTo(Part("41")));
            Assert.That(merged["metal"], Is.EqualTo(MetalText), "a topic the config leaves out stays as bundled");
            Assert.That(DataSet.Load(merged, Known).Get(Parts)[0].Price, Is.EqualTo(41));
        }

        [Test]
        public void AnAddedIdIsRefused() =>
            Assert.That(Refused("part", Part().TrimEnd(']') + ",{\"id\":\"gear\",\"price\":9,\"needs\":[]}]"), Has.Some.Contain("adds ids (gear)"));

        [Test]
        public void ARemovedIdIsRefused() =>
            Assert.That(Refused("part", "[{\"id\":\"plate\",\"price\":40,\"needs\":[\"iron\"]}]"), Has.Some.Contain("removes ids (wire)"));

        [Test]
        public void ARenamedIdIsBothAnAddAndARemove()
        {
            var problems = Refused("part", Part(id: "slab"));
            Assert.That(problems, Has.Some.Contain("adds ids (slab)"));
            Assert.That(problems, Has.Some.Contain("removes ids (plate)"));
        }

        [Test]
        public void MovedEntriesAreRefused() =>
            Assert.That(Refused("part", "[{\"id\":\"wire\",\"price\":15,\"needs\":[\"copper\"]},{\"id\":\"plate\",\"price\":40,\"needs\":[\"iron\"]}]"), Has.Some.Contain("moves entries"));

        [Test]
        public void AnUnknownFieldIsRefused() =>
            Assert.That(Refused("part", Part(extra: ",\"prize\":4")), Has.Some.Contain("unknown field \"prize\""));

        [Test]
        public void AnUnknownTopicIsRefused() =>
            Assert.That(Refused("ore", "[]"), Has.Some.Contain("ore.json: no topic of that name"));

        [TestCase("\"cheap\"", "expected a number, found a string")]
        [TestCase("4.5", "not a whole number")]
        [TestCase("null", "expected a number")]
        public void AWrongTypeIsRefused(string price, string says) =>
            Assert.That(Refused("part", Part(price)), Has.Some.Contain(says));

        [Test]
        public void ALinkToNothingIsRefused() =>
            Assert.That(Refused("part", "[{\"id\":\"plate\",\"price\":40,\"needs\":[\"gold\"]},{\"id\":\"wire\",\"price\":15,\"needs\":[\"copper\"]}]"), Has.Some.Contain("\"gold\""));

        [Test]
        public void AFixedTopicKeepsItsBundledText()
        {
            var merged = RemoteData.Merge(Bundled(), new Dictionary<string, string> { ["metal"] = "[{\"id\":\"gold\"}]", ["part"] = Part() }, Known, Fixed);
            Assert.That(merged["metal"], Is.EqualTo(MetalText));
            Assert.That(merged["part"], Is.EqualTo(Part()));
        }

        [Test]
        public void ConfigTextRoundTripsAndABrokenOneIsRefused()
        {
            var config = Config("0.1.210", ("part", Part()));
            Assert.That(RemoteData.Parse(RemoteData.Write(config)).Files, Is.EqualTo(config.Files));
            Assert.That(RemoteData.Parse(RemoteData.Write(config)).Release, Is.EqualTo("0.1.210"));
            foreach (var bad in new[] { "", "[]", "{}", "{\"version\":\"a\",\"release\":\"0.1.1\"}", "{\"version\":\"a\",\"release\":\"0.1.1\",\"data\":{\"part\":[1]}}", "{\"version\":1,\"release\":\"0.1.1\",\"data\":{}}" })
                Assert.Throws<DataException>(() => RemoteData.Parse(bad), bad);
        }

        [TestCase("0.1.210", "0.1.200", true)]
        [TestCase("0.1.200", "0.1.200", true)]
        [TestCase("0.1.199", "0.1.200", false)]
        [TestCase("0.2.1", "0.1.999", true)]
        [TestCase("0.1.5", "0.2.1", false)]
        [TestCase("0.1.1000", "0.1.999", true)]
        [TestCase("dev", "0.1.200", false)]
        [TestCase("0.1.200", "dev", false)]
        [TestCase("", "0.1.200", false)]
        [TestCase("0.1.x", "0.1.200", false)]
        public void ReleasesCompareByNumber(string remote, string build, bool ok) => Assert.That(RemoteData.NotOlder(remote, build), Is.EqualTo(ok));

        [Test]
        public void AFetchedConfigIsUsedAndOnlyItsChangedTopicsAreKept()
        {
            var fetched = RemoteData.Write(Config("0.1.210", ("metal", MetalText), ("part", Part("41"))));
            var choice = RemoteData.Choose(Bundled(), "0.1.200", fetched, null, Known, Fixed);
            Assert.That(choice.Applied.Release, Is.EqualTo("0.1.210"));
            Assert.That(choice.Files["part"], Is.EqualTo(Part("41")));
            Assert.That(choice.Notes, Is.Empty);
            var kept = RemoteData.Parse(choice.Keep);
            Assert.That(kept.Files.Keys, Is.EqualTo(new[] { "part" }), "metal is as bundled: not kept");
        }

        [Test]
        public void ANoNetworkStartUsesTheLastGoodCopy()
        {
            var stored = RemoteData.Write(Config("0.1.210", ("part", Part("41"))));
            var choice = RemoteData.Choose(Bundled(), "0.1.200", null, stored, Known, Fixed);
            Assert.That(choice.Files["part"], Is.EqualTo(Part("41")));
            Assert.That(choice.Applied.Release, Is.EqualTo("0.1.210"));
            Assert.That(choice.Keep, Is.Null);
            Assert.That(choice.DropStored, Is.False);
        }

        [Test]
        public void NothingFetchedAndNothingKeptIsTheBundledData()
        {
            var choice = RemoteData.Choose(Bundled(), "0.1.200", null, null, Known, Fixed);
            Assert.That(choice.Files, Is.EqualTo(Bundled()));
            Assert.That(choice.Applied, Is.Null);
            Assert.That(choice.DropStored, Is.False);
        }

        [Test]
        public void ACopyOlderThanTheBuildIsIgnoredWhetherFetchedOrKept()
        {
            var old = RemoteData.Write(Config("0.1.150", ("part", Part("41"))));
            var fetched = RemoteData.Choose(Bundled(), "0.1.200", old, null, Known, Fixed);
            Assert.That(fetched.Applied, Is.Null);
            Assert.That(fetched.Files["part"], Is.EqualTo(PartText));
            Assert.That(fetched.Keep, Is.Null);
            Assert.That(fetched.Notes, Has.Some.Contain("older than this build"));
            var kept = RemoteData.Choose(Bundled(), "0.1.200", null, old, Known, Fixed);
            Assert.That(kept.Applied, Is.Null);
            Assert.That(kept.DropStored, Is.True, "a copy that can never apply again is deleted");
        }

        [Test]
        public void ARefusedFetchedConfigFallsBackToTheKeptOne()
        {
            var good = RemoteData.Write(Config("0.1.205", ("part", Part("41"))));
            var addsAnId = RemoteData.Write(Config("0.1.210", ("part", Part().TrimEnd(']') + ",{\"id\":\"gear\",\"price\":9,\"needs\":[]}]")));
            var choice = RemoteData.Choose(Bundled(), "0.1.200", addsAnId, good, Known, Fixed);
            Assert.That(choice.Applied.Release, Is.EqualTo("0.1.205"));
            Assert.That(choice.Files["part"], Is.EqualTo(Part("41")));
            Assert.That(choice.Keep, Is.Null, "the refused one is not kept over the good one");
            Assert.That(choice.Notes, Has.Some.Contain("adds ids"));
        }

        [Test]
        public void AKeptCopyThatNoLongerFitsThisBuildIsDropped()
        {
            var stored = RemoteData.Write(Config("0.1.210", ("part", Part().TrimEnd(']') + ",{\"id\":\"gear\",\"price\":9,\"needs\":[]}]")));
            var choice = RemoteData.Choose(Bundled(), "0.1.200", null, stored, Known, Fixed);
            Assert.That(choice.Applied, Is.Null);
            Assert.That(choice.DropStored, Is.True);
        }

        [TestCase("not json")]
        [TestCase("{\"version\":\"a\",\"release\":\"0.1.210\",\"data\":{\"part\":\"[\"}}")]
        public void GarbageNeverThrows(string text)
        {
            var choice = RemoteData.Choose(Bundled(), "0.1.200", text, null, Known, Fixed);
            Assert.That(choice.Applied, Is.Null);
            Assert.That(choice.Files, Is.EqualTo(Bundled()));
            Assert.That(choice.Notes, Is.Not.Empty);
        }

        [Test]
        public void AConfigThatChangesNoNumberIsNoConfigAndClearsTheKeptCopy()
        {
            var same = RemoteData.Write(Config("0.1.210", ("part", PartText), ("metal", "[{\"id\":\"gold\"}]")));   // metal is fixed: its change does not count
            var choice = RemoteData.Choose(Bundled(), "0.1.200", same, null, Known, Fixed);
            Assert.That(choice.Applied, Is.Null);
            Assert.That(choice.Keep, Is.Null, "nothing differs: nothing is written");
            Assert.That(choice.DropStored, Is.True, "an older kept copy is no longer wanted");
            Assert.That(choice.Files, Is.EqualTo(Bundled()));
        }

        [Test]
        public void AReaderThatThrowsAnythingMakesTheConfigRefusedNotTheGameStop()
        {
            var odd = new Topic<Metal>("odd", f => f.String("id") == "boom" ? throw new InvalidOperationException("secret value 12345") : new Metal(f.String("id"), 1f));
            var bundled = new Dictionary<string, string> { ["odd"] = "[{\"id\":\"a\"}]" };
            var fetched = RemoteData.Write(Config("0.1.210", ("odd", "[{\"id\":\"boom\"}]")));
            var choice = RemoteData.Choose(bundled, "0.1.200", fetched, null, new Topic[] { odd }, new string[0]);
            Assert.That(choice.Applied, Is.Null);
            Assert.That(choice.Notes, Has.Some.Contain("InvalidOperationException"));
            Assert.That(choice.Notes, Has.None.Contain("12345"), "the error's text is never logged");
        }

        [Test]
        public void ASaveThatStartsOnlyWithTheBundledNumbersRefusesTheConfig()
        {
            var merged = new Dictionary<string, string> { ["part"] = Part("41") };
            bool Starts(IReadOnlyDictionary<string, string> files, string save) => !(save != null && files["part"] == Part("41"));   // the save does not start with the config's numbers
            Assert.That(RemoteData.Safe(Bundled(), merged, "save", Starts), Is.False);
            Assert.That(RemoteData.Safe(Bundled(), merged, null, Starts), Is.True, "no save: a new game is all that is tried");
        }

        [Test]
        public void ASaveThatStartsWithNeitherDoesNotDecideAndANewGameThatFailsDoes()
        {
            var merged = new Dictionary<string, string> { ["part"] = Part("41") };
            Assert.That(RemoteData.Safe(Bundled(), merged, "broken save", (files, save) => save == null), Is.True, "the save does not start even with the bundled numbers: the game handles it, as without a config");
            Assert.That(RemoteData.Safe(Bundled(), merged, null, (files, save) => files["part"] != Part("41")), Is.False, "a new game that does not start");
            Assert.That(RemoteData.Safe(Bundled(), merged, "save", (files, save) => true), Is.True);
        }

        [Test]
        public void ADevBuildTakesNoConfig()
        {
            var fetched = RemoteData.Write(Config("0.1.210", ("part", Part("41"))));
            Assert.That(RemoteData.Choose(Bundled(), "dev", fetched, null, Known, Fixed).Applied, Is.Null);
        }
    }
}
