using NUnit.Framework;

namespace GD.UI.Tests
{
    /// <summary>The dot colours of both maps come from one function.</summary>
    public class PaletteTests
    {
        [Test]
        public void ADotIsOrangeWhenAngryGreenWhenFriendlyAndGreyOtherwise()
        {
            Assert.AreEqual(Palette.Chosen, Palette.DotOf(true, false));
            Assert.AreEqual(Palette.Chosen, Palette.DotOf(true, true), "angry wins");
            Assert.AreEqual(Palette.Ally, Palette.DotOf(false, true));
            Assert.AreEqual(Palette.Neutral, Palette.DotOf(false, false));
        }
    }
}
