using GateRush.Runtime;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="FirstDrawnFrame"/> (Module 52): the page is told once,
    /// and only after a whole frame with the first screen.
    /// </summary>
    public class FirstDrawnFrameTests
    {
        [Test]
        public void HasJustBeenDrawn_FirstFrame_IsFalse()
        {
            var first = new FirstDrawnFrame();

            Assert.IsFalse(first.HasJustBeenDrawn(1));
        }

        [Test]
        public void HasJustBeenDrawn_AskedAgainInTheFirstFrame_IsFalse()
        {
            var first = new FirstDrawnFrame();
            first.HasJustBeenDrawn(1);

            var second = first.HasJustBeenDrawn(1);

            Assert.IsFalse(second);
        }

        [Test]
        public void HasJustBeenDrawn_LaterFrames_IsTrueOnceInTheFrameAfterTheFirst()
        {
            var first = new FirstDrawnFrame();

            var answers = new[]
            {
                first.HasJustBeenDrawn(7), first.HasJustBeenDrawn(8), first.HasJustBeenDrawn(9), first.HasJustBeenDrawn(10)
            };

            CollectionAssert.AreEqual(new[] { false, true, false, false }, answers);
        }
    }
}
