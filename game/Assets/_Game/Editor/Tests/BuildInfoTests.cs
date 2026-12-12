using System.Text.RegularExpressions;
using GD.Core.View;
using NUnit.Framework;

namespace GD.EditorTools.Tests
{
    public class BuildInfoTests
    {
        [Test]
        public void TheFileBuildWritesGivesVersionAndCommitInTheServersForm()
        {
            // Build.cs writes "<-buildVersion> <-buildCommit>", the two values tools/version.js prints.
            var (version, commit) = BuildInfo.Parse("0.1.97 a7ecf83\n");
            StringAssert.IsMatch(@"^\d+\.\d+\.\d+$", version);
            StringAssert.IsMatch("^[0-9a-f]{7}$", commit);
        }

        [Test]
        public void WithoutTheFileBothAreDev()
        {
            Assert.AreEqual(("dev", "dev"), BuildInfo.Parse(null));
            Assert.AreEqual(("dev", "dev"), BuildInfo.Parse("junk"));
        }

        [Test]
        public void TheThirdFieldIsTheBrowserKey()
        {
            Assert.AreEqual(("0.1.97", "a7ecf83"), BuildInfo.Parse("0.1.97 a7ecf83 NRJS-abc"));
            Assert.AreEqual("NRJS-abc", BuildInfo.Key("0.1.97 a7ecf83 NRJS-abc"));
            Assert.AreEqual("", BuildInfo.Key("0.1.97 a7ecf83"), "a build without the secret has no key");
            Assert.AreEqual(("dev", "dev"), BuildInfo.Parse("a b c d"));
            Assert.AreEqual("", BuildInfo.Key("a b c d"));
            Assert.AreEqual("", BuildInfo.Key(null));
        }

        [Test]
        public void TheLineIsShownAsOne()
        {
            Assert.IsTrue(Regex.IsMatch(BuildInfo.Line, @"^(dev|v\S+ · \S+)$"));
        }
    }
}
