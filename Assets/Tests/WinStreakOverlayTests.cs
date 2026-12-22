using GateRush.UI;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="WinStreakOverlay.LadderHeight"/> (Module 50): the
    /// ladder is as tall as its rows and the spacing between them, nothing
    /// with no row, and never taller than its largest height, past which it
    /// scrolls.
    /// </summary>
    public class WinStreakOverlayTests
    {
        private const float RowHeight = 100f;
        private const float Spacing = 10f;
        private const float Max = 1000f;

        [Test]
        public void LadderHeight_NoRow_IsNothing()
        {
            var height = WinStreakOverlay.LadderHeight(0, RowHeight, Spacing, Max);

            Assert.AreEqual(0f, height);
        }

        [TestCase(1, 100f)]
        [TestCase(3, 320f)]
        public void LadderHeight_FewRows_IsTheRowsAndTheSpacingBetweenThem(int count, float expected)
        {
            var height = WinStreakOverlay.LadderHeight(count, RowHeight, Spacing, Max);

            Assert.AreEqual(expected, height);
        }

        [Test]
        public void LadderHeight_MoreRowsThanFit_IsTheLargestHeight()
        {
            var height = WinStreakOverlay.LadderHeight(20, RowHeight, Spacing, Max);

            Assert.AreEqual(Max, height);
        }
    }
}
