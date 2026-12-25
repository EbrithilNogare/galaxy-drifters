using GD.UI;
using NUnit.Framework;

namespace GD.UI.Tests
{
    /// <summary>How far a window slides up for the on-screen keyboard (<see cref="UiLift.Needed"/>), on a screen 1000 pixels high.</summary>
    public class UiLiftTests
    {
        [Test]
        public void NothingMovesWithoutAKeyboardOrWhenAllIsAboveIt()
        {
            Assert.AreEqual(0f, UiLift.Needed(0f, 1000f, 300f, 100f, 10f), "no keyboard");
            Assert.AreEqual(0f, UiLift.Needed(400f, 1000f, 900f, 500f, 10f), "all of it is above the keyboard");
        }

        [Test]
        public void TheButtonComesAboveTheKeyboardButTheFieldNeverLeavesTheScreen()
        {
            Assert.AreEqual(510f, UiLift.Needed(600f, 1000f, 400f, 100f, 10f), "the bottom of the button is 10 above the keyboard");
            Assert.AreEqual(290f, UiLift.Needed(600f, 1000f, 700f, 100f, 10f), "the field stops 10 under the top");
            Assert.AreEqual(0f, UiLift.Needed(600f, 1000f, 995f, 100f, 10f), "a field at the top stays");
        }
    }
}
