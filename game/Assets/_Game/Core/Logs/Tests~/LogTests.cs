using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GD.Core.Logs.Tests
{
    public class LogTests
    {
        static LogCommon Common(LogEnvironment env = LogEnvironment.Prod) =>
            new LogCommon(LogPlatform.Web, env, "0.1.97", "a7ecf83", "0123456789abcdef0123456789abcdef");

        static LogLine Line(LogLevel level, string message = "m", long at = 1) => new LogLine(level, message, at);

        [Test]
        public void TheBodyIsTheExactShapeTheServerSends()
        {
            var lines = new List<LogLine>
            {
                new LogLine(LogLevel.Warn, "slow frame", 1700000000123, screen: "garage", fps: 24, device: "handheld", count: 3, reason: "low_fps"),
                new LogLine(LogLevel.Error, "NullReferenceException", 1700000000456, stack: "NullReferenceException: secret\n  at Foo.Bar () (at <0>:0)\nat Baz.Qux()"),
            };
            var body = LogBatch.Build(Common(LogEnvironment.Dev), lines);
            const string expected =
                "[{\"common\":{\"attributes\":{\"app\":\"galaxy-drifters\",\"platform\":\"web\",\"version\":\"0.1.97\",\"commit\":\"a7ecf83\",\"environment\":\"dev\",\"sessionId\":\"0123456789abcdef0123456789abcdef\"}},"
                + "\"logs\":[{\"timestamp\":1700000000123,\"message\":\"slow frame\",\"level\":\"warn\",\"attributes\":{\"level\":\"warn\",\"screen\":\"garage\",\"fps\":24,\"device\":\"handheld\",\"count\":3,\"reason\":\"low_fps\"}},"
                + "{\"timestamp\":1700000000456,\"message\":\"NullReferenceException\",\"level\":\"error\",\"attributes\":{\"level\":\"error\",\"stack\":\"  at Foo.Bar () (at <0>:0)\\nat Baz.Qux()\"}}]}]";
            Assert.That(body, Is.EqualTo(expected));
        }

        [Test]
        public void TextIsEscapedSoTheBodyIsAlwaysValidJson()
        {
            var body = LogBatch.Build(Common(), new[] { Line(LogLevel.Warn, "a\"b\\c\nd\te\u0001f\ud800g") });
            Assert.That(body, Does.Contain("\"message\":\"a\\\"b\\\\c\\nd\\te\\u0001f�g\""));
        }

        [Test]
        public void ReleaseSendsWarnAndErrorDevAlsoInfoDebugNever()
        {
            foreach (var env in new[] { LogEnvironment.Prod, LogEnvironment.Dev })
            {
                Assert.IsFalse(LogOutbox.Sends(env, LogLevel.Debug), "debug never leaves the device");
                Assert.IsTrue(LogOutbox.Sends(env, LogLevel.Warn));
                Assert.IsTrue(LogOutbox.Sends(env, LogLevel.Error));
            }
            Assert.IsFalse(LogOutbox.Sends(LogEnvironment.Prod, LogLevel.Info));
            Assert.IsTrue(LogOutbox.Sends(LogEnvironment.Dev, LogLevel.Info));

            var release = new LogOutbox(Common());
            release.Add(Line(LogLevel.Info), 0);
            release.Add(Line(LogLevel.Debug), 0);
            Assert.IsFalse(release.HasPending);
            var dev = new LogOutbox(Common(LogEnvironment.Dev));
            dev.Add(Line(LogLevel.Debug), 0);
            dev.Add(Line(LogLevel.Info, "game_ready"), 0);
            Assert.That(dev.Take(0), Does.Contain("game_ready").And.Not.Contain("debug"));
        }

        [Test]
        public void ABatchGoesAt20LinesAfter10SecondsAndAtOnceOnAnError()
        {
            var box = new LogOutbox(Common());
            for (var i = 0; i < 19; i++) box.Add(Line(LogLevel.Warn), 1000);
            Assert.IsFalse(box.ShouldFlush(1000), "19 lines wait");
            box.Add(Line(LogLevel.Warn), 1000);
            Assert.IsTrue(box.ShouldFlush(1000), "the 20th line");
            Assert.That(box.Take(1000), Is.Not.Null);
            Assert.IsFalse(box.HasPending);
            Assert.IsNull(box.Take(1000), "nothing waits: no batch");

            box.Add(Line(LogLevel.Warn), 5000);
            Assert.IsFalse(box.ShouldFlush(14999));
            Assert.IsTrue(box.ShouldFlush(15000), "10 s after the first waiting line");
            box.Take(15000);

            box.Add(Line(LogLevel.Warn), 20000);
            Assert.IsFalse(box.ShouldFlush(20000));
            box.Add(Line(LogLevel.Error), 20001);
            Assert.IsTrue(box.ShouldFlush(20001), "an error goes at once");
            box.Take(20001);
            Assert.IsFalse(box.ShouldFlush(20002), "the urgency is gone with the batch");
        }

        [Test]
        public void After100LinesAMinuteTheRestIsDroppedAndCountedInTheNextBatch()
        {
            var box = new LogOutbox(Common());
            for (var i = 0; i < 100; i++) { box.Add(Line(LogLevel.Warn, "w"), 1000 + i); if (box.ShouldFlush(1000 + i)) box.Take(1000 + i); }
            for (var i = 0; i < 7; i++) box.Add(Line(LogLevel.Error, "e"), 2000);
            Assert.IsTrue(box.HasPending, "only the drop count waits");
            Assert.IsFalse(box.ShouldFlush(2000), "a dropped error does not force a batch");
            Assert.IsTrue(box.ShouldFlush(12000), "the count leaves with the interval");
            var body = box.Take(12000);
            Assert.That(body, Does.Contain("\"message\":\"log lines dropped\",\"level\":\"warn\",\"attributes\":{\"level\":\"warn\",\"count\":7}"));
            Assert.That(body, Does.Not.Contain("\"error\""));

            box.Add(Line(LogLevel.Warn, "again"), 1000 + LogOutbox.WindowMs);
            Assert.That(box.Take(1000 + LogOutbox.WindowMs), Does.Contain("again").And.Not.Contain("dropped"), "a new minute starts again, the count is reset");
        }

        [Test]
        public void TheDroppedLineDoesNotUseUpTheLimitAndIgnoredLevelsAreNotCounted()
        {
            var box = new LogOutbox(Common());
            for (var i = 0; i < 500; i++) box.Add(Line(LogLevel.Info), 0);
            Assert.IsFalse(box.HasPending);
            for (var i = 0; i < 100; i++) box.Add(Line(LogLevel.Warn), 0);
            Assert.IsTrue(box.HasPending);
            var body = box.Take(0);
            Assert.That(body.Split(new[] { "\"timestamp\"" }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(100));
        }

        [Test]
        public void TheMessageIsCappedAt200Characters()
        {
            Assert.That(Line(LogLevel.Warn, new string('x', 500)).Message.Length, Is.EqualTo(200));
            Assert.That(Line(LogLevel.Warn, new string('x', 199) + "😀").Message.Length, Is.EqualTo(199), "no half of a surrogate pair");
            Assert.That(Line(LogLevel.Warn, null).Message, Is.EqualTo(""));
        }

        [Test]
        public void AStackKeepsFrameLinesOnlyNeverTheMessageAndNotMoreThan2000Characters()
        {
            var raw = "System.InvalidOperationException: token=abc123 (bad)\n   at A.B() in x.cs:line 1\r\nsome other text\nFoo.Bar (int) (at Assets/_Game/X.cs:12)\nUnityEngine.Debug:Log (object)";
            Assert.That(LogText.Frames(raw), Is.EqualTo("   at A.B() in x.cs:line 1\nFoo.Bar (int) (at Assets/_Game/X.cs:12)"));
            Assert.IsNull(LogText.Frames("only a message: nothing"));
            Assert.IsNull(LogText.Frames(null));
            var huge = string.Join("\n", Enumerable.Repeat("   at Some.Long.Name.Space.Method(int a, int b)", 200));
            Assert.That(LogText.Frames(huge).Length, Is.EqualTo(2000));

            Assert.That(new LogLine(LogLevel.Error, "e", 1, stack: raw).Stack, Does.Not.Contain("token"));
            Assert.IsNull(new LogLine(LogLevel.Warn, "w", 1, stack: raw).Stack, "only error lines carry a stack");
        }

        [Test]
        public void AnExceptionLineHoldsTheTypeNeverTheMessage()
        {
            Assert.That(LogText.ExceptionName("System.NullReferenceException: Object reference not set to \"secret\"\nmore"), Is.EqualTo("System.NullReferenceException"));
            Assert.That(LogText.ExceptionName("no colon here"), Is.EqualTo("exception"));
            Assert.That(LogText.ExceptionName("has space: x"), Is.EqualTo("exception"));
            Assert.That(LogText.ExceptionName(null), Is.EqualTo("exception"));
        }

        [Test]
        public void OnlyFieldsOfTheRightShapeAreKept()
        {
            var line = new LogLine(LogLevel.Warn, "m", 1, screen: "Garage Screen", fps: -1, device: "a-b", count: -5, bytes: -1, reason: "has space");
            var body = LogBatch.Build(Common(), new[] { line });
            Assert.That(body, Does.Contain("\"attributes\":{\"level\":\"warn\"}"));
            Assert.That(new LogLine(LogLevel.Warn, "m", 1, count: 0, bytes: 12, reason: new string('a', 40)).Reason, Has.Length.EqualTo(40));
            Assert.IsNull(new LogLine(LogLevel.Warn, "m", 1, reason: new string('a', 41)).Reason);
        }

        [Test]
        public void TheCommonFieldsAreIdsOnlyAnythingElseIsUnknown()
        {
            var common = new LogCommon(LogPlatform.App, LogEnvironment.Prod, "dev", "bad value with spaces", new string('a', 65));
            var body = LogBatch.Build(common, new LogLine[0]);
            Assert.That(body, Does.StartWith("[{\"common\":{\"attributes\":{\"app\":\"galaxy-drifters\",\"platform\":\"app\",\"version\":\"dev\",\"commit\":\"unknown\",\"environment\":\"prod\",\"sessionId\":\"unknown\"}},\"logs\":[]}]"));
        }
    }
}
