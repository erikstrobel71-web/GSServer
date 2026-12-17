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
        public void AlignmentRateLimitLeavesZeroContributionUnchanged()
        {
            Assert.AreEqual(0.15, Range.LimitAlignmentContribution(0.15, 0.0, 0.2), 1e-12);
        }

        [TestMethod]
        public void AlignmentRateLimitRejectsInvalidInputs()
        {
            Assert.ThrowsException<System.ArgumentOutOfRangeException>(() => Range.LimitAlignmentContribution(double.NaN, 0.0, 0.2));
            Assert.ThrowsException<System.ArgumentOutOfRangeException>(() => Range.LimitAlignmentContribution(0.1, double.PositiveInfinity, 0.2));
            Assert.ThrowsException<System.ArgumentOutOfRangeException>(() => Range.LimitAlignmentContribution(0.1, 0.3, 0.0));
        }
    }
}
