using System;
using System.IO;
using GS.Server.Alignment;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlignmentModelTests
{
    [TestClass]
    public class AlignmentPersistenceTests
    {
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
    }
}