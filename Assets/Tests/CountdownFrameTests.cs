using System;
using GateRush.Core;
using GateRush.Runtime;
using NUnit.Framework;
using static GateRush.Tests.Fixture;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="CountdownFrame"/>, and a countdown that
    /// runs on it: an ordinary frame counts whole, a frame as long as an
    /// interruption takes no more than the most one frame may, and a held run
    /// loses nothing and so passes no second that would sound a tick.
    /// </summary>
    public class CountdownFrameTests
    {
        private const float MaxSeconds = 0.25f;
        private const float OrdinaryFrame = 0.016f;
        private const float InterruptionSeconds = 90f;
        private const float Budget = 5.1f;
        private const int TickFromSeconds = 10;

        [Test]
        public void Take_OrdinaryFrame_IsTheWholeFrame()
        {
            var taken = CountdownFrame.Take(OrdinaryFrame, MaxSeconds);

            Assert.AreEqual(OrdinaryFrame, taken);
        }

        [Test]
        public void Take_FrameAsLongAsAnInterruption_IsTheMost()
        {
            var taken = CountdownFrame.Take(InterruptionSeconds, MaxSeconds);

            Assert.AreEqual(MaxSeconds, taken);
        }

        [Test]
        public void Take_MostNotAboveZero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CountdownFrame.Take(OrdinaryFrame, 0f));
        }

        [Test]
        public void Tick_FirstFrameAfterAnInterruption_TakesNoMoreThanTheMostAndDoesNotLose()
        {
            var run = Run();

            run.Tick(CountdownFrame.Take(InterruptionSeconds, MaxSeconds));

            Assert.AreEqual(Budget - MaxSeconds, run.Countdown.RemainingSeconds, 1e-4f);
            Assert.AreEqual(LevelOutcome.None, run.Outcome);
        }

        [Test]
        public void Tick_HeldWhileAway_LosesNothingAndPassesNoTickingSecond()
        {
            var run = Run();
            var before = run.Countdown.WholeSecondsRemaining;

            for (var i = 0; i < 100; i++)
            {
                run.Tick(MaxSeconds, isTimeHeld: true);
            }

            var after = run.Countdown.WholeSecondsRemaining;
            Assert.AreEqual(Budget, run.Countdown.RemainingSeconds);
            Assert.IsFalse(TimerTicks.ShouldTick(before, after, TickFromSeconds));
        }

        private static LevelRun Run()
        {
            var level = Ctx(3, 1, new[] { Block(1, new Coord(0, 0)) }, new[] { Gate(1, BoardEdge.Left, 0, 1, BlockColor.Red) });
            var run = new LevelRun(new LevelSession(level), new Countdown(Budget));
            run.Start();
            return run;
        }
    }
}
