using NUnit.Framework;

namespace GD.UI.Tests
{
    public class UiWordsTests
    {
        [TestCase(0L, "0")]
        [TestCase(999L, "999")]
        [TestCase(1000L, "1 000")]
        [TestCase(1234567L, "1 234 567")]
        [TestCase(-123L, "-123")]
        [TestCase(-1234L, "-1234")]   // a negative is written as it is (the old copies did): the GUI shows no negative amounts
        public void SpacedPutsASpaceBetweenThousands(long n, string text) => Assert.AreEqual(text, UiWords.Spaced(n));

        [Test]
        public void WrapBreaksAtSpacesAndGivesAWordTooWideItsOwnLine()
        {
            var width = UiFont.Width("aa bb", 1f) + 1f;
            Assert.AreEqual(new[] { "aa", "verylongwordthatdoesnotfitatall", "bb" }, UiWords.Wrap("aa verylongwordthatdoesnotfitatall bb", width, 1f).ToArray());
            Assert.AreEqual(new[] { "aa bb" }, UiWords.Wrap("aa  bb", width, 1f).ToArray(), "a double space makes no empty word");
            Assert.IsEmpty(UiWords.Wrap("", width, 1f));
            Assert.AreEqual(new[] { "Pick", "up", "10 000", "rocks." }, UiWords.Wrap("Pick up 10 000 rocks.", 1f, 1f).ToArray(), "a number is never cut in half");
            Assert.AreEqual(new[] { "2", "1000", "rocks" }, UiWords.WrapChars("2 1000 rocks", 1).ToArray(), "two numbers are two words");
        }

        [Test]
        public void WrapCharsCountsLettersAndKeepsAWordWhole()
        {
            Assert.AreEqual(new[] { "one two", "three" }, UiWords.WrapChars("one two three", 7).ToArray());
            Assert.AreEqual(new[] { "abcdefghij" }, UiWords.WrapChars("abcdefghij", 4).ToArray());
        }
    }
}
