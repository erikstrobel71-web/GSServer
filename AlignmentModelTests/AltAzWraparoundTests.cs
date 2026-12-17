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
        public void AngularCorrectionStepMovesTowardTargetWithinLimit()
        {
            Assert.AreEqual(0.25, Range.LimitAngularCorrectionStep(0.0, 0.6, 0.25), 1e-12);
            Assert.AreEqual(-0.25, Range.LimitAngularCorrectionStep(0.0, -0.6, 0.25), 1e-12);
        }

        [TestMethod]
        public void AngularCorrectionStepUsesShortestPathAcrossWraparound()
        {
            Assert.AreEqual(179.75, Range.LimitAngularCorrectionStep(179.5, -179.5, 0.25), 1e-12);
            Assert.AreEqual(-179.75, Range.LimitAngularCorrectionStep(-179.5, 179.5, 0.25), 1e-12);
        }

        [TestMethod]
        public void LinearCorrectionStepMovesTowardTargetWithoutWrapping()
        {
            Assert.AreEqual(80.25, Range.LimitLinearCorrectionStep(80.0, 81.0, 0.25), 1e-12);
            Assert.AreEqual(79.75, Range.LimitLinearCorrectionStep(80.0, 79.0, 0.25), 1e-12);
        }

        [TestMethod]
        public void CorrectionStepsEventuallyReachTheDesiredValue()
        {
            double angular = Range.LimitAngularCorrectionStep(179.5, -179.5, 0.25);
            angular = Range.LimitAngularCorrectionStep(angular, -179.5, 0.25);
            angular = Range.LimitAngularCorrectionStep(angular, -179.5, 0.25);
            angular = Range.LimitAngularCorrectionStep(angular, -179.5, 0.25);
            Assert.AreEqual(-179.5, angular, 1e-12);

            double linear = Range.LimitLinearCorrectionStep(0.0, 0.6, 0.25);
            linear = Range.LimitLinearCorrectionStep(linear, 0.6, 0.25);
            linear = Range.LimitLinearCorrectionStep(linear, 0.6, 0.25);
            Assert.AreEqual(0.6, linear, 1e-12);
        }

        [TestMethod]
        public void CorrectionStepRejectsInvalidInputs()
        {
            AssertThrowsArgumentOutOfRange(() => Range.LimitAngularCorrectionStep(double.NaN, 0.0, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitAngularCorrectionStep(0.0, double.PositiveInfinity, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitAngularCorrectionStep(0.0, 0.2, -0.1));
            AssertThrowsArgumentOutOfRange(() => Range.LimitAngularCorrectionStep(double.MaxValue, -double.MaxValue, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitLinearCorrectionStep(double.NaN, 0.0, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitLinearCorrectionStep(0.0, double.PositiveInfinity, 0.2));
            AssertThrowsArgumentOutOfRange(() => Range.LimitLinearCorrectionStep(0.0, 0.2, -0.1));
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
