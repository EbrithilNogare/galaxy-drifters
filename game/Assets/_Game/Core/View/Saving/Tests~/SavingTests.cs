using System;
using System.Security.Cryptography;
using GD.Core.Saving;
using NUnit.Framework;

namespace GD.Core.Saving.Tests
{
    /// <summary>The device save's timing and the device key's shape.</summary>
    public class SavingTests
    {
        [Test]
        public void TheTimerWritesEveryFifteenSeconds()
        {
            Assert.That(AutoSavePlan.Due(14_999, 0, SaveReason.Timer), Is.False);
            Assert.That(AutoSavePlan.Due(15_000, 0, SaveReason.Timer), Is.True);
        }

        [Test]
        public void LeavingWritesAtOnceButNotMoreThanOnceASecond()
        {
            Assert.That(AutoSavePlan.Due(5_000, 4_500, SaveReason.Leaving), Is.False);
            Assert.That(AutoSavePlan.Due(5_500, 4_500, SaveReason.Leaving), Is.True);
        }

        [Test]
        public void QuitAlwaysWrites() => Assert.That(AutoSavePlan.Due(1, 1, SaveReason.Quit), Is.True);

        [Test]
        public void AKeyIs43UrlSafeCharactersWithNoPadding()
        {
            var bytes = new byte[32];
            for (int i = 0; i < 32; i++) bytes[i] = (byte)(i * 8 + 3);
            var key = DeviceKey.Encode(bytes);
            Assert.That(key, Has.Length.EqualTo(43));
            Assert.That(key, Does.Not.Contain("=").And.Not.Contain("+").And.Not.Contain("/"));
            Assert.That(DeviceKey.IsValid(key), Is.True);
            Assert.That(DeviceKey.Encode(new byte[] { 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255, 190, 251, 255 }), Does.Contain("-").And.Contain("_"), "+ and / become - and _");
            Assert.Throws<ArgumentException>(() => DeviceKey.Encode(new byte[31]));
        }

        [Test]
        public void RandomKeysAreAlwaysValidAndDifferent()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            using var rng = RandomNumberGenerator.Create();
            for (int i = 0; i < 500; i++)
            {
                var bytes = new byte[32];
                rng.GetBytes(bytes);
                var key = DeviceKey.Encode(bytes);
                Assert.That(DeviceKey.IsValid(key), Is.True, key.Length.ToString());
                Assert.That(seen.Add(key), Is.True);
            }
        }

        [TestCase(null, false)] [TestCase("", false)] [TestCase("short", false)]
        [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", false)]   // one repeated character
        [TestCase("abababababababababababababababababababababa", false)]
        [TestCase("0123456789abcdef0123456789abcdef0123456789a", false)]  // 43 hex digits: hex keys have 64
        [TestCase("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", true)]
        [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopq", true)]
        [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmno+q", false)]  // outside the alphabet
        [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnop=", false)]
        public void TheServersRuleForAKey(string key, bool valid) => Assert.That(DeviceKey.IsValid(key), Is.EqualTo(valid));
    }
}
