using System;
using GateRush.Runtime;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 51's <see cref="BroomSweep"/>: one crossing from margin
    /// to margin in the same time whatever the board's width, hit times that
    /// lie on its own line, strokes that start and end level, and a fade over
    /// the last margin only.
    /// </summary>
    public class BroomSweepTests
    {
        private const float Tolerance = 1e-4f;
        private const float Margin = 1f;
        private const float Seconds = 0.8f;
        private const int Strokes = 3;
        private const float Height = 0.35f;
        private const float Tilt = 14f;

        private static BroomSweep Sweep(float width) => new BroomSweep(width, Margin, Seconds, Strokes, Height, Tilt);

        [TestCase(3f)]
        [TestCase(12f)]
        public void XAt_NarrowOrWideBoard_CrossesMarginToMarginInTheConfiguredTime(float width)
        {
            var sweep = Sweep(width);

            Assert.AreEqual(Seconds, sweep.Seconds);
            Assert.AreEqual(-Margin, sweep.XAt(0f), Tolerance);
            Assert.AreEqual(width * 0.5f, sweep.XAt(Seconds * 0.5f), Tolerance, "the board's middle halfway");
            Assert.AreEqual(width + Margin, sweep.XAt(Seconds), Tolerance);
        }

        [TestCase(3f)]
        [TestCase(12f)]
        public void HitSeconds_AColumn_IsWhenTheLineIsThereAndBeforeTheEnd(float width)
        {
            var sweep = Sweep(width);

            for (var center = 0.5f; center < width; center += 0.5f)
            {
                var time = sweep.HitSeconds(center);

                Assert.AreEqual(center, sweep.XAt(time), Tolerance);
                Assert.That(time, Is.GreaterThan(0f).And.LessThan(Seconds));
            }
        }

        [Test]
        public void LiftAndTilt_AtTheEnds_AreLevelAndInBetweenStayWithinTheirReach()
        {
            var sweep = Sweep(6f);
            var highest = 0f;
            var steepest = 0f;
            for (var time = 0f; time <= Seconds; time += 0.005f)
            {
                Assert.That(sweep.LiftAt(time), Is.InRange(-Tolerance, Height + Tolerance));
                highest = Math.Max(highest, sweep.LiftAt(time));
                steepest = Math.Max(steepest, Math.Abs(sweep.TiltAt(time)));
            }

            Assert.AreEqual(Height, highest, 0.01f, "a stroke reaches its height");
            Assert.AreEqual(Tilt, steepest, 0.5f, "and its tilt");
            Assert.AreEqual(0f, sweep.LiftAt(0f), Tolerance);
            Assert.AreEqual(0f, sweep.LiftAt(Seconds), Tolerance);
            Assert.AreEqual(0f, sweep.TiltAt(Seconds), 0.01f);
        }

        [Test]
        public void OpacityAt_IsFullOverTheBoardAndFadesOverTheLastMargin()
        {
            const float width = 6f;
            var sweep = Sweep(width);

            Assert.AreEqual(1f, sweep.OpacityAt(0f), Tolerance);
            Assert.AreEqual(1f, sweep.OpacityAt(sweep.HitSeconds(width - 0.5f)), Tolerance, "over the last column");
            Assert.AreEqual(0.5f, sweep.OpacityAt(sweep.HitSeconds(width + Margin * 0.5f)), Tolerance, "halfway through the margin");
            Assert.AreEqual(0f, sweep.OpacityAt(Seconds), Tolerance);
        }

        [TestCase(0f, 1f, 1f)]
        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, 1f, 0f)]
        public void Constructor_NoWidthMarginOrTime_Throws(float width, float margin, float seconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BroomSweep(width, margin, seconds, Strokes, Height, Tilt));
        }
    }
}
