using System;
using System.Collections.Generic;
using System.Globalization;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The lines of latest/index.txt: one line per saved image (file name,
    /// front end or level, level number, what it shows), then the Game view
    /// resolution, the date and time of the run, and every skipped image with
    /// its reason. Pure text; the runner writes it.
    /// </summary>
    public static class CaptureIndex
    {
        /// <summary>The index file's name in latest/.</summary>
        public const string FileName = "index.txt";

        /// <summary>The level column of an image that shows no level.</summary>
        public const string NoLevel = "-";

        /// <summary>The date and time format of the run line.</summary>
        public const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        /// <summary>Every line of index.txt, in order.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="saved"/> or <paramref name="skipped"/> is null.</exception>
        public static IReadOnlyList<string> Lines(
            IReadOnlyList<CaptureShot> saved, IReadOnlyList<SkippedCapture> skipped, int width, int height, DateTime time)
        {
            if (saved == null)
            {
                throw new ArgumentNullException(nameof(saved));
            }

            if (skipped == null)
            {
                throw new ArgumentNullException(nameof(skipped));
            }

            var lines = new List<string>(saved.Count + skipped.Count + 6);
            foreach (var shot in saved)
            {
                lines.Add(ImageLine(shot));
            }

            lines.Add(string.Empty);
            lines.Add(ResolutionLine(width, height));
            lines.Add(TimeLine(time));
            lines.Add(string.Empty);
            lines.AddRange(SkippedLines(skipped));
            return lines;
        }

        /// <summary>"05_01_board_campaign_level_12.png | Level | level 12 | Campaign level 12 at its start".</summary>
        public static string ImageLine(CaptureShot shot) =>
            string.Format(
                CultureInfo.InvariantCulture, "{0} | {1} | level {2} | {3}", shot.FileName, SceneText(shot.Scene), LevelText(shot.Level), shot.State);

        /// <summary>"Game view: 1080x1920".</summary>
        public static string ResolutionLine(int width, int height) =>
            string.Format(CultureInfo.InvariantCulture, "Game view: {0}x{1}", width, height);

        /// <summary>"Captured: 2026-12-21 18:30:05".</summary>
        public static string TimeLine(DateTime time) => "Captured: " + time.ToString(TimeFormat, CultureInfo.InvariantCulture);

        /// <summary>"Skipped: none", or "Skipped (n):" and one "- name: reason" line each.</summary>
        public static IReadOnlyList<string> SkippedLines(IReadOnlyList<SkippedCapture> skipped)
        {
            if (skipped.Count == 0)
            {
                return new[] { "Skipped: none" };
            }

            var lines = new List<string>(skipped.Count + 1)
            {
                string.Format(CultureInfo.InvariantCulture, "Skipped ({0}):", skipped.Count)
            };
            foreach (var entry in skipped)
            {
                lines.Add(SkippedLine(entry));
            }

            return lines;
        }

        /// <summary>"- 04_13_purchase_failed: the reason".</summary>
        public static string SkippedLine(SkippedCapture entry) => "- " + entry.Name + ": " + entry.Reason;

        /// <summary>"Front end" or "Level".</summary>
        public static string SceneText(CaptureScene scene) => scene == CaptureScene.FrontEnd ? "Front end" : "Level";

        private static string LevelText(int level) => level > 0 ? level.ToString(CultureInfo.InvariantCulture) : NoLevel;
    }
}
