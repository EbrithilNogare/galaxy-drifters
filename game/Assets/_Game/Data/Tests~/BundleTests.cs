using System.Collections.Generic;
using GD.Data;
using NUnit.Framework;

namespace GD.Data.Tests
{
    public class BundleTests
    {
        [Test]
        public void ABundleGivesBackTheSameFilesAndIsTheSameTextForTheSameFiles()
        {
            var files = new Dictionary<string, string> { ["part"] = "[{\"id\":\"plate\"}]\n", ["metal"] = "[ {\"id\": \"iron\", \"note\": \"a \\\"quote\\\" é\"} ]" };
            var text = Bundle.Write(files);
            Assert.That(Bundle.Read(text), Is.EqualTo(files));
            Assert.That(Bundle.Write(new Dictionary<string, string> { ["metal"] = files["metal"], ["part"] = files["part"] }), Is.EqualTo(text));
            Assert.That(text.IndexOf("metal"), Is.LessThan(text.IndexOf("part")), "topics in name order");
        }

        [Test]
        public void AnEmptyBundleIsAnEmptyMap() => Assert.That(Bundle.Read(Bundle.Write(new Dictionary<string, string>())), Is.Empty);

        [TestCase("[]", "not a JSON object")]
        [TestCase("{\"metal\": [1]}", "\"metal\" is not a file's text")]
        [TestCase("", "not a JSON object")]
        public void ABrokenBundleSaysWhatIsWrong(string text, string says)
        {
            var e = Assert.Throws<DataException>(() => Bundle.Read(text));
            Assert.That(e.Problems[0], Does.Contain(says));
        }
    }
}
