using System.Collections.Generic;
using System.Linq;
using System.Text;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The bytes of a PUT and a GET and the numbers in the answers.</summary>
    public class SaveWireTests
    {
        static SaveRules Rules() => GameSave.Rules(AppSimTests.RepoData());
        static string Good() => Save.Write(new SaveData(), Rules());

        [Test]
        public void AGoodSaveRoundTripsAsUtf8WithNoByteOrderMark()
        {
            var text = Good();
            var bytes = SaveWire.Encode(text);
            Assert.That(bytes, Is.EqualTo(Encoding.UTF8.GetBytes(text)));
            Assert.That(bytes[0], Is.EqualTo((byte)'{'));
            Assert.That(SaveWire.TryDecode(bytes, Rules(), out var back), Is.True);
            Assert.That(back, Is.EqualTo(text));
        }

        [Test]
        public void TextOverTheLimitOrEmptyIsNotSent()
        {
            Assert.That(SaveWire.Encode(new string('a', Save.MaxBytes + 1)), Is.Null);
            Assert.That(SaveWire.Encode(new string('é', Save.MaxBytes / 2 + 1)), Is.Null, "2 bytes a character");
            Assert.That(SaveWire.Encode(new string('a', Save.MaxBytes)), Is.Not.Null);
            Assert.That(SaveWire.Encode(""), Is.Null);
            Assert.That(SaveWire.Encode(null), Is.Null);
        }

        [Test]
        public void ServerBytesThatAreNotAGoodSaveAreRefused()
        {
            var good = SaveWire.Encode(Good());
            Assert.That(SaveWire.TryDecode(null, Rules(), out _), Is.False);
            Assert.That(SaveWire.TryDecode(new byte[0], Rules(), out _), Is.False);
            Assert.That(SaveWire.TryDecode(new byte[] { 0xFF, 0xFE, 0x7B, 0x7D }, Rules(), out _), Is.False, "not UTF-8");
            Assert.That(SaveWire.TryDecode(new byte[] { 0x7B, 0xC3, 0x28, 0x7D }, Rules(), out _), Is.False, "a broken two-byte sequence");
            Assert.That(SaveWire.TryDecode(Encoding.UTF8.GetBytes("{\"v\":3}"), Rules(), out _), Is.False, "UTF-8 but not a save");
            Assert.That(SaveWire.TryDecode(Encoding.UTF8.GetBytes("hello"), Rules(), out _), Is.False);
            Assert.That(SaveWire.TryDecode(new byte[Save.MaxBytes + 1], Rules(), out _), Is.False, "over the limit");
            var withMark = new byte[good.Length + 3];
            withMark[0] = 0xEF; withMark[1] = 0xBB; withMark[2] = 0xBF;
            good.CopyTo(withMark, 3);
            Assert.That(SaveWire.TryDecode(withMark, Rules(), out _), Is.False, "a byte order mark");
        }

        [Test]
        public void TheCloudCopyKeepsAShipAnOlderGameDoesNotKnow()
        {
            var full = Rules();
            var older = new SaveRules(id => id == "mili" ? (ShipShape?)null : full.Ship(id), full.Letters, () => "sol", () => "nano");
            var newer = new SaveData();
            var engine = new Placed("thruster", 1, full.Ship("mili").Value.Inner);
            newer.Ships.Add(new OwnedShip { Id = "mili", Hp = 50 });
            newer.Setups.Add(new ShipSetup { Ship = "mili", Fitting = new List<Placed> { engine } });
            newer.Stock.Add(new Stocked("thruster", 1, 1));
            newer.Flying = "mili";

            Assert.That(SaveWire.TryDecode(SaveWire.Encode(Save.Write(newer, full)), older, out var taken), Is.True, "the older game reads the cloud copy");
            var uploaded = SaveWire.Encode(Save.Write(Save.Read(taken, older), older));
            Assert.That(SaveWire.TryDecode(uploaded, full, out var text), Is.True);
            var back = Save.Read(text, full);
            Assert.That(back.Ships.Single(s => s.Id == "mili").Hp, Is.EqualTo(50));
            Assert.That(back.Setups.Single(s => s.Ship == "mili").Fitting.Single().Cell, Is.EqualTo(engine.Cell));
        }

        [Test]
        public void TheVersionIsTheSavesV()
        {
            Assert.That(SaveWire.VersionOf(Good()), Is.EqualTo(Save.Upgrades.Current));
            Assert.That(SaveWire.VersionOf("nope"), Is.EqualTo(-1));
            Assert.That(SaveWire.VersionOf("{}"), Is.EqualTo(-1));
        }

        [Test]
        public void UpdatedIsReadAsALongFromTheAnswer()
        {
            Assert.That(SaveWire.ParseUpdated("{\"ok\":true,\"updated\":1796000000123}"), Is.EqualTo(1796000000123L));
            Assert.That(SaveWire.ParseUpdated("{\"updated\":\"1796000000123\"}"), Is.Null, "a string is not a number");
            Assert.That(SaveWire.ParseUpdated("{\"ok\":true}"), Is.Null);
            Assert.That(SaveWire.ParseUpdated("<html>"), Is.Null);
            Assert.That(SaveWire.ParseUpdated(null), Is.Null);
            Assert.That(SaveWire.ParseUpdated("{\"updated\":-5}"), Is.Null);
            Assert.That(SaveWire.ParseUpdated("{\"updated\":1.5}"), Is.Null);
        }

        [Test]
        public void TheXUpdatedHeaderIsAWholeNumber()
        {
            Assert.That(SaveWire.ParseLong("1796000000123"), Is.EqualTo(1796000000123L));
            Assert.That(SaveWire.ParseLong(null), Is.Null);
            Assert.That(SaveWire.ParseLong("abc"), Is.Null);
            Assert.That(SaveWire.ParseLong("0"), Is.Null);
            Assert.That(SaveWire.ParseLong("99999999999999999999"), Is.Null);
        }
    }
}
