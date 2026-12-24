using System;
using System.IO;
using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>The field checks mirror server/src/password.ts: nickname 1-32 of A-Z a-z 0-9 _ -, password 4-64 code points after NFKC, the new password typed twice the same.</summary>
    public class AccountRulesTests
    {
        static readonly string Fi = ((char)0xFB01).ToString();   // the "fi" ligature: one character, two after NFKC
        static readonly string Smile = char.ConvertFromUtf32(0x1F600);   // a pair of surrogates: one code point

        [TestCase("a")] [TestCase("A_b-9")] [TestCase("abcdefghijklmnopqrstuvwxyz012345")] [TestCase("dot.name")] [TestCase("___")]
        public void GoodNicknames(string n) => Assert.That(AccountRules.NicknameProblem(n), Is.Null);

        [TestCase("abcdefghijklmnopqrstuvwxyz0123456")] [TestCase("a b")] [TestCase("anna!")] [TestCase("")] [TestCase(null)] [TestCase("a/c")]
        public void BadNicknamesSayTheServersWords(string n) => Assert.That(AccountRules.NicknameProblem(n), Is.EqualTo(AccountRules.BadNickname));

        [Test] public void ANicknameWithALetterOutsideAsciiIsRefused() => Assert.That(AccountRules.NicknameProblem("ann" + (char)0xE9), Is.EqualTo(AccountRules.BadNickname));

        [Test]
        public void PasswordLengthCountsCodePointsAfterNfkc()
        {
            Assert.That(AccountRules.PasswordLength(""), Is.EqualTo(0));
            Assert.That(AccountRules.PasswordLength(null), Is.EqualTo(0));
            Assert.That(AccountRules.PasswordLength("twelve chars"), Is.EqualTo(12));
            Assert.That(AccountRules.PasswordLength(Fi), Is.EqualTo(2));
            Assert.That(AccountRules.PasswordLength(Smile + Smile), Is.EqualTo(2));
        }

        [Test]
        public void NewPasswordBounds()
        {
            Assert.That(AccountRules.NewPasswordProblem(new string('x', 3)), Is.EqualTo(AccountRules.BadPassword));
            Assert.That(AccountRules.NewPasswordProblem(new string('x', 4)), Is.Null);
            Assert.That(AccountRules.NewPasswordProblem(new string('x', 64)), Is.Null);
            Assert.That(AccountRules.NewPasswordProblem(new string('x', 65)), Is.EqualTo(AccountRules.BadPassword));
            Assert.That(AccountRules.NewPasswordProblem("a short sentence works"), Is.Null, "spaces and any characters count");
        }

        [Test]
        public void NfkcDecidesAsTheServerDoes()
        {
            var six = string.Concat(System.Linq.Enumerable.Repeat(Fi, 2));   // 2 typed, 4 after NFKC: enough
            Assert.That(AccountRules.NewPasswordProblem(six), Is.Null);
            var seventy = string.Concat(System.Linq.Enumerable.Repeat(Fi, 40));   // 40 typed, 80 after NFKC: too long
            Assert.That(AccountRules.NewPasswordProblem(seventy), Is.EqualTo(AccountRules.BadPassword));
            var emoji = string.Concat(System.Linq.Enumerable.Repeat(Smile, 4));   // 8 UTF-16 units, 4 code points
            Assert.That(AccountRules.NewPasswordProblem(emoji), Is.Null);
            Assert.That(AccountRules.NewPasswordProblem(string.Concat(System.Linq.Enumerable.Repeat(Smile, 3))), Is.EqualTo(AccountRules.BadPassword));
        }

        [Test]
        public void FormsCheckInOrder()
        {
            var pw = "long enough words";
            Assert.That(AccountRules.SignInProblem("bad name", pw), Is.EqualTo(AccountRules.BadNickname));
            Assert.That(AccountRules.SignInProblem("anna", ""), Is.EqualTo(AccountRules.NoPassword));
            Assert.That(AccountRules.SignInProblem("anna", "short"), Is.Null, "signing in checks no length: an old password is whatever the server has");
            Assert.That(AccountRules.NewAccountProblem("anna", pw, pw), Is.Null);
            Assert.That(AccountRules.NewAccountProblem("anna", "abc", "abc"), Is.EqualTo(AccountRules.BadPassword));
            Assert.That(AccountRules.NewAccountProblem("anna", pw, pw + "!"), Is.EqualTo(AccountRules.Differ));
            Assert.That(AccountRules.ChangeProblem("", pw, pw), Is.EqualTo(AccountRules.NoPassword));
            Assert.That(AccountRules.ChangeProblem("old", "abc", "abc"), Is.EqualTo(AccountRules.BadPassword));
            Assert.That(AccountRules.ChangeProblem("old", pw, pw.ToUpperInvariant()), Is.EqualTo(AccountRules.Differ));
            Assert.That(AccountRules.ChangeProblem("old", pw, pw), Is.Null);
            Assert.That(AccountRules.DeleteProblem(""), Is.EqualTo(AccountRules.NoPassword));
            Assert.That(AccountRules.DeleteProblem("x"), Is.Null);
        }

        /// <summary>The game says what the server would say: the rule and the words are read from the server's own source.</summary>
        [Test]
        public void TheChecksMirrorServerPasswordTs()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CLAUDE.md"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "the repo root (the folder with CLAUDE.md)");
            var server = File.ReadAllText(Path.Combine(dir.FullName, "server", "src", "password.ts"));
            Assert.That(server, Does.Contain("'" + AccountRules.BadNickname + "'"));
            Assert.That(server, Does.Contain("'" + AccountRules.BadPassword + "'"));
            Assert.That(server, Does.Contain("/^[A-Za-z0-9_.-]{" + AccountRules.NicknameMin + "," + AccountRules.NicknameMax + "}$/"));
            Assert.That(server, Does.Contain("length < " + AccountRules.PasswordMin + " || length > " + AccountRules.PasswordMax));
            Assert.That(server, Does.Contain("normalize('NFKC')"));
            var session = File.ReadAllText(Path.Combine(dir.FullName, "server", "src", "session.ts"));
            Assert.That(session, Does.Contain("RENEW_BELOW_DAYS = " + AccountRules.TokenDaysAfterUse + ";"));
        }

        [Test]
        public void ATokenTheServerAcceptedLastsAtLeast80DaysMore()
        {
            const long day = 86_400_000L, now = 1_800_000_000_000L;
            Assert.That(AccountRules.ExpiryAfterUse(now + 90 * day, now), Is.EqualTo(now + 90 * day), "fresh: kept as it was");
            Assert.That(AccountRules.ExpiryAfterUse(now + 10 * day, now), Is.EqualTo(now + 80 * day), "the server renewed it to 90; 80 is sure");
            Assert.That(AccountRules.ExpiryAfterUse(0, now), Is.EqualTo(now + 80 * day));
        }

        [Test]
        public void WrapBreaksAtSpacesCutsLongWordsAndMarksWhatIsLeft()
        {
            Assert.That(AccountRules.Wrap("one two three four", 9, 5), Is.EqualTo(new[] { "one two", "three", "four" }));
            Assert.That(AccountRules.Wrap("abcdefghijkl", 5, 5), Is.EqualTo(new[] { "abcde", "fghij", "kl" }));
            Assert.That(AccountRules.Wrap("aaaa bbbb cccc dddd eeee", 9, 2), Is.EqualTo(new[] { "aaaa bbbb", "cccc d..." }));
            Assert.That(AccountRules.Wrap("", 9, 2), Is.Empty);
            Assert.That(AccountRules.Wrap(null, 9, 2), Is.Empty);
        }
    }
}
