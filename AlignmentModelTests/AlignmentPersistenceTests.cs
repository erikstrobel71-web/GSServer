using System;
using System.IO;
using GS.Server.Alignment;
using GS.Shared.Domain;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlignmentModelTests
{
    [TestClass]
    public class AlignmentPersistenceTests
    {
        [TestMethod]
        public void SaveAndLoadPreservesAlignmentPointData()
        {
            var directory = Path.Combine(Path.GetTempPath(), "GSServerAlignmentTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, "points.config");

            try
            {
                var syncTime = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc);
                var source = new AlignmentModel(0, 0, 0);
                var point = new AlignmentPoint(
                    new[] { 123.25, 45.5 },
                    new[] { 124.25, 46.5 },
                    syncTime)
                {
                    UnsyncedCartesian = new Coord { x = 1.25, y = 2.5 },
                    SyncedCartesian = new Coord { x = 3.75, y = 4.5 }
                };
                source.AlignmentPoints.Add(point);

                source.SaveAlignmentPoints(file);

                var restored = new AlignmentModel(0, 0, 0);
                restored.LoadAlignmentPoints(file);

                Assert.AreEqual(1, restored.AlignmentPoints.Count);
                var restoredPoint = restored.AlignmentPoints[0];
                Assert.AreEqual(point.Id, restoredPoint.Id);
                Assert.AreEqual(syncTime, restoredPoint.AlignTime);
                Assert.AreEqual(123.25, restoredPoint.Unsynced.RA, 0.000001);
                Assert.AreEqual(45.5, restoredPoint.Unsynced.Dec, 0.000001);
                Assert.AreEqual(124.25, restoredPoint.Synced.RA, 0.000001);
                Assert.AreEqual(46.5, restoredPoint.Synced.Dec, 0.000001);
                Assert.AreEqual(1.25, restoredPoint.UnsyncedCartesian.x, 0.000001);
                Assert.AreEqual(2.5, restoredPoint.UnsyncedCartesian.y, 0.000001);
                Assert.AreEqual(3.75, restoredPoint.SyncedCartesian.x, 0.000001);
                Assert.AreEqual(4.5, restoredPoint.SyncedCartesian.y, 0.000001);
                Assert.AreEqual(2.5, restoredPoint.Delta.x, 0.000001);
                Assert.AreEqual(2.0, restoredPoint.Delta.y, 0.000001);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        [TestMethod]
        public void InvalidPointsFileDoesNotEraseCurrentInMemoryModel()
        {
            var directory = Path.Combine(Path.GetTempPath(), "GSServerAlignmentTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, "invalid-points.config");

            try
            {
                var model = new AlignmentModel(0, 0, 0);
                var existingPoint = new AlignmentPoint();
                model.AlignmentPoints.Add(existingPoint);
                File.WriteAllText(file, "{ this is not valid JSON");

                model.LoadAlignmentPoints(file);

                Assert.AreEqual(1, model.AlignmentPoints.Count);
                Assert.AreSame(existingPoint, model.AlignmentPoints[0]);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        [TestMethod]
        public void FailedSaveLeavesExistingDestinationUntouched()
        {
            var directory = Path.Combine(Path.GetTempPath(), "GSServerAlignmentTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var sentinel = Path.Combine(directory, "sentinel.txt");
            File.WriteAllText(sentinel, "keep");

            try
            {
                var model = new AlignmentModel(0, 0, 0);
                var saveFailedAsExpected = false;
                try
                {
                    model.SaveAlignmentPoints(directory);
                }
                catch (IOException)
                {
                    saveFailedAsExpected = true;
                }

                Assert.IsTrue(saveFailedAsExpected, "Saving to an existing directory must fail.");
                Assert.AreEqual("keep", File.ReadAllText(sentinel));
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        [TestMethod]
        public void SyncPointIsAutomaticallySavedAndRestoredOnConnect()
        {
            var directory = Path.Combine(Path.GetTempPath(), "GSServerAlignmentTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var pointsFile = Path.Combine(directory, "points.config");
            var timeStampFile = Path.Combine(directory, "timestamp.config");

            try
            {
                var syncTime = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc);
                var model = new AlignmentModel(0, 0, 0, pointsFile, timeStampFile);

                var syncAccepted = model.SyncToRaDec(
                    new[] { 123.25, 45.5 },
                    new[] { 124.25, 46.5 },
                    syncTime);

                Assert.IsTrue(syncAccepted, "The sync point should be accepted by the alignment model.");
                Assert.AreEqual(1, model.AlignmentPoints.Count);
                Assert.IsTrue(File.Exists(pointsFile), "A sync point must trigger automatic persistence.");

                var restored = new AlignmentModel(0, 0, 0, pointsFile, timeStampFile);
                restored.Connect(0, 0, new long[] { 360000, 360000 }, false);

                Assert.AreEqual(1, restored.AlignmentPoints.Count,
                    "Connect must restore the automatically saved sync point.");
                Assert.AreEqual(syncTime, restored.AlignmentPoints[0].AlignTime);
                Assert.AreEqual(123.25, restored.AlignmentPoints[0].Unsynced.RA, 0.000001);
                Assert.AreEqual(45.5, restored.AlignmentPoints[0].Unsynced.Dec, 0.000001);
                Assert.AreEqual(124.25, restored.AlignmentPoints[0].Synced.RA, 0.000001);
                Assert.AreEqual(46.5, restored.AlignmentPoints[0].Synced.Dec, 0.000001);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }
    }
}