using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Settings.View.Tests
{
    /// <summary>The Credits section's words: what the build ships is what docs/credits.md and the font's OFL.txt say, and it reads them right.</summary>
    public class CreditsTests
    {
        static string Source(string path) => File.ReadAllText(Path.Combine(Application.dataPath, path)).Replace("\r\n", "\n");

        [TestCase(CreditsText.Credits, "../../docs/credits.md")]
        [TestCase(CreditsText.Licence, "_Game/UI/Fonts/OFL.txt")]
        public void TheShippedCopyIsItsSource(string shipped, string source)
        {
            Assert.AreEqual(Source(source), CreditsText.Load(shipped).Replace("\r\n", "\n"), $"copy {source} (from game/Assets) over Features/Settings/View/Resources/{shipped}.txt");
        }

        [Test]
        public void EveryRowOfTheTableAndEveryWordOfTheLicenceIsShown()
        {
            var works = CreditsText.Works(CreditsText.Load(CreditsText.Credits));
            var rows = 0;
            foreach (var line in Source("../../docs/credits.md").Split('\n')) if (line.StartsWith("|", System.StringComparison.Ordinal)) rows++;
            Assert.AreEqual(rows - 2, works.Count, "every row but the header and its rule");
            foreach (var w in works)
            {
                Assert.IsNotEmpty(w.What); Assert.IsNotEmpty(w.By); Assert.IsNotEmpty(w.Licence);
                StringAssert.DoesNotContain("`", w.What + w.By + w.Licence);
            }
            var shown = string.Join(" ", CreditsText.Paragraphs(CreditsText.Load(CreditsText.Licence)));
            var words = new System.Text.StringBuilder();
            foreach (var word in Source("_Game/UI/Fonts/OFL.txt").Split(' ', '\n'))
                if (word.Length > 0 && !(word.Length > 4 && word.Trim('-').Length == 0)) words.Append(word).Append(' ');   // only the long rules of dashes are left out
            Assert.AreEqual(words.ToString().Trim(), string.Join(" ", shown.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)));
        }
    }
}
