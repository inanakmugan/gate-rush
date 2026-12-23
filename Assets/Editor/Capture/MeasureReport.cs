using System;
using System.Collections.Generic;

namespace GateRush.Capture.Editor
{
    /// <summary>What one situation of Measure Performance came to.</summary>
    public sealed class SituationResult
    {
        private SituationResult(string name, string problem)
        {
            Name = name;
            Problem = problem;
        }

        /// <summary>The situation, the section's name in the file.</summary>
        public string Name { get; }

        /// <summary>Why it could not be measured; null when it was.</summary>
        public string Problem { get; }

        /// <summary>The counted frames, one series per counted run.</summary>
        public IReadOnlyList<FrameSeries> Runs { get; private set; } = Array.Empty<FrameSeries>();

        /// <summary>What the marked frame is, reported on its own; null when the situation has none.</summary>
        public string MarkedFrame { get; private set; }

        /// <summary>The scene's active game objects after the last run.</summary>
        public int ActiveObjects { get; private set; }

        /// <summary>The scene's game objects after the last run, the inactive ones too.</summary>
        public int AllObjects { get; private set; }

        /// <summary>A measured situation.</summary>
        public static SituationResult Measured(
            string name, IReadOnlyList<FrameSeries> runs, string markedFrame, int activeObjects, int allObjects) =>
            new SituationResult(name, null)
            {
                Runs = runs ?? throw new ArgumentNullException(nameof(runs)),
                MarkedFrame = markedFrame,
                ActiveObjects = activeObjects,
                AllObjects = allObjects
            };

        /// <summary>A situation that could not be measured, for <paramref name="problem"/>.</summary>
        public static SituationResult Failed(string name, string problem) =>
            new SituationResult(name, problem ?? throw new ArgumentNullException(nameof(problem)));
    }

    /// <summary>Writes the situations of Measure Performance into a <see cref="NumberReport"/> (Module 52).</summary>
    public static class MeasureReport
    {
        /// <summary>The number of frames a section's numbers come from.</summary>
        public const string CountedFrames = "counted frames";

        private static readonly (FrameColumn Column, string Name, string Unit)[] Columns =
        {
            (FrameColumn.FrameTime, "frame time", "ms"),
            (FrameColumn.Wait, "wait left out of the frame time", "ms"),
            (FrameColumn.MainThread, "main thread time as Unity counts it", "ms"),
            (FrameColumn.Garbage, "garbage per frame", "bytes"),
            (FrameColumn.DrawCalls, "draw calls", "count"),
            (FrameColumn.SetPassCalls, "SetPass calls", "count")
        };

        /// <summary>The fact that says how the project draws, on which every section that does not name the SRP Batcher depends.</summary>
        public const string BatcherFact = "SRP Batcher";

        /// <summary>
        /// Adds how the SRP Batcher stands in the project (Module 53), as a
        /// condition: a section keeps its name when the project's switch
        /// changes, so against a file made in the other state, or one that
        /// does not say, the changes come with a warning.
        /// </summary>
        /// <param name="report">The file's numbers.</param>
        /// <param name="isOn">Whether the project draws with it on.</param>
        public static void AddBatcher(NumberReport report, bool isOn)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            // The older files have these very words; another wording would
            // warn between two files made in the same state.
            report.AddCondition(
                BatcherFact, $"{OnOrOff(isOn)} in the project; the sections that name it were measured the other way");
        }

        /// <summary>How the file writes a switch's state.</summary>
        public static string OnOrOff(bool isOn) => isOn ? "on" : "off";

        /// <summary>Adds a section for <paramref name="result"/>.</summary>
        public static void Add(NumberReport report, SituationResult result)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            report.AddSection(result.Name);
            if (result.Problem != null)
            {
                report.AddNote($"{NumberReport.NotAvailable}, because {result.Problem}");
                return;
            }

            report.AddNumber("counted runs", result.Runs.Count);
            report.AddNumber(CountedFrames, Pooled(result.Runs, 0, false).Count);
            foreach (var (column, name, unit) in Columns)
            {
                var values = Pooled(result.Runs, (int)column, false);
                report.AddNumber($"{name}, median, {unit}", FrameStatistics.Median(values));
                report.AddNumber($"{name}, worst frame, {unit}", FrameStatistics.Worst(values));
                if (column == FrameColumn.FrameTime || column == FrameColumn.Garbage)
                {
                    report.AddNumber($"{name}, median of each run's worst frame, {unit}", MedianOfWorst(result.Runs, (int)column));
                }
            }

            report.AddNumber("active objects, count", result.ActiveObjects);
            report.AddNumber("all objects, count", result.AllObjects);
            if (result.MarkedFrame != null)
            {
                AddMarkedFrame(report, result);
            }
        }

        // The frame the work was done in, by itself. Each run has exactly one;
        // anything else means it was not told apart, and nothing is claimed.
        private static void AddMarkedFrame(NumberReport report, SituationResult result)
        {
            foreach (var run in result.Runs)
            {
                if (run.Values((int)FrameColumn.FrameTime, true).Count != 1)
                {
                    report.AddNote($"{result.MarkedFrame} could not be told apart from the others, so it is left out");
                    return;
                }
            }

            report.AddNumber($"{result.MarkedFrame} alone, {CountedFrames}", result.Runs.Count);
            foreach (var (column, name, unit) in Columns)
            {
                var values = Pooled(result.Runs, (int)column, true);
                report.AddNumber($"{result.MarkedFrame} alone, {name}, median, {unit}", FrameStatistics.Median(values));
                report.AddNumber($"{result.MarkedFrame} alone, {name}, worst, {unit}", FrameStatistics.Worst(values));
            }
        }

        private static double? MedianOfWorst(IReadOnlyList<FrameSeries> runs, int column)
        {
            var worst = new List<double>();
            foreach (var run in runs)
            {
                var value = FrameStatistics.Worst(Pooled(new[] { run }, column, false));
                if (value.HasValue)
                {
                    worst.Add(value.Value);
                }
            }

            return FrameStatistics.Median(worst);
        }

        // Every run's frames together; none when the counter did not exist,
        // which reads as not a number.
        private static IReadOnlyList<double> Pooled(IReadOnlyList<FrameSeries> runs, int column, bool markedOnly)
        {
            var values = new List<double>();
            foreach (var run in runs)
            {
                foreach (var value in run.Values(column, markedOnly))
                {
                    if (double.IsNaN(value))
                    {
                        return Array.Empty<double>();
                    }

                    values.Add(value);
                }
            }

            return values;
        }
    }
}
