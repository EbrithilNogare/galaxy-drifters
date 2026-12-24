using GD.Data;
using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The account's bodies and answers: the shapes of server/src/auth.ts and account-save.ts, long numbers, and text that must arrive as typed.</summary>
    public class AccountWireTests
    {
        const string Tok = "s1.abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ";   // 3 + 43 characters, the server's shape; not a real token

        [Test]
        public void SignInBodyHoldsTheFieldsAndLeavesOutAMissingDeviceKey()
        {
            Assert.That(AccountWire.SignInBody("anna", "pw", null), Is.EqualTo("{\"nickname\":\"anna\",\"password\":\"pw\"}"));
            Assert.That(AccountWire.SignInBody("anna", "pw", "k"), Is.EqualTo("{\"nickname\":\"anna\",\"password\":\"pw\",\"deviceKey\":\"k\"}"));
        }

        [Test]
        public void QuotesBackslashesControlsAndUnicodeSurviveTheTripThroughJson()
        {
            var pw = "a\"b\\c\nd" + (char)0xE9 + char.ConvertFromUtf32(0x1F600) + (char)0x2028;
            var body = AccountWire.SignInBody("anna", pw, null);
            Assert.That(body, Does.Contain("a\\\"b\\\\c\\nd"));
            Assert.That(body, Does.Contain("\\u2028"), "a line separator would end a line in some readers: escaped");
            Assert.That(Json.Parse(body).Need("password").AsString(), Is.EqualTo(pw));
            Assert.That(Json.Parse(AccountWire.ChangeBody("o\"ld", pw)).Need("newPassword").AsString(), Is.EqualTo(pw));
            Assert.That(Json.Parse(AccountWire.ChangeBody("o\"ld", pw)).Need("password").AsString(), Is.EqualTo("o\"ld"));
            Assert.That(Json.Parse(AccountWire.DeleteBody(pw)).Need("password").AsString(), Is.EqualTo(pw));
        }

        static string Answer(string save, string token = Tok, string adopted = "false") =>
            "{\"token\":\"" + token + "\",\"userId\":7,\"nickname\":\"Anna_1\",\"expires\":1807776000000,\"save\":" + save + ",\"adopted\":" + adopted + "}";

        [Test]
        public void ASignInAnswerWithASaveAboveIntMax()
        {
            Assert.That(AccountWire.TryParseSignedIn(Answer("{\"revision\":1800000000123,\"updated\":1800000000000}", adopted: "true"), out var s), Is.True);
            Assert.That((s.Token, s.UserId, s.Nickname, s.Adopted), Is.EqualTo((Tok, 7L, "Anna_1", true)));
            Assert.That(s.HasSave, Is.True);
        }

        [Test]
        public void ASignInAnswerWithoutASave()
        {
            Assert.That(AccountWire.TryParseSignedIn(Answer("null"), out var s), Is.True);
            Assert.That((s.Adopted, s.HasSave), Is.EqualTo((false, false)));
        }

        [TestCase("s1.short")] [TestCase("s2.abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ")] [TestCase("s1.abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOP+")] [TestCase("")]
        public void ASignInAnswerWithAStrangeTokenIsRefused(string token) => Assert.That(AccountWire.TryParseSignedIn(Answer("null", token), out _), Is.False);

        [TestCase("")] [TestCase("nope")] [TestCase("[]")] [TestCase("{\"token\":\"x\"}")] [TestCase(null)]
        public void BrokenSignInAnswersAreRefused(string body) => Assert.That(AccountWire.TryParseSignedIn(body, out _), Is.False);

        [Test]
        public void ASignInAnswerWithAHalfSaveOrABadNicknameIsRefused()
        {
            Assert.That(AccountWire.TryParseSignedIn(Answer("{\"revision\":5}"), out _), Is.False);
            Assert.That(AccountWire.TryParseSignedIn(Answer("3"), out _), Is.False);
            Assert.That(AccountWire.TryParseSignedIn(Answer("null").Replace("Anna_1", "a b"), out _), Is.False);
        }

        [Test]
        public void TheServersMessageIsShownWhenItSentOne()
        {
            const string body = "{\"error\":\"slow_down\",\"message\":\"Too many tries from this network. Wait a minute, then try again.\"}";
            Assert.That(AccountWire.MessageFor(429, body), Is.EqualTo("Too many tries from this network. Wait a minute, then try again."));
        }

        [Test]
        public void WithoutAMessageTheStatusSaysWhatToDo()
        {
            Assert.That(AccountWire.MessageFor(0, null), Is.EqualTo(AccountWire.NoAnswer));
            Assert.That(AccountWire.MessageFor(-1, ""), Is.EqualTo(AccountWire.NoAnswer));
            Assert.That(AccountWire.MessageFor(502, "<html>bad gateway</html>"), Is.EqualTo(AccountWire.ServerTrouble));
            Assert.That(AccountWire.MessageFor(503, ""), Is.EqualTo(AccountWire.ServerTrouble));
            Assert.That(AccountWire.MessageFor(503, "{\"error\":\"accounts_closed\"}"), Is.EqualTo(AccountWire.AccountsClosed), "the code alone is enough");
            Assert.That(AccountWire.MessageFor(503, "{\"error\":\"accounts_closed\",\"message\":\"anything\"}"), Is.EqualTo(AccountWire.AccountsClosed));
            Assert.That(AccountWire.MessageFor(400, "{\"error\":\"x\"}"), Is.EqualTo(AccountWire.Unreadable));
            Assert.That(AccountWire.MessageFor(400, "{\"error\":\"x\",\"message\":\"line\\nbreak\"}"), Is.EqualTo(AccountWire.Unreadable), "a control character is not shown");
            Assert.That(AccountWire.MessageFor(400, "{\"message\":\"" + new string('a', 301) + "\"}"), Is.EqualTo(AccountWire.Unreadable));
        }

        [Test]
        public void A429WithoutAMessageWaitsForItsRetryAfter()
        {
            Assert.That(AccountWire.MessageFor(429, "", "2"), Is.EqualTo("Too many tries. Wait 2 seconds, then try again."));
            Assert.That(AccountWire.MessageFor(429, null, "1"), Is.EqualTo("Too many tries. Wait 1 second, then try again."));
            Assert.That(AccountWire.MessageFor(429, "<html>", null), Is.EqualTo("Too many tries. Wait 60 seconds, then try again."), "no header: a minute");
            Assert.That(AccountWire.MessageFor(429, "", "900"), Is.EqualTo("Too many tries. Wait 15 minutes, then try again."));
            Assert.That(AccountWire.MessageFor(429, "", "99999"), Is.EqualTo("Too many tries. Wait 60 minutes, then try again."), "kept to an hour");
            const string body = "{\"error\":\"slow_down\",\"message\":\"Wait 2 seconds, then try again.\"}";
            Assert.That(AccountWire.MessageFor(429, body, "2"), Is.EqualTo("Wait 2 seconds, then try again."), "the server's words first");
        }

        [Test]
        public void AStoredAnswerKeepsLongRevisions()
        {
            Assert.That(AccountWire.TryParseStored("{\"ok\":true,\"updated\":1800000000999,\"revision\":2147483648}", out var updated, out var revision), Is.True);
            Assert.That((updated, revision), Is.EqualTo((1800000000999L, 2147483648L)));
            Assert.That(AccountWire.TryParseStored("{\"ok\":true,\"updated\":1800000000999}", out _, out _), Is.False);
            Assert.That(AccountWire.TryParseStored("{\"ok\":true,\"updated\":1.5e12,\"revision\":3}", out _, out _), Is.False, "not a whole number");
            Assert.That(AccountWire.TryParseStored("{\"ok\":true,\"updated\":-1,\"revision\":3}", out _, out _), Is.False);
        }
    }
}
