using System;
using GateRush.Runtime;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="ThemePick"/> (Module 50): the theme follows the
    /// paintings' start levels, at each start and on the level before it; a
    /// level outside the campaign takes the first theme and the front end
    /// after the campaign the last; and a level's theme depends on its number
    /// alone, so it is the same in the campaign and in free play.
    /// </summary>
    public class ThemePickTests
    {
        // The spec's starts: day at 1, sunset at 11, night at 21.
        private static readonly int[] Starts = { 1, 11, 21 };

        [TestCase(1, TestThemes.Day)]
        [TestCase(10, TestThemes.Day)]
        [TestCase(11, TestThemes.Sunset)]
        [TestCase(20, TestThemes.Sunset)]
        [TestCase(21, TestThemes.Night)]
        [TestCase(30, TestThemes.Night)]
        public void IndexAt_CampaignLevel_IsTheLastThemeStartedByThen(int level, int expected)
        {
            var index = ThemePick.IndexAt(Starts, level);

            Assert.AreEqual(expected, index);
        }

        [Test]
        public void IndexAt_BelowEveryStart_IsTheFirst()
        {
            var index = ThemePick.IndexAt(Starts, 0);

            Assert.AreEqual(TestThemes.Day, index);
        }

        [Test]
        public void IndexAt_NoStart_Throws()
        {
            Assert.Throws<ArgumentException>(() => ThemePick.IndexAt(Array.Empty<int>(), 1));
        }

        [Test]
        public void ForLevel_LevelOutsideTheCampaign_IsTheFirst()
        {
            var index = ThemePick.ForLevel(Starts, null);

            Assert.AreEqual(TestThemes.Day, index);
        }

        [Test]
        public void ForCampaignPosition_CampaignOver_IsTheLast()
        {
            var index = ThemePick.ForCampaignPosition(Starts, null);

            Assert.AreEqual(TestThemes.Night, index);
        }

        [Test]
        public void ForLevel_EveryCampaignLevel_IsTheThemeTheFrontEndShowsAtThatPosition()
        {
            for (var level = 1; level <= 30; level++)
            {
                var played = ThemePick.ForLevel(Starts, level);

                Assert.AreEqual(ThemePick.ForCampaignPosition(Starts, level), played, $"level {level}");
            }
        }
    }
}
