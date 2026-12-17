using ASCOM.DeviceInterface;
using GS.Server.Alignment;
using GS.Server.SkyTelescope;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlignmentModelTests
{
    [TestClass]
    [DoNotParallelize]
    public class AltAzWraparoundTests
    {
        [TestMethod]
        public void MaxDeltaUsesShortestAzimuthAcrossWraparound()
        {
            var originalMode = SkySettings.AlignmentMode;
            try
            {
                SkySettings.AlignmentMode = AlignmentModes.algAltAz;
                var model = new AlignmentModel(0, 0, 0);
                model.AlignmentPoints.Add(new AlignmentPoint
                {
                    Unsynced = new AxisPosition(-179, 45),
                    Synced = new AxisPosition(179, 45)
                });

                Assert.AreEqual(2d, model.MaxDelta[0], 1e-9);
            }
            finally
            {
                SkySettings.AlignmentMode = originalMode;
            }
        }
    }
}
