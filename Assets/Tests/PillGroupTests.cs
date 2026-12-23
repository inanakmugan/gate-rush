using System;
using GateRush.UI;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="PillGroup"/>'s rules (Module 50): an icon and its
    /// text are centred together as one group for any width, a hidden icon
    /// or an empty text drops the gap, a fitted pill takes the group plus its
    /// padding and is never narrower than it is high, and the width is
    /// measured with every digit at the widest so the group stands still.
    /// </summary>
    public class PillGroupTests
    {
        private const float Gap = 8f;
        private const float Padding = 18f;
        private const float PillHeight = 48f;
        private const float FixedWidth = 336f;
        private const float Tolerance = 1e-4f;

        [TestCase(36f, 20f)]
        [TestCase(36f, 61f)]
        [TestCase(76f, 140f)]
        public void Layout_IconAndText_AreCentredTogether(float iconWidth, float textWidth)
        {
            var layout = PillGroup.Layout(iconWidth, Gap, textWidth, PillHeight, Padding, false, FixedWidth);

            var groupRight = layout.TextLeft + textWidth;
            Assert.AreEqual(0f, layout.IconLeft + groupRight, Tolerance, "as far left of the centre as right of it");
            Assert.AreEqual(layout.IconLeft + iconWidth + Gap, layout.TextLeft, Tolerance, "the text the gap beside the icon");
            Assert.AreEqual(iconWidth + Gap + textWidth, layout.GroupWidth, Tolerance);
        }

        [Test]
        public void Layout_HiddenIcon_CentresTheTextAloneWithNoGap()
        {
            const float textWidth = 70f;

            var layout = PillGroup.Layout(0f, Gap, textWidth, PillHeight, Padding, false, FixedWidth);

            Assert.AreEqual(-textWidth / 2f, layout.TextLeft, Tolerance, "\"Lv 15\" is centred alone");
            Assert.AreEqual(textWidth, layout.GroupWidth, Tolerance, "no gap without an icon");
        }

        [Test]
        public void Layout_EmptyText_CentresTheIconAloneWithNoGap()
        {
            const float iconWidth = 36f;

            var layout = PillGroup.Layout(iconWidth, Gap, 0f, PillHeight, Padding, false, FixedWidth);

            Assert.AreEqual(-iconWidth / 2f, layout.IconLeft, Tolerance);
            Assert.AreEqual(iconWidth, layout.GroupWidth, Tolerance, "no gap without a text");
        }

        [Test]
        public void Layout_FitsPill_TakesTheGroupPlusThePaddingAtEachEnd()
        {
            const float iconWidth = 36f;
            const float textWidth = 61f;

            var layout = PillGroup.Layout(iconWidth, Gap, textWidth, PillHeight, Padding, true, FixedWidth);

            Assert.AreEqual(iconWidth + Gap + textWidth + 2f * Padding, layout.PillWidth, Tolerance);
        }

        [Test]
        public void Layout_FitsPillAroundANarrowGroup_IsNeverNarrowerThanItIsHigh()
        {
            var layout = PillGroup.Layout(0f, Gap, 4f, PillHeight, Padding, true, FixedWidth);

            Assert.AreEqual(PillHeight, layout.PillWidth, Tolerance);
        }

        [Test]
        public void Layout_DoesNotFitPill_KeepsTheCurrentWidth()
        {
            var layout = PillGroup.Layout(76f, Gap, 140f, PillHeight, Padding, false, FixedWidth);

            Assert.AreEqual(FixedWidth, layout.PillWidth, Tolerance);
        }

        [TestCase("1:05", '0', "0:00")]
        [TestCase("12:41", '8', "88:88")]
        [TestCase("1,250", '4', "4,444")]
        [TestCase("Lv 15", '0', "Lv 00")]
        [TestCase("", '0', "")]
        public void WithWidestDigits_Text_ReplacesEveryDigitAndNothingElse(string text, char widest, string expected)
        {
            var measured = PillGroup.WithWidestDigits(text, widest);

            Assert.AreEqual(expected, measured);
        }

        [Test]
        public void WithWidestDigits_TwoTimesOfOneLength_MeasureAsTheSameText()
        {
            var first = PillGroup.WithWidestDigits("1:11", '0');

            var second = PillGroup.WithWidestDigits("0:59", '0');

            Assert.AreEqual(first, second, "so the group does not move as the seconds change");
        }

        [Test]
        public void WithWidestDigits_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PillGroup.WithWidestDigits(null, '0'));
        }
    }
}
