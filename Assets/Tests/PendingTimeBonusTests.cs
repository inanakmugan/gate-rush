using System;
using GateRush.Runtime;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 51's <see cref="PendingTimeBonus"/>: the timer leaves out
    /// a joker's bonus until its block is hit; a presentation that ends
    /// without the hit gives it back; and a level that has ended, or a new
    /// attempt, shows nothing of it.
    /// </summary>
    public class PendingTimeBonusTests
    {
        private const float Remaining = 30f;

        [Test]
        public void Shown_WhileWaiting_LeavesTheBonusOutAndEachHitGivesItsPartBack()
        {
            var pending = new PendingTimeBonus();
            pending.Hold(12);

            Assert.AreEqual(Remaining - 12f, pending.Shown(Remaining));
            var first = pending.Take(5);
            Assert.AreEqual(5, first);
            Assert.AreEqual(Remaining - 7f, pending.Shown(Remaining));
            var second = pending.Take(7);
            Assert.AreEqual(7, second);
            Assert.AreEqual(Remaining, pending.Shown(Remaining));
        }

        [Test]
        public void Take_MoreThanWaits_GivesOnlyWhatWaits()
        {
            var pending = new PendingTimeBonus();
            pending.Hold(3);

            var taken = pending.Take(10);
            var again = pending.Take(10);

            Assert.AreEqual(3, taken);
            Assert.AreEqual(0, again, "nothing was held back, so nothing is announced");
        }

        [Test]
        public void Release_AfterASkippedHit_ShowsTheWholeTime()
        {
            var pending = new PendingTimeBonus();
            pending.Hold(5);

            pending.Release();

            Assert.AreEqual(Remaining, pending.Shown(Remaining));
            var taken = pending.Take(5);
            Assert.AreEqual(0, taken);
        }

        [Test]
        public void Silence_LevelEnded_NeverShowsWhatWaited()
        {
            var pending = new PendingTimeBonus();
            pending.Hold(5);

            pending.Silence();
            var taken = pending.Take(5);
            pending.Release();

            Assert.AreEqual(0, taken);
            Assert.AreEqual(Remaining - 5f, pending.Shown(Remaining), "the timer does not jump up behind the panel");
        }

        [Test]
        public void Clear_NewAttempt_ForgetsWhatWaitedAndTheSilence()
        {
            var pending = new PendingTimeBonus();
            pending.Hold(5);
            pending.Silence();

            pending.Clear();

            Assert.AreEqual(Remaining, pending.Shown(Remaining));
            pending.Hold(4);
            var taken = pending.Take(4);
            Assert.AreEqual(4, taken);
        }

        [Test]
        public void Shown_LessLeftThanWaits_IsZeroNotNegative()
        {
            var pending = new PendingTimeBonus();
            pending.Hold(5);

            Assert.AreEqual(0f, pending.Shown(2f));
        }

        [Test]
        public void ShowsAtOnce_AMoveThatDoesNotWin_ShowsTheWholeTime()
        {
            var pending = new PendingTimeBonus();

            var isShown = pending.ShowsAtOnce(5, isJoker: false, isSolved: false);

            Assert.IsTrue(isShown);
            Assert.AreEqual(Remaining, pending.Shown(Remaining));
        }

        [Test]
        public void ShowsAtOnce_TheWinningMove_IsNeverSeen()
        {
            // The bonus comes before the win is known to the timer, and the
            // win then silences what waited (Module 52).
            var pending = new PendingTimeBonus();

            var isShown = pending.ShowsAtOnce(5, isJoker: false, isSolved: true);
            pending.Silence();
            pending.Release();

            Assert.IsFalse(isShown);
            Assert.AreEqual(Remaining - 5f, pending.Shown(Remaining), "the timer does not jump up under the win");
        }

        [Test]
        public void ShowsAtOnce_AJoker_WaitsForItsHit()
        {
            var pending = new PendingTimeBonus();

            var isShown = pending.ShowsAtOnce(5, isJoker: true, isSolved: false);
            var taken = pending.Take(5);

            Assert.IsFalse(isShown);
            Assert.AreEqual(5, taken);
        }

        [Test]
        public void Hold_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PendingTimeBonus().Hold(-1));
        }
    }
}
