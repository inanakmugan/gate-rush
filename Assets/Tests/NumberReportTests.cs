using System;
using System.IO;
using System.Linq;
using GateRush.Capture.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="NumberReport"/>: what it writes it reads
    /// back, and a later file prints the change against the one before.
    /// </summary>
    public class NumberReportTests
    {
        private const string Section = "Home";
        private const string Frame = "frame time, median, ms";
        private const string Latest = "latest.txt";
        private static readonly DateTime Now = new DateTime(2030, 1, 2, 3, 4, 5);

        private string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "GateRushNumberReport" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Lines_WithoutAnEarlierFile_HoldTheNumbersAlone()
        {
            var lines = Report(1.5).Lines(null);

            CollectionAssert.AreEqual(new[] { "date: today", "", "[Home]", "frame time, median, ms: 1.5" }, lines);
        }

        [Test]
        public void Lines_AgainstAnEarlierFile_PrintTheChange()
        {
            var lines = Report(1.5).Lines(Report(2.0));

            Assert.AreEqual("frame time, median, ms: 1.5 (before 2, -0.5, -25%)", lines.Last());
        }

        [Test]
        public void Lines_BeforeWasZero_PrintNoPercentage()
        {
            var lines = Report(3.0).Lines(Report(0.0));

            Assert.AreEqual("frame time, median, ms: 3 (before 0, +3)", lines.Last());
        }

        [Test]
        public void Lines_NumberNotAvailableNowOrBefore_SayWhatIsKnown()
        {
            Assert.AreEqual("frame time, median, ms: not available (before 2)", Report(null).Lines(Report(2.0)).Last());
            Assert.AreEqual("frame time, median, ms: 2 (before not available)", Report(2.0).Lines(Report(null)).Last());
        }

        [Test]
        public void Lines_NumberTheEarlierFileLacks_SaySo()
        {
            var earlier = new NumberReport();
            earlier.AddSection("Another");

            StringAssert.Contains("not in the earlier file", Report(1.0).Lines(earlier).Last());
        }

        [Test]
        public void Parse_WhatLinesWrote_GivesTheSameNumbers()
        {
            var report = Report(1.5);
            report.AddNote("a sentence with a colon: and no number");
            report.AddNumber("Assets/Art/odd: name.png", 1234567);
            report.AddNumber("missing", null);

            var read = NumberReport.Parse(report.Lines(Report(2.0)));

            Assert.AreEqual("today", read.Fact(NumberReport.DateFact));
            CollectionAssert.AreEqual(new[] { Section }, read.SectionNames);
            AssertNumber(read, Frame, 1.5);
            AssertNumber(read, "Assets/Art/odd: name.png", 1234567);
            AssertNumber(read, "missing", null);
        }

        [Test]
        public void AddNumber_BeforeAnySection_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new NumberReport().AddNumber(Frame, 1));
        }

        [Test]
        public void TryWrite_Twice_TheSecondComparesWithTheFirstAndBothDatedFilesStay()
        {
            var isFirstWritten = NumberReport.TryWrite(Report(2.0), folder, "run-", Latest, Now, out var first, out _);
            var isSecondWritten = NumberReport.TryWrite(Report(1.5), folder, "run-", Latest, Now.AddMinutes(1), out var second, out _);

            Assert.IsTrue(isFirstWritten);
            Assert.IsTrue(isSecondWritten);
            Assert.AreNotEqual(first, second);
            Assert.IsTrue(File.Exists(first));
            StringAssert.Contains("before 2, -0.5, -25%", File.ReadAllText(second));
            Assert.AreEqual(File.ReadAllText(second), File.ReadAllText(Path.Combine(folder, Latest)));
        }

        [Test]
        public void TryWrite_ConditionDiffersFromTheEarlierFile_Warns()
        {
            var before = Report(2.0);
            before.AddCondition("Game view", "1080x1920");
            var after = Report(2.0);
            after.AddCondition("Game view", "540x960");
            NumberReport.TryWrite(before, folder, "run-", Latest, Now, out _, out _);

            NumberReport.TryWrite(after, folder, "run-", Latest, Now.AddMinutes(1), out var path, out _);

            StringAssert.Contains("another Game view (1080x1920)", File.ReadAllText(path));
        }

        [Test]
        public void TryWrite_FolderCannotBeMade_IsFalseWithTheReason()
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "a file");
            File.WriteAllText(file, "in the way");

            var isWritten = NumberReport.TryWrite(Report(1.0), file, "run-", Latest, Now, out _, out var error);

            Assert.IsFalse(isWritten);
            Assert.IsNotEmpty(error);
        }

        private static NumberReport Report(double? frame)
        {
            var report = new NumberReport();
            report.AddFact(NumberReport.DateFact, "today");
            report.AddSection(Section);
            report.AddNumber(Frame, frame);
            return report;
        }

        private static void AssertNumber(NumberReport report, string name, double? expected)
        {
            Assert.IsTrue(report.TryGetNumber(Section, name, out var value), name);
            Assert.AreEqual(expected, value, name);
        }
    }
}
