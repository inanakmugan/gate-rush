using System.Linq;
using GateRush.Runtime;
using GateRush.UI;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers what <see cref="ThemeDefaults"/> writes into the Runtime Config
    /// (Module 50): the link to the theme config and the floor's thin line,
    /// 0.035 cells, and the introduction cards' titles, glow, joker picture
    /// and sparkles, their texts left alone; and into the UI Config: the texts, ribbons and highlight
    /// Module 50 changed, every other value left alone. Each value is
    /// compared before it is written, so a second run changes nothing.
    /// </summary>
    public class ThemeDefaultsTests
    {
        private const string FloorUnderlayField = "floorUnderlayCells";
        private const string ThemeConfigField = "themeConfig";
        private const float FloorUnderlayCells = 0.035f;
        private const float OldFloorUnderlayCells = 0.2f;

        // How the Runtime Config's problems name the field.
        private const string FloorUnderlayName = "Floor Underlay";

        // The introduction cards before Module 50's last corrections: a title
        // with "!", a smaller joker picture, a fainter glow, fewer sparkles;
        // and a card text of the owner's, which the command leaves alone.
        private const string MechanicIntroductionsField = "mechanicIntroductions";
        private const string MechanicKeyField = "mechanic";
        private const string TitleField = "title";
        private const string TextField = "text";
        private const string NewJokerIconUnitsField = "newJokerIconUnits";
        private const string IntroGlowAlphaField = "introGlowAlpha";
        private const string IntroSparklesField = "introSparkles";
        private const string OldTitle = "Gates!";
        private const string OwnText = "A text of the owner's.";
        private const float OldNewJokerIconUnits = 200f;
        private const float OldGlowAlpha = 0.1f;

        private const string LargePackId = "gold_large";
        private const string OwnGoldHeader = "Coins";

        private RuntimeConfig runtime;
        private ThemeConfig themes;

        [SetUp]
        public void CreateConfigs()
        {
            runtime = ScriptableObject.CreateInstance<RuntimeConfig>();
            themes = TestThemes.CreateDefaults();
        }

        [TearDown]
        public void DestroyConfigs()
        {
            Object.DestroyImmediate(runtime);
            Object.DestroyImmediate(themes);
        }

        [Test]
        public void DefaultFloorUnderlayCells_IsTheSpecsThinLine()
        {
            Assert.AreEqual(FloorUnderlayCells, RuntimeConfig.DefaultFloorUnderlayCells);
        }

        [Test]
        public void WriteRuntime_OldFloorLine_WritesTheThinLineAndTheLink()
        {
            SetFloorUnderlay(OldFloorUnderlayCells);

            var isChanged = ThemeDefaults.WriteRuntime(runtime, themes);

            Assert.IsTrue(isChanged);
            Assert.AreEqual(FloorUnderlayCells, runtime.FloorUnderlayCells, "the floor reaches 0.035 cells past the grid");
            using (var serialized = new SerializedObject(runtime))
            {
                Assert.AreEqual(themes, serialized.FindProperty(ThemeConfigField).objectReferenceValue, "linked to the theme config");
            }
        }

        [Test]
        public void WriteRuntime_SecondRun_ChangesNothing()
        {
            SetFloorUnderlay(OldFloorUnderlayCells);
            ThemeDefaults.WriteRuntime(runtime, themes);

            var isChanged = ThemeDefaults.WriteRuntime(runtime, themes);

            Assert.IsFalse(isChanged);
        }

        [Test]
        public void WriteRuntime_ThinLine_RaisesNoFloorProblem()
        {
            ThemeDefaults.WriteRuntime(runtime, themes);

            var problems = runtime.Problems();

            Assert.That(problems.Where(problem => problem.Contains(FloorUnderlayName)), Is.Empty, "the thin line is within the floor's rules");
        }

        [Test]
        public void WriteRuntime_OldIntroCards_WritesTheTitlesGlowPictureAndSparklesAndKeepsTheTexts()
        {
            var expected = ScriptableObject.CreateInstance<RuntimeConfig>();
            LevelMechanic mechanic;
            try
            {
                using (var serialized = new SerializedObject(runtime))
                {
                    var first = serialized.FindProperty(MechanicIntroductionsField).GetArrayElementAtIndex(0);
                    mechanic = (LevelMechanic)first.FindPropertyRelative(MechanicKeyField).intValue;
                    first.FindPropertyRelative(TitleField).stringValue = OldTitle;
                    first.FindPropertyRelative(TextField).stringValue = OwnText;
                    serialized.FindProperty(NewJokerIconUnitsField).floatValue = OldNewJokerIconUnits;
                    serialized.FindProperty(IntroGlowAlphaField).floatValue = OldGlowAlpha;
                    serialized.FindProperty(IntroSparklesField).arraySize = 1;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                var isChanged = ThemeDefaults.WriteRuntime(runtime, themes);

                Assert.IsTrue(isChanged);
                Assert.AreEqual(expected.IntroductionTitle(mechanic), runtime.IntroductionTitle(mechanic), "the title the defaults give");
                Assert.That(runtime.IntroductionTitle(mechanic), Does.Not.Contain("!"));
                Assert.AreEqual(OwnText, runtime.IntroductionText(mechanic), "the card's text is left as it was");
                Assert.AreEqual(expected.NewJokerIconUnits, runtime.NewJokerIconUnits);
                Assert.AreEqual(expected.IntroGlowAlpha, runtime.IntroGlowAlpha);
                Assert.AreEqual(expected.IntroSparkles.Count, runtime.IntroSparkles.Count, "every sparkle");
            }
            finally
            {
                Object.DestroyImmediate(expected);
            }
        }

        [Test]
        public void WriteUiTexts_OldTexts_WritesModuleFiftysTextsRibbonsAndHighlight()
        {
            var ui = OldUiConfig();
            var expected = ScriptableObject.CreateInstance<UiConfig>();
            try
            {
                var isChanged = ThemeDefaults.WriteUiTexts(ui);

                Assert.IsTrue(isChanged);
                Assert.AreEqual(expected.RanksTitle, ui.RanksTitle);
                Assert.AreEqual(expected.YouLabel, ui.YouLabel);
                Assert.AreEqual(expected.MarkerWinsFormat, ui.MarkerWinsFormat);
                Assert.AreEqual(expected.JokerCountFormat, ui.JokerCountFormat);
                Assert.AreEqual(expected.UnlocksAtFormat, ui.UnlocksAtFormat);
                Assert.AreEqual(expected.RibbonFor(LargePackId), ui.RibbonFor(LargePackId), "Best value");
                Assert.AreEqual(expected.LeaderboardHighlightColor, ui.LeaderboardHighlightColor);
                Assert.AreEqual(OwnGoldHeader, ui.GoldHeader, "a text the command does not own is left as it was");
            }
            finally
            {
                Object.DestroyImmediate(ui);
                Object.DestroyImmediate(expected);
            }
        }

        [Test]
        public void WriteUiTexts_SecondRun_ChangesNothing()
        {
            var ui = OldUiConfig();
            try
            {
                ThemeDefaults.WriteUiTexts(ui);

                var isChanged = ThemeDefaults.WriteUiTexts(ui);

                Assert.IsFalse(isChanged);
            }
            finally
            {
                Object.DestroyImmediate(ui);
            }
        }

        /// <summary>A UI Config holding pass 1's texts, an empty ribbon list and a gold header of its own.</summary>
        private static UiConfig OldUiConfig()
        {
            var ui = ScriptableObject.CreateInstance<UiConfig>();
            using (var serialized = new SerializedObject(ui))
            {
                serialized.FindProperty("ranksTitle").stringValue = "Leaderboard";
                serialized.FindProperty("youLabel").stringValue = "Me";
                serialized.FindProperty("markerWinsFormat").stringValue = "x{0}";
                serialized.FindProperty("jokerCountFormat").stringValue = "You have {0}";
                serialized.FindProperty("unlocksAtFormat").stringValue = "Unlocks at Level {0}";
                serialized.FindProperty("ribbons").arraySize = 0;
                serialized.FindProperty("leaderboardHighlightColor").colorValue = Color.green;
                serialized.FindProperty("goldHeader").stringValue = OwnGoldHeader;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return ui;
        }

        private void SetFloorUnderlay(float value)
        {
            using (var serialized = new SerializedObject(runtime))
            {
                serialized.FindProperty(FloorUnderlayField).floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
