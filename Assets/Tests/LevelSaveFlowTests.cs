using System;
using System.Collections.Generic;
using System.IO;
using GateRush.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="LevelSaveFlow"/>, what Unity's save prompt
    /// of the Level Editor does: a save that did not happen says so, and a
    /// discard always ends on a level.
    /// </summary>
    public class LevelSaveFlowTests
    {
        private const string Path = "Assets/Resources/Levels/level.json";

        [Test]
        public void Save_LevelWithAFile_SavesThereWithoutAsking()
        {
            var saved = new List<string>();

            var isSaved = LevelSaveFlow.Save(Path, () => throw new AssertionException("asked for a path"), saved.Add);

            Assert.IsTrue(isSaved);
            CollectionAssert.AreEqual(new[] { Path }, saved);
        }

        [Test]
        public void Save_NewLevel_SavesWhereThePersonChose()
        {
            var saved = new List<string>();

            var isSaved = LevelSaveFlow.Save(null, () => Path, saved.Add);

            Assert.IsTrue(isSaved);
            CollectionAssert.AreEqual(new[] { Path }, saved);
        }

        [Test]
        public void Save_ThePathQuestionIsCancelled_SavesNothingAndSaysSo()
        {
            var saved = new List<string>();

            var isSaved = LevelSaveFlow.Save(null, () => string.Empty, saved.Add);

            Assert.IsFalse(isSaved);
            CollectionAssert.IsEmpty(saved);
        }

        [Test]
        public void Save_WritingFails_TellsTheCaller()
        {
            Assert.Throws<IOException>(() => LevelSaveFlow.Save(Path, () => Path, _ => throw new IOException()));
        }

        [Test]
        public void Discard_FileLoads_ShowsItAndStartsNoNewLevel()
        {
            var started = 0;

            var isFileShown = LevelSaveFlow.Discard(Path, _ => true, () => started++);

            Assert.IsTrue(isFileShown);
            Assert.AreEqual(0, started);
        }

        [Test]
        public void Discard_FileGoneOrBroken_FallsBackToANewLevel()
        {
            var started = 0;

            var isRefusedShown = LevelSaveFlow.Discard(Path, _ => false, () => started++);
            var isThrowingShown = LevelSaveFlow.Discard(Path, _ => throw new FileNotFoundException(), () => started++);

            Assert.IsFalse(isRefusedShown);
            Assert.IsFalse(isThrowingShown);
            Assert.AreEqual(2, started);
        }

        [Test]
        public void Discard_LevelNeverSaved_StartsANewOneWithoutLoading()
        {
            var started = 0;

            LevelSaveFlow.Discard(null, _ => throw new AssertionException("loaded a file"), () => started++);

            Assert.AreEqual(1, started);
        }
    }
}
