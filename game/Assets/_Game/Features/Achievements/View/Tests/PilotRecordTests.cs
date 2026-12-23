using NUnit.Framework;

namespace GD.Features.Achievements.View.Tests
{
    /// <summary>How the pilot's numbers read on the Account screen: short enough for their place however long the game was played.</summary>
    public class PilotRecordTests
    {
        [TestCase(0, "0 min")]
        [TestCase(59, "59 min")]
        [TestCase(125, "2 h 5 min")]
        [TestCase(750, "12.5 h")]
        [TestCase(6000, "100 h")]
        public void TimeIsInMinutesThenHours(long minutes, string says) => Assert.AreEqual(says, PilotRecord.Time(minutes));

        [TestCase(0, "0.0 km")]
        [TestCase(1000, "7.3 km")]
        [TestCase(1000000, "7 270 km")]
        public void DistanceIsInKilometres(long cells, string says) => Assert.AreEqual(says, PilotRecord.Distance(cells, 7.27f));

        [TestCase(999999, "999 999")]
        [TestCase(1000000, "1.0 M")]
        [TestCase(12390000, "12.3 M")]
        public void ALargeAmountIsInMillions(long n, string says) => Assert.AreEqual(says, PilotRecord.Amount(n));
    }
}
