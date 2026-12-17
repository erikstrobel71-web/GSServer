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
    }
}
