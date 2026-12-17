using GS.Server.Alignment;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlignmentModelTests
{
    [TestClass]
    public class AlignmentAvailabilityTests
    {
        [TestMethod]
        public void AlignmentCanBeSwitchedOn()
        {
            AlignmentSettings.IsAlignmentOn = true;

            Assert.IsTrue(AlignmentSettings.IsAvailable);
            Assert.IsTrue(AlignmentSettings.IsAlignmentOn);
        }
    }
}
