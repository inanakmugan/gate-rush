using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Capture.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers the plain parts of Module 52's Measure Performance: the medians
    /// and worst frames (<see cref="FrameSeries"/>, <see cref="FrameStatistics"/>),
    /// what goes into the file (<see cref="MeasureReport"/>), the choice of the
    /// busiest level and the settings' checks.
    /// </summary>
    public class MeasureReportTests
    {
        private const string Name = "a move that clears";
        private const string Marked = "the frame that redraws the board";
        private const int Capacity = 10;

        [Test]
        public void Median_OddEvenAndEmpty_IsTheMiddleTheirMeanAndNull()
        {
            Assert.AreEqual(2.0, FrameStatistics.Median(new[] { 9.0, 1.0, 2.0 }));
            Assert.AreEqual(1.5, FrameStatistics.Median(new[] { 9.0, 1.0, 2.0, 1.0 }));
            Assert.IsNull(FrameStatistics.Median(Array.Empty<double>()));
            Assert.IsNull(FrameStatistics.Worst(Array.Empty<double>()));
        }

        [Test]
        public void TryAdd_Full_IsFalseAndAddsNothing()
        {
            var series = new FrameSeries(1, 1);
            var isFirstAdded = series.TryAdd(new[] { 1.0 }, false);

            var isSecondAdded = series.TryAdd(new[] { 2.0 }, false);

            Assert.IsTrue(isFirstAdded);
            Assert.IsFalse(isSecondAdded);
            CollectionAssert.AreEqual(new[] { 1.0 }, series.Values(0, false));
        }

        [Test]
        public void Add_MeasuredSituation_WritesTheMedianTheWorstAndTheCountedFrames()
        {
            var report = new NumberReport();

            MeasureReport.Add(report, SituationResult.Measured(Name, new[] { Run(1, 2, 9), Run(1, 2, 5) }, Marked, 20, 30));

            AssertNumber(report, "counted runs", 2);
            AssertNumber(report, MeasureReport.CountedFrames, 6);
            AssertNumber(report, "frame time, median, ms", 2);
            AssertNumber(report, "frame time, worst frame, ms", 9);
            AssertNumber(report, "frame time, median of each run's worst frame, ms", 7);
            AssertNumber(report, "active objects, count", 20);
            AssertNumber(report, "all objects, count", 30);
        }

        [Test]
        public void Add_OneMarkedFrameInEachRun_IsReportedAlone()
        {
            // The last frame of each run is the marked one.
            var report = new NumberReport();

            MeasureReport.Add(report, SituationResult.Measured(Name, new[] { Run(1, 2, 9), Run(1, 2, 5) }, Marked, 0, 0));

            AssertNumber(report, Marked + " alone, counted frames", 2);
            AssertNumber(report, Marked + " alone, frame time, median, ms", 7);
            AssertNumber(report, Marked + " alone, frame time, worst, ms", 9);
        }

        [Test]
        public void Add_ARunWithoutAMarkedFrame_LeavesItOutAndSaysSo()
        {
            var unmarked = new FrameSeries(FrameRecordersColumns, Capacity);
            unmarked.TryAdd(Frame(1), false);
            var report = new NumberReport();

            MeasureReport.Add(report, SituationResult.Measured(Name, new[] { Run(1, 2), unmarked }, Marked, 0, 0));

            Assert.IsFalse(report.TryGetNumber(Name, Marked + " alone, frame time, median, ms", out _));
            Assert.That(report.Lines(null), Has.Some.Contains("could not be told apart"));
        }

        [Test]
        public void Add_CounterThisUnityLacks_IsNotAvailableAndTheOthersAre()
        {
            var series = new FrameSeries(FrameRecordersColumns, Capacity);
            var frame = Frame(3);
            frame[(int)FrameColumn.DrawCalls] = double.NaN;
            series.TryAdd(frame, true);
            var report = new NumberReport();

            MeasureReport.Add(report, SituationResult.Measured(Name, new[] { series }, null, 0, 0));

            AssertNumber(report, "draw calls, median, count", null);
            AssertNumber(report, "frame time, median, ms", 3);
        }

        [Test]
        public void Add_FailedSituation_WritesTheReasonAndNoNumber()
        {
            var report = new NumberReport();

            MeasureReport.Add(report, SituationResult.Failed(Name, "no such move was found"));

            var lines = report.Lines(null);
            Assert.That(lines, Has.Some.Contains("no such move was found"));
            Assert.IsFalse(report.TryGetNumber(Name, MeasureReport.CountedFrames, out _));
        }

        [Test]
        public void AddBatcher_EarlierFileInTheOtherState_Warns()
        {
            // The line of a file made before the project's switch went off.
            var earlier = new NumberReport();
            earlier.AddFact(MeasureReport.BatcherFact, "on in the project; the sections that name it were measured the other way");

            var text = SecondFile(earlier, false);

            StringAssert.Contains("SRP Batcher: off in the project", text);
            StringAssert.Contains("careful: the earlier file has another SRP Batcher (on in the project", text);
        }

        [Test]
        public void AddBatcher_EarlierFileDoesNotSay_Warns()
        {
            StringAssert.Contains("another SRP Batcher (not available)", SecondFile(new NumberReport(), false));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AddBatcher_EarlierFileInTheSameState_DoesNotWarn(bool isOn)
        {
            var earlier = new NumberReport();
            MeasureReport.AddBatcher(earlier, isOn);

            var text = SecondFile(earlier, isOn);

            StringAssert.Contains("compared with: the file of", text);
            StringAssert.DoesNotContain("careful", text);
        }

        [Test]
        public void Choose_TwoLevelsWithTheMostParts_IsTheEarlierOne()
        {
            Assert.AreEqual(2, BusiestLevel.Choose(new[] { 5, 8, 8, 3 }));
            Assert.Throws<ArgumentException>(() => BusiestLevel.Choose(Array.Empty<int>()));
        }

        [Test]
        public void Problems_Defaults_AreNone()
        {
            var settings = ScriptableObject.CreateInstance<MeasureSettings>();
            try
            {
                CollectionAssert.IsEmpty(settings.Problems());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Problems_ValuesThatCannotBeUsed_AreNamed()
        {
            var settings = ScriptableObject.CreateInstance<MeasureSettings>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"countedRepeats\":0,\"outputFolder\":\" \",\"stillFrames\":999999}", settings);

                var problems = settings.Problems();

                Assert.That(problems, Has.Some.Contains("Counted Repeats"));
                Assert.That(problems, Has.Some.Contains("Output Folder"));
                Assert.That(problems, Has.Some.Contains("Max Counted Frames"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        // What is written for a run with the batcher in this state, after earlier.
        private static string SecondFile(NumberReport earlier, bool isOn)
        {
            var folder = Path.Combine(Path.GetTempPath(), "GateRushMeasureReport" + Guid.NewGuid().ToString("N"));
            var now = new DateTime(2030, 1, 2, 3, 4, 5);
            try
            {
                var report = new NumberReport();
                MeasureReport.AddBatcher(report, isOn);
                var isFirstWritten = NumberReport.TryWrite(earlier, folder, "run-", "latest.txt", now, out _, out _);
                var isSecondWritten = NumberReport.TryWrite(report, folder, "run-", "latest.txt", now.AddMinutes(1), out var path, out _);

                Assert.IsTrue(isFirstWritten);
                Assert.IsTrue(isSecondWritten);
                return File.ReadAllText(path);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private static readonly int FrameRecordersColumns = Enum.GetValues(typeof(FrameColumn)).Length;

        // Frames of these times, the last one marked.
        private static FrameSeries Run(params double[] times)
        {
            var series = new FrameSeries(FrameRecordersColumns, Capacity);
            for (var i = 0; i < times.Length; i++)
            {
                series.TryAdd(Frame(times[i]), i == times.Length - 1);
            }

            return series;
        }

        private static double[] Frame(double time)
        {
            var frame = new double[FrameRecordersColumns];
            frame[(int)FrameColumn.FrameTime] = time;
            return frame;
        }

        private static void AssertNumber(NumberReport report, string name, double? expected)
        {
            Assert.IsTrue(report.TryGetNumber(Name, name, out var value), name);
            Assert.AreEqual(expected, value, name);
        }
    }

    /// <summary>
    /// Covers what Module 52's Build Web And Save Sizes writes
    /// (<see cref="BuildSizesReport"/>).
    /// </summary>
    public class BuildSizesReportTests
    {
        [Test]
        public void Largest_PartsOfOneAsset_AreAddedUpAndTheLargestComeFirst()
        {
            var largest = BuildSizesReport.Largest(
                new[] { Size("b.png", 5), Size("a.png", 4), Size("a.png", 4), Size("c.png", 1), Size(string.Empty, 5) }, 3);

            CollectionAssert.AreEqual(
                new[] { Size("a.png", 8), Size(BuildSizesReport.NoSource, 5), Size("b.png", 5) }, largest);
        }

        [Test]
        public void Add_Files_GivesTheirSumBesideUnitysOwnTotal()
        {
            var report = new NumberReport();

            BuildSizesReport.Add(report, new[] { Size("index.html", 10), Size("Build/Web.data.br", 90) }, 120, new[] { Size("a.png", 1) }, 1);

            report.TryGetNumber(BuildSizesReport.TotalsSection, "all output files, bytes", out var total);
            report.TryGetNumber(BuildSizesReport.TotalsSection, "the build report's own total, bytes", out var unitys);
            Assert.AreEqual(100, total);
            Assert.AreEqual(120, unitys);
            Assert.IsTrue(report.TryGetNumber(BuildSizesReport.FilesSection, "Build/Web.data.br", out _));
        }

        [Test]
        public void Add_NoPackedAsset_SaysWhy()
        {
            var report = new NumberReport();

            BuildSizesReport.Add(report, new[] { Size("index.html", 10) }, 10, Enumerable.Empty<KeyValuePair<string, long>>(), 1);

            Assert.That(report.Lines(null), Has.Some.Contains("lists no asset"));
        }

        private static KeyValuePair<string, long> Size(string path, long bytes) => new KeyValuePair<string, long>(path, bytes);
    }
}
