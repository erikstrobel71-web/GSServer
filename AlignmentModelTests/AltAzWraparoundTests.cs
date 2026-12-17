using GS.Principles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlignmentModelTests
{
    [TestClass]
    public class AltAzWraparoundTests
    {
        [TestMethod]
        public void ShortestAzimuthDistanceUsesShortPathAcrossWraparound()
        {
            Assert.AreEqual(2d, Range.ShortestAngularDistance(179, -179), 1e-9);
            Assert.AreEqual(2d, Range.ShortestAngularDistance(-179, 179), 1e-9);
        }

        [TestMethod]
        public void AlignmentRateLimitPreservesCombinedRateWhenBelowLimit()
        {
            Assert.AreEqual(0.25, Range.LimitAlignmentContribution(0.25, 0.05, 0.1), 1e-12);
            Assert.AreEqual(-0.25, Range.LimitAlignmentContribution(-0.25, -0.05, 0.1), 1e-12);
        }

        [TestMethod]
        public void AlignmentRateLimitChangesOnlyAlignmentContribution()
        {
            Assert.AreEqual(0.3, Range.LimitAlignmentContribution(0.5, 0.4, 0.2), 1e-12);
            Assert.AreEqual(-0.3, Range.LimitAlignmentContribution(-0.5, -0.4, 0.2), 1e-12);
        }


        [TestMethod]
        public void AlignmentRateLimitPreservesBaseRateAcrossPositiveAzimuthWraparound()
        {
            const double intervalSeconds = 2.0;
            double totalDelta = Range.Range180(-178.5 - 179.5);
            double alignmentDelta = Range.Range180(-178.5 - -179.5);

            double limitedRate = Range.LimitAlignmentContribution(
                totalDelta / intervalSeconds,
                alignmentDelta / intervalSeconds,
                0.25);

            Assert.AreEqual(0.75, limitedRate, 1e-12);
        }

        [TestMethod]
        public void AlignmentRateLimitPreservesBaseRateAcrossNegativeAzimuthWraparound()
        {
            const double intervalSeconds = 2.0;
            double totalDelta = Range.Range180(178.5 - -179.5);
            double alignmentDelta = Range.Range180(178.5 - 179.5);

            double limitedRate = Range.LimitAlignmentContribution(
                totalDelta / intervalSeconds,
                alignmentDelta / intervalSeconds,
                0.25);

            Assert.AreEqual(-0.75, limitedRate, 1e-12);
        }

        [TestMethod]
        public void AlignmentRateLimitLeavesZeroContributionUnchanged()
        {
            Assert.AreEqual(0.15, Range.LimitAlignmentContribution(0.15, 0.0, 0.2), 1e-12);
        }

        [TestMethod]
        public void AlignmentRateLimitRejectsInvalidInputs()
        {
            AssertThrowsArgumentOutOfRange(() => Range.LimitAlignmentContribution(double.NaN, 0.0, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitAlignmentContribution(0.1, double.PositiveInfinity, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitAlignmentContribution(0.1, 0.3, 0.0));
        }

        private static void AssertThrowsArgumentOutOfRange(System.Action action)
        {
            try
            {
                action();
                Assert.Fail("Expected ArgumentOutOfRangeException was not thrown.");
            }
            catch (System.ArgumentOutOfRangeException)
            {
                // Expected exception.
            }
        }
    }
}