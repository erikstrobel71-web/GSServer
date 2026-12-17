using GS.Server.Alignment;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;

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

                try
                {
                    model.LoadAlignmentPoints(pointsFile);
                    Assert.Fail("Loading malformed JSON should fail.");
                }
                catch (Exception)
                {
                    Assert.AreEqual(1, model.AlignmentPoints.Count);
                    Assert.AreEqual(123.25d, model.AlignmentPoints[0].Unsynced.RA, 0.000001d);
                }
            });
        }

        private static AlignmentModel CreateModel(string pointsFile, string timestampFile)
        {
            return new AlignmentModel(SiteLatitude, SiteLongitude, SiteElevation, pointsFile, timestampFile);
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
