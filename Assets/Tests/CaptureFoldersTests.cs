using System;
using System.IO;
using GateRush.Capture.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// The output folders of Capture All Screens: the rotation of latest and
    /// previous, and the guard that deletes only images and the index
    /// directly inside previous. Every test works in its own temporary folder,
    /// never in the project's Claude outputs.
    /// </summary>
    public sealed class CaptureFoldersTests
    {
        private string temp;
        private string root;

        [SetUp]
        public void SetUp()
        {
            temp = Path.Combine(Path.GetTempPath(), "GateRushCaptureFoldersTests", Guid.NewGuid().ToString("N"));
            root = Path.Combine(temp, "screens");
            Directory.CreateDirectory(root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(temp))
            {
                Directory.Delete(temp, true);
            }
        }

        [Test]
        public void TryRotate_BothRunsPresent_PreviousEmptiedThenLatestMoved()
        {
            var previous = CaptureFolders.PreviousOf(root);
            var latest = CaptureFolders.LatestOf(root);
            Write(previous, "old.png");
            Write(previous, "index.txt");
            Write(latest, "home.png");
            Write(latest, "index.txt");

            var isRotated = CaptureFolders.TryRotate(root, out var error);

            Assert.IsTrue(isRotated, error);
            Assert.IsFalse(File.Exists(Path.Combine(previous, "old.png")), "the run before last is gone");
            Assert.IsTrue(File.Exists(Path.Combine(previous, "home.png")), "latest moved into previous");
            Assert.IsTrue(File.Exists(Path.Combine(previous, "index.txt")));
            Assert.IsEmpty(Directory.GetFiles(latest), "latest is ready for the new run");
        }

        [Test]
        public void TryRotate_NoFolders_CreatesLatestAndPrevious()
        {
            Directory.Delete(root);

            var isRotated = CaptureFolders.TryRotate(root, out var error);

            Assert.IsTrue(isRotated, error);
            Assert.IsTrue(Directory.Exists(CaptureFolders.LatestOf(root)));
            Assert.IsTrue(Directory.Exists(CaptureFolders.PreviousOf(root)));
        }

        [Test]
        public void TryRotate_OtherFiles_NeitherDeletedNorMoved()
        {
            var previous = CaptureFolders.PreviousOf(root);
            var latest = CaptureFolders.LatestOf(root);
            Write(previous, "notes.md");
            Write(Path.Combine(previous, "sub"), "deep.png");
            Write(latest, "keep.md");

            var isRotated = CaptureFolders.TryRotate(root, out var error);

            Assert.IsTrue(isRotated, error);
            Assert.IsTrue(File.Exists(Path.Combine(previous, "notes.md")), "only .png and .txt are deleted");
            Assert.IsTrue(File.Exists(Path.Combine(previous, "sub", "deep.png")), "subfolders are never touched");
            Assert.IsTrue(File.Exists(Path.Combine(latest, "keep.md")), "only .png and .txt are moved");
        }

        [Test]
        public void TryRotate_RelativeRoot_Refused()
        {
            var isRotated = CaptureFolders.TryRotate("screens", out var error);

            Assert.IsFalse(isRotated);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryEmptyPrevious_FolderOutsideScreens_RefusedNothingDeleted()
        {
            var outside = Path.Combine(temp, "previous");
            Write(outside, "precious.png");

            var isEmptied = CaptureFolders.TryEmptyPrevious(root, outside, out var error);

            Assert.IsFalse(isEmptied);
            Assert.IsNotEmpty(error);
            Assert.IsTrue(File.Exists(Path.Combine(outside, "precious.png")));
        }

        [Test]
        public void TryEmptyPrevious_ScreensRootOrLatest_Refused()
        {
            Write(root, "root.png");
            Write(CaptureFolders.LatestOf(root), "latest.png");

            var isRootEmptied = CaptureFolders.TryEmptyPrevious(root, root, out _);
            var isLatestEmptied = CaptureFolders.TryEmptyPrevious(root, CaptureFolders.LatestOf(root), out _);

            Assert.IsFalse(isRootEmptied);
            Assert.IsFalse(isLatestEmptied);
            Assert.IsTrue(File.Exists(Path.Combine(root, "root.png")));
            Assert.IsTrue(File.Exists(Path.Combine(CaptureFolders.LatestOf(root), "latest.png")));
        }

        [Test]
        public void TryEmptyPrevious_DotDotPath_Refused()
        {
            var previous = CaptureFolders.PreviousOf(root);
            Write(previous, "a.png");
            var dotted = Path.Combine(root, CaptureFolders.LatestName, "..", CaptureFolders.PreviousName);

            var isDottedEmptied = CaptureFolders.TryEmptyPrevious(root, dotted, out _);
            var isUpEmptied = CaptureFolders.TryEmptyPrevious(root, Path.Combine(previous, "..", ".."), out _);

            Assert.IsFalse(isDottedEmptied, "even when it resolves to previous");
            Assert.IsFalse(isUpEmptied);
            Assert.IsTrue(File.Exists(Path.Combine(previous, "a.png")));
        }

        [Test]
        public void TryEmptyPrevious_RelativePath_Refused()
        {
            var isEmptied = CaptureFolders.TryEmptyPrevious("screens", Path.Combine("screens", "previous"), out _);

            Assert.IsFalse(isEmptied);
        }

        [Test]
        public void TryEmptyPrevious_Previous_DeletesImagesAndIndexOnly()
        {
            var previous = CaptureFolders.PreviousOf(root);
            Write(previous, "a.PNG");
            Write(previous, "index.txt");
            Write(previous, "b.json");

            var isEmptied = CaptureFolders.TryEmptyPrevious(root, previous + Path.DirectorySeparatorChar, out var error);

            Assert.IsTrue(isEmptied, error);
            CollectionAssert.AreEqual(new[] { Path.Combine(previous, "b.json") }, Directory.GetFiles(previous));
        }

        [TestCase("home.png", true)]
        [TestCase("index.TXT", true)]
        [TestCase("notes.md", false)]
        [TestCase("png", false)]
        [TestCase("", false)]
        public void IsCaptureFile_Extension_OnlyPngAndTxt(string path, bool expected)
        {
            var isCaptureFile = CaptureFolders.IsCaptureFile(path);

            Assert.AreEqual(expected, isCaptureFile);
        }

        private static void Write(string folder, string name)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name), name);
        }
    }
}
