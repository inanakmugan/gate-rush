using System;
using GateRush.Capture.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>The lines of Capture All Screens' latest/index.txt.</summary>
    public sealed class CaptureIndexTests
    {
        private static readonly DateTime Time = new DateTime(2026, 12, 21, 18, 30, 5);

        [Test]
        public void Lines_ImagesThenResolutionTimeAndSkipped()
        {
            var saved = new[]
            {
                new CaptureShot("01_01_home_new_player", CaptureScene.FrontEnd, 0, "Home for a new player"),
                new CaptureShot("05_01_board_campaign_level_12", CaptureScene.Level, 12, "Campaign level 12 at its start")
            };
            var skipped = new[] { new SkippedCapture("04_13_purchase_failed", "never opened") };

            var lines = CaptureIndex.Lines(saved, skipped, 1080, 1920, Time);

            CollectionAssert.AreEqual(
                new[]
                {
                    "01_01_home_new_player.png | Front end | level - | Home for a new player",
                    "05_01_board_campaign_level_12.png | Level | level 12 | Campaign level 12 at its start",
                    string.Empty,
                    "Game view: 1080x1920",
                    "Captured: 2026-12-21 18:30:05",
                    string.Empty,
                    "Skipped (1):",
                    "- 04_13_purchase_failed: never opened"
                },
                lines);
        }

        [Test]
        public void Lines_NothingSkipped_SaysNone()
        {
            var saved = new[] { new CaptureShot("07_01_block_held", CaptureScene.Level, 12, "A block held") };

            var lines = CaptureIndex.Lines(saved, Array.Empty<SkippedCapture>(), 720, 1280, Time);

            Assert.AreEqual("07_01_block_held.png | Level | level 12 | A block held", lines[0]);
            Assert.AreEqual("Skipped: none", lines[lines.Count - 1]);
        }

        [Test]
        public void Lines_NoImages_StillResolutionAndTime()
        {
            var lines = CaptureIndex.Lines(Array.Empty<CaptureShot>(), Array.Empty<SkippedCapture>(), 1, 2, Time);

            CollectionAssert.Contains(lines, "Game view: 1x2");
            CollectionAssert.Contains(lines, "Captured: 2026-12-21 18:30:05");
        }

        [Test]
        public void Lines_NullSaved_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CaptureIndex.Lines(null, Array.Empty<SkippedCapture>(), 1, 2, Time));
        }
    }
}
