using GateRush.Runtime;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="PlayerPresence"/>: the player is away
    /// after lost focus or a pause and here again after focus, the pause's end
    /// or a press, whichever the browser reports, in any order.
    /// </summary>
    public class PlayerPresenceTests
    {
        [Test]
        public void IsAway_BeforeAnyReport_IsFalse()
        {
            Assert.IsFalse(new PlayerPresence().IsAway);
        }

        [Test]
        public void ReportFocus_LostThenBack_IsAwayOnlyBetween()
        {
            var presence = new PlayerPresence();

            presence.ReportFocus(false);
            var whileLost = presence.IsAway;
            presence.ReportFocus(true);

            Assert.IsTrue(whileLost);
            Assert.IsFalse(presence.IsAway);
        }

        [Test]
        public void ReportPause_PausedThenOver_IsAwayOnlyBetween()
        {
            var presence = new PlayerPresence();

            presence.ReportPause(true);
            var whilePaused = presence.IsAway;
            presence.ReportPause(false);

            Assert.IsTrue(whilePaused);
            Assert.IsFalse(presence.IsAway);
        }

        [Test]
        public void ReportPress_FocusLostAndNeverReportedBack_IsHereAgain()
        {
            // A browser that reports the loss but not the return must not
            // hold the countdown for the rest of the level.
            var presence = new PlayerPresence();
            presence.ReportFocus(false);

            presence.ReportPress();

            Assert.IsFalse(presence.IsAway);
        }

        [Test]
        public void ReportFocus_BackWithThePausesEndNeverReported_IsHereAgain()
        {
            var presence = new PlayerPresence();
            presence.ReportFocus(false);
            presence.ReportPause(true);

            presence.ReportFocus(true);

            Assert.IsFalse(presence.IsAway);
        }

        [Test]
        public void ReportFocus_LostAfterAPress_IsAwayAgain()
        {
            var presence = new PlayerPresence();
            presence.ReportFocus(false);
            presence.ReportPress();

            presence.ReportFocus(false);

            Assert.IsTrue(presence.IsAway);
        }
    }
}
