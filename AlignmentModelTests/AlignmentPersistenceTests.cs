using GS.Server.Alignment;
using GS.Server.SkyTelescope;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Reflection;

namespace AlignmentModelTests
{
    [TestClass]
    public class AlignmentPersistenceTests
    {
        private const double SiteLatitude = 51.5d;
        private const double SiteLongitude = 0d;
        private const double SiteElevation = 10d;

        [TestMethod]
        public void SyncPointIsAutomaticallySavedAndRestoredOnConnect()
        {
            WithTemporaryDirectory(directory =>
            {
                var pointsFile = Path.Combine(directory, "nested", "Points.config");
                var timestampFile = Path.Combine(directory, "nested", "TimeStamp.config");
                var syncTime = new DateTime(2025, 7, 15, 21, 30, 0, DateTimeKind.Utc);

                var model = CreateModel(pointsFile, timestampFile);
                // Three nearly collinear early points are a useful regression case:
                // they must be persisted even if their initial triangle is unsuitable for a matrix.
                Assert.IsTrue(model.SyncToRaDec(
                    new[] { 10d, 20d }, new[] { 11d, 20d }, syncTime));
                Assert.IsTrue(File.Exists(pointsFile), "The first sync point should be written automatically.");

                Assert.IsTrue(model.SyncToRaDec(
                    new[] { 15d, 20d }, new[] { 16d, 20d }, syncTime.AddMinutes(1)));
                Assert.IsTrue(model.SyncToRaDec(
                    new[] { 20d, 20d }, new[] { 21d, 20d }, syncTime.AddMinutes(2)));

                Assert.AreEqual(3, model.AlignmentPoints.Count);

                var reloaded = CreateModel(pointsFile, timestampFile);
                reloaded.Connect(0d, 0d, new long[] { 360000, 360000 }, false);

                Assert.AreEqual(3, reloaded.AlignmentPoints.Count);
                Assert.AreEqual(syncTime, reloaded.AlignmentPoints[0].AlignTime);
                Assert.AreEqual(10d, reloaded.AlignmentPoints[0].Unsynced.RA, 0.000001d);
                Assert.AreEqual(20d, reloaded.AlignmentPoints[0].Unsynced.Dec, 0.000001d);
                Assert.AreEqual(11d, reloaded.AlignmentPoints[0].Synced.RA, 0.000001d);
                Assert.AreEqual(20d, reloaded.AlignmentPoints[0].Synced.Dec, 0.000001d);
                Assert.AreEqual(20d, reloaded.AlignmentPoints[2].Unsynced.RA, 0.000001d);
            });
        }


        [TestMethod]
        public void ReloadedModelCanRunTheSamePointingCalculation()
        {
            WithTemporaryDirectory(directory =>
            {
                var pointsFile = Path.Combine(directory, "Points.config");
                var timestampFile = Path.Combine(directory, "TimeStamp.config");
                var syncTime = new DateTime(2025, 7, 15, 21, 30, 0, DateTimeKind.Utc);
                var original = CreateModel(pointsFile, timestampFile);

                // A well-spread triangle plus a fourth point gives the matrix routine
                // usable geometry without changing the historical calculation itself.
                Assert.IsTrue(original.SyncToRaDec(new[] { 10d, 20d }, new[] { 10.8d, 20.4d }, syncTime));
                Assert.IsTrue(original.SyncToRaDec(new[] { 20d, 20d }, new[] { 20.8d, 20.4d }, syncTime.AddMinutes(1)));
                Assert.IsTrue(original.SyncToRaDec(new[] { 15d, 30d }, new[] { 15.8d, 30.4d }, syncTime.AddMinutes(2)));
                Assert.IsTrue(original.SyncToRaDec(new[] { 25d, 28d }, new[] { 25.8d, 28.4d }, syncTime.AddMinutes(3)));

                var query = new AxisPosition(15d, 24d);
                var expected = original.GetSyncedValue(query);

                var reloaded = CreateModel(pointsFile, timestampFile);
                reloaded.Connect(0d, 0d, new long[] { 360000, 360000 }, false);
                Assert.AreEqual(4, reloaded.AlignmentPoints.Count);

                var actual = reloaded.GetSyncedValue(query);
                Assert.AreEqual(expected.RA, actual.RA, 0.000001d,
                    "The reloaded model must produce the same RA-axis correction as the in-memory model.");
                Assert.AreEqual(expected.Dec, actual.Dec, 0.000001d,
                    "The reloaded model must produce the same Dec-axis correction as the in-memory model.");
            });
        }

        [TestMethod]
        public void FiveHundredThirtyAlignmentPointsSurviveSaveAndReload()
        {
            WithTemporaryDirectory(directory =>
            {
                var pointsFile = Path.Combine(directory, "Points.config");
                var timestampFile = Path.Combine(directory, "TimeStamp.config");
                var model = CreateModel(pointsFile, timestampFile);
                const int pointCount = 530;
                const double goldenAngle = 137.50776405003785d;

                for (int i = 0; i < pointCount; i++)
                {
                    // Fibonacci-sphere distribution keeps points well separated,
                    // avoiding replacement by the model's 0.5-degree proximity rule.
                    double z = 1d - (2d * (i + 0.5d) / pointCount);
                    double dec = Math.Asin(z) * 180d / Math.PI;
                    double ra = (i * goldenAngle) % 360d;
                    double syncedRa = (ra + 0.05d) % 360d;

                    Assert.IsTrue(model.SyncToRaDec(
                        new[] { ra, dec },
                        new[] { syncedRa, dec + 0.05d },
                        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(i)),
                        $"Alignment point {i + 1} should be accepted.");
                }

                Assert.AreEqual(pointCount, model.AlignmentPoints.Count);
                Assert.IsTrue(File.Exists(pointsFile));

                var reloaded = CreateModel(pointsFile, timestampFile);
                Assert.AreEqual(pointCount, reloaded.AlignmentPoints.Count);
                Assert.AreEqual(model.AlignmentPoints[0].Unsynced.RA,
                    reloaded.AlignmentPoints[0].Unsynced.RA, 0.000001d);
                Assert.AreEqual(model.AlignmentPoints[pointCount - 1].Synced.Dec,
                    reloaded.AlignmentPoints[pointCount - 1].Synced.Dec, 0.000001d);
            });
        }

        [TestMethod]
        public void InvalidPointsFileDoesNotEraseCurrentInMemoryModel()
        {
            WithTemporaryDirectory(directory =>
            {
                var pointsFile = Path.Combine(directory, "Points.config");
                var timestampFile = Path.Combine(directory, "TimeStamp.config");
                var model = CreateModel(pointsFile, timestampFile);

                Assert.IsTrue(model.SyncToRaDec(
                    new[] { 123.25d, 45.5d },
                    new[] { 124.25d, 46.5d },
                    DateTime.UtcNow));
                File.WriteAllText(pointsFile, "{ this is not valid JSON");

                model.LoadAlignmentPoints(pointsFile);

                // The legacy API logs load errors instead of throwing, but the live model must survive.
                Assert.AreEqual(1, model.AlignmentPoints.Count);
                Assert.AreEqual(123.25d, model.AlignmentPoints[0].Unsynced.RA, 0.000001d);
            });
        }

        [TestMethod]
        public void MaxDeltaUsesShortestAzimuthDifferenceAcrossZeroInAltAzMode()
        {
            var alignmentModeProperty = typeof(SkySettings).GetField("_alignmentMode", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(alignmentModeProperty);
            var previousMode = alignmentModeProperty.GetValue(null);
            WithTemporaryDirectory(directory =>
            {
                try
                {
                    alignmentModeProperty.SetValue(null,
                        Enum.Parse(alignmentModeProperty.FieldType, "algAltAz"));
                    var model = CreateModel(
                        Path.Combine(directory, "Points.config"),
                        Path.Combine(directory, "TimeStamp.config"));

                    Assert.IsTrue(model.SyncToRaDec(
                        new[] { 359d, 30d },
                        new[] { 0d, 30d },
                        DateTime.UtcNow));

                    Assert.AreEqual(1d, model.MaxDelta[0], 0.000001d,
                        "A 359° to 0° azimuth change is a 1° correction, not 359°.");
                }
                finally
                {
                    alignmentModeProperty.SetValue(null, previousMode);
                }
            });
        }

        private static AlignmentModel CreateModel(string pointsFile, string timestampFile)
        {
            var model = new AlignmentModel(SiteLatitude, SiteLongitude, SiteElevation, pointsFile, timestampFile);
            model.Connect(0d, 0d, new long[] { 360000, 360000 }, false);
            return model;
        }

        private static void WithTemporaryDirectory(Action<string> action)
        {
            var directory = Path.Combine(Path.GetTempPath(), "GSSAlignmentPersistenceTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                action(directory);
            }
            finally
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
            }
        }
    }
}
