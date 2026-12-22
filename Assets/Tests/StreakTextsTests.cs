using System;
using GateRush.Meta;
using GateRush.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 37's <see cref="StreakTexts"/>, formatting only: the wins
    /// under each marker (Module 50); the streak's count; the current and
    /// best streaks; the ladder's wins, rewards and states; the Streak
    /// Reward headline and prize lines, a locked joker's with the level it
    /// opens at (Module 43); and every text from the config.
    /// </summary>
    public class StreakTextsTests
    {
        private UiConfig config;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
        }

        [Test]
        public void MarkerWins_DefaultFormat_IsTheBareNumber()
        {
            var text = StreakTexts.MarkerWins(10, config);

            Assert.AreEqual("10", text);
        }

        [Test]
        public void MarkerWins_ConfigFormat_IsUsed()
        {
            SetString("markerWinsFormat", "{0} wins");

            var text = StreakTexts.MarkerWins(3, config);

            Assert.AreEqual("3 wins", text);
        }

        [Test]
        public void StreakCount_Streak_UsesTheStreakCountFormat()
        {
            SetString("streakCountFormat", "{0}!");

            var text = StreakTexts.StreakCount(4, config);

            Assert.AreEqual("4!", text);
        }

        [Test]
        public void CurrentStreak_Streak_ReadsStreakN()
        {
            var text = StreakTexts.CurrentStreak(4, config);

            Assert.AreEqual("Streak: 4", text);
        }

        [Test]
        public void BestStreak_Best_ReadsBestN()
        {
            var text = StreakTexts.BestStreak(7, config);

            Assert.AreEqual("Best: 7", text);
        }

        [Test]
        public void LadderWins_Wins_ReadsNWins()
        {
            var text = StreakTexts.LadderWins(3, config);

            Assert.AreEqual("3 wins", text);
        }

        [Test]
        public void LadderReward_CountOfOne_StillShowsTheCount()
        {
            var text = StreakTexts.LadderReward(new StreakReward(3, JokerKind.Clock, 1), config);

            Assert.AreEqual("Clock x1", text);
        }

        [TestCase(StreakRewardState.Collected, "Collected")]
        [TestCase(StreakRewardState.Next, "Next")]
        [TestCase(StreakRewardState.Ahead, "")]
        public void LadderState_State_IsItsLabel(StreakRewardState state, string expected)
        {
            var text = StreakTexts.LadderState(state, config);

            Assert.AreEqual(expected, text);
        }

        [Test]
        public void RewardHeadline_LatestStreak_ReadsNWinsInARow()
        {
            var text = StreakTexts.RewardHeadline(5, config);

            Assert.AreEqual("5 wins in a row!", text);
        }

        [Test]
        public void Prize_MergedCount_ReadsPlusCountAndName()
        {
            var text = StreakTexts.Prize(new JokerPrize(JokerKind.Clock, 2), config);

            Assert.AreEqual("+2 Clock", text);
        }

        [Test]
        public void Prize_NullConfig_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => StreakTexts.Prize(new JokerPrize(JokerKind.Clock, 1), null));
        }

        [Test]
        public void LockedPrize_DefaultFormat_ReadsTheLevelItOpensAt()
        {
            var text = StreakTexts.LockedPrize(new JokerPrize(JokerKind.Rocket, 1), 10, config);

            Assert.AreEqual("+1 Rocket, opens at Level 10", text);
        }

        [Test]
        public void LockedPrize_OwnFormatAndName_AreUsed()
        {
            SetString("lockedPrizeFormat", "{1} x{0} (Lv {2})");
            SetString("broomName", "Sweeper");

            var text = StreakTexts.LockedPrize(new JokerPrize(JokerKind.Broom, 2), 15, config);

            Assert.AreEqual("Sweeper x2 (Lv 15)", text);
        }

        [Test]
        public void LockedPrize_NullConfig_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => StreakTexts.LockedPrize(new JokerPrize(JokerKind.Clock, 1), 5, null));
        }

        private void SetString(string field, string value)
        {
            var serialized = new SerializedObject(config);
            var property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"UiConfig has no serialized field '{field}'.");
            property.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
