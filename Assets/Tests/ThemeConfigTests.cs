using System;
using System.Linq;
using GateRush.Runtime;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="ThemeConfig"/> (Module 50): it picks a level's theme
    /// by the paintings' start levels; the default themes are opaque and meet
    /// the stated contrasts — white text on body and deep 3:1, ink on the
    /// light panel 4.5:1; the contrast ratio is WCAG's; and its problems name
    /// a first start that is not level 1, starts that do not rise, a colour
    /// that is not opaque, a contrast too low and a missing sprite.
    /// </summary>
    public class ThemeConfigTests
    {
        private ThemeConfig config;

        [SetUp]
        public void CreateDefaults()
        {
            config = TestThemes.CreateDefaults();
        }

        [TearDown]
        public void DestroyConfig()
        {
            Object.DestroyImmediate(config);
        }

        [TestCase(1, TestThemes.Day)]
        [TestCase(10, TestThemes.Day)]
        [TestCase(11, TestThemes.Sunset)]
        [TestCase(20, TestThemes.Sunset)]
        [TestCase(21, TestThemes.Night)]
        [TestCase(30, TestThemes.Night)]
        public void ForLevel_Defaults_FollowsThePaintingsStartLevels(int level, int expected)
        {
            var theme = config.ForLevel(level);

            Assert.AreSame(config.Themes[expected], theme);
        }

        [Test]
        public void ForLevel_LevelOutsideTheCampaign_IsTheFirstTheme()
        {
            var theme = config.ForLevel(null);

            Assert.AreSame(config.Themes[TestThemes.Day], theme);
        }

        [Test]
        public void ForCampaignPosition_CampaignOver_IsTheLastTheme()
        {
            var theme = config.ForCampaignPosition(null);

            Assert.AreSame(config.Themes[TestThemes.Night], theme);
        }

        [Test]
        public void ForLevel_NoTheme_Throws()
        {
            var empty = ScriptableObject.CreateInstance<ThemeConfig>();
            try
            {
                Assert.Throws<InvalidOperationException>(() => empty.ForLevel(1));
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void Defaults_EveryThemeColour_IsOpaque()
        {
            var translucent = config.Themes
                .SelectMany((theme, index) => Enum.GetValues(typeof(ThemeColor)).Cast<ThemeColor>()
                    .Where(role => theme.ColorOf(role).a < 1f)
                    .Select(role => $"theme {index} {role}"))
                .ToList();

            CollectionAssert.IsEmpty(translucent);
        }

        [Test]
        public void Defaults_WhiteTextOnBodyAndDeep_MeetsTheLargeTextContrast()
        {
            foreach (var theme in config.Themes)
            {
                var onBody = ThemeConfig.ContrastRatio(Color.white, theme.Body);
                var onDeep = ThemeConfig.ContrastRatio(Color.white, theme.Deep);

                Assert.That(onBody, Is.GreaterThanOrEqualTo(ThemeConfig.MinWhiteTextContrast), $"white on {theme.Body}");
                Assert.That(onDeep, Is.GreaterThanOrEqualTo(ThemeConfig.MinWhiteTextContrast), $"white on {theme.Deep}");
            }
        }

        [Test]
        public void Defaults_InkOnTheLightPanel_MeetsTheBodyTextContrast()
        {
            foreach (var theme in config.Themes)
            {
                var onTop = ThemeConfig.ContrastRatio(theme.Ink, config.PanelTop);
                var onFoot = ThemeConfig.ContrastRatio(theme.Ink, config.PanelFoot);

                Assert.That(onTop, Is.GreaterThanOrEqualTo(ThemeConfig.MinInkContrast), $"{theme.Ink} on the panel's top");
                Assert.That(onFoot, Is.GreaterThanOrEqualTo(ThemeConfig.MinInkContrast), $"{theme.Ink} on the panel's foot");
            }
        }

        [Test]
        public void Problems_Defaults_ReportOnlyTheSpritesBuildUiArtDraws()
        {
            var problems = config.Problems();

            Assert.That(problems.Count, Is.GreaterThan(0), "the art is not drawn in a test's own config");
            CollectionAssert.IsEmpty(problems.Where(problem => !problem.Contains("Build UI Art")).ToList());
        }

        [Test]
        public void ContrastRatio_BlackOnWhite_IsTwentyOne()
        {
            var ratio = ThemeConfig.ContrastRatio(Color.black, Color.white);

            Assert.AreEqual(21.0, ratio, 1e-9);
        }

        [Test]
        public void ContrastRatio_SameColour_IsOne()
        {
            var ratio = ThemeConfig.ContrastRatio(Color.grey, Color.grey);

            Assert.AreEqual(1.0, ratio, 1e-9);
        }

        [Test]
        public void ContrastRatio_SwappedColours_IsTheSame()
        {
            var one = ThemeConfig.ContrastRatio(Color.red, Color.white);
            var other = ThemeConfig.ContrastRatio(Color.white, Color.red);

            Assert.AreEqual(one, other, 1e-12);
        }

        [Test]
        public void Problems_Empty_NamesThemes()
        {
            var empty = ScriptableObject.CreateInstance<ThemeConfig>();
            try
            {
                var problems = empty.Problems();

                Assert.That(problems, Has.Some.Contains("Themes is empty"));
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void Problems_FirstStartIsNotLevelOne_NamesItsStartLevel()
        {
            SetThemeInt(TestThemes.Day, "startLevel", 2);

            var problems = config.Problems();

            Assert.That(problems, Has.Some.Contains("element 0: Start Level"));
        }

        [Test]
        public void Problems_StartsDoNotRise_NamesTheLaterStartLevel()
        {
            SetThemeInt(TestThemes.Night, "startLevel", ThemeDefaults.DefaultStartLevel(TestThemes.Sunset));

            var problems = config.Problems();

            Assert.That(problems, Has.Some.Contains($"element {TestThemes.Night}: Start Level"));
        }

        [Test]
        public void Problems_TranslucentThemeColour_NamesIt()
        {
            SetThemeColor(TestThemes.Sunset, "floor", new Color(0.2f, 0.1f, 0.4f, 0.5f));

            var problems = config.Problems();

            Assert.That(problems, Has.Some.Contains($"element {TestThemes.Sunset}: Floor must be opaque"));
        }

        [Test]
        public void Problems_BodyTooLightForWhiteText_NamesTheContrast()
        {
            SetThemeColor(TestThemes.Day, "body", new Color(0.9f, 0.9f, 0.95f, 1f));

            var problems = config.Problems();

            Assert.That(problems, Has.Some.Contains("element 0: white text on Body"));
        }

        [Test]
        public void Problems_InkTooLightForThePanel_NamesTheContrast()
        {
            SetThemeColor(TestThemes.Night, "ink", new Color(0.7f, 0.7f, 0.8f, 1f));

            var problems = config.Problems();

            Assert.That(problems, Has.Some.Contains($"element {TestThemes.Night}: Ink on Panel Top"));
        }

        [Test]
        public void Problems_NoTray_NamesItAndTheCommandThatDrawsIt()
        {
            var problems = config.Problems();

            Assert.That(problems, Has.Some.Contains("element 0: Tray is not assigned; run Gate Rush → UI → Build UI Art"));
        }

        private void SetThemeInt(int index, string field, int value)
        {
            using (var serialized = new SerializedObject(config))
            {
                serialized.FindProperty("themes").GetArrayElementAtIndex(index).FindPropertyRelative(field).intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private void SetThemeColor(int index, string field, Color value)
        {
            using (var serialized = new SerializedObject(config))
            {
                serialized.FindProperty("themes").GetArrayElementAtIndex(index).FindPropertyRelative(field).colorValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
