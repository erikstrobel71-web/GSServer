using System;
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
            // Access AlignmentMode through reflection so this legacy test project
            // does not need a direct compile-time reference to ASCOM.DeviceInterfaces.
            var alignmentMode = typeof(SkySettings).GetProperty("AlignmentMode");
            var originalMode = alignmentMode.GetValue(null, null);
            try
            {
                var altAzMode = Enum.Parse(alignmentMode.PropertyType, "algAltAz");
                alignmentMode.SetValue(null, altAzMode, null);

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
                alignmentMode.SetValue(null, originalMode, null);
            }
        }
    }
}
