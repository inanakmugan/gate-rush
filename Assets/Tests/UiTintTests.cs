using System;
using System.Collections.Generic;
using GateRush.Runtime;
using GateRush.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="UiTint.AddMissing"/>: a tint still holding the
    /// number of a removed role is reported, naming its object, and a tint with a declared
    /// role and a target is not. Module 50: the theme roles take the given
    /// theme's colour of the same name, keep their colour with no theme, and
    /// the UI Config roles take the config's whatever the theme.
    /// </summary>
    public class UiTintTests
    {
        private GameObject owner;
        private UiTint tint;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("Coin", typeof(RectTransform));
            var image = owner.AddComponent<Image>();
            tint = owner.AddComponent<UiTint>();
            using (var serialized = new SerializedObject(tint))
            {
                serialized.FindProperty("target").objectReferenceValue = image;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(owner);
        }

        // The numbers of removed roles: the coin and heart (Module 45), the
        // streak, and the board's floor, cell, body and rim (Module 50).
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(11)]
        [TestCase(12)]
        [TestCase(13)]
        [TestCase(14)]
        public void AddMissing_RemovedRole_IsReportedByItsObject(int removedRole)
        {
            SetRole(removedRole);
            var missing = new List<string>();

            tint.AddMissing(missing);

            Assert.That(missing, Has.Some.Contains("'Coin'").And.Contains("no longer a colour role"), string.Join(" | ", missing));
        }

        [Test]
        public void AddMissing_DeclaredRoleWithTarget_ReportsNothing()
        {
            SetRole((int)UiColorRole.Icon);
            var missing = new List<string>();

            tint.AddMissing(missing);

            CollectionAssert.IsEmpty(missing);
        }

        [TestCase(UiColorRole.Deep)]
        [TestCase(UiColorRole.Ink)]
        [TestCase(UiColorRole.High)]
        [TestCase(UiColorRole.Scrim)]
        public void IsThemeRole_ThemeRole_IsTrue(UiColorRole role)
        {
            var isThemeRole = UiTint.IsThemeRole(role);

            Assert.IsTrue(isThemeRole);
        }

        [TestCase(UiColorRole.Background)]
        [TestCase(UiColorRole.Icon)]
        public void IsThemeRole_ConfigRole_IsFalse(UiColorRole role)
        {
            var isThemeRole = UiTint.IsThemeRole(role);

            Assert.IsFalse(isThemeRole);
        }

        [Test]
        public void Apply_ThemeRoleWithTheme_TakesTheThemesColour()
        {
            SetRole((int)UiColorRole.Deep);
            var config = ScriptableObject.CreateInstance<UiConfig>();
            var themes = TestThemes.CreateDefaults();
            try
            {
                var theme = themes.Themes[TestThemes.Sunset];

                tint.Apply(config, theme);

                Assert.AreEqual(theme.Deep, owner.GetComponent<Image>().color);
            }
            finally
            {
                Object.DestroyImmediate(themes);
                Object.DestroyImmediate(config);
            }
        }

        [TestCase(UiColorRole.Deep, ThemeColor.Deep)]
        [TestCase(UiColorRole.Ink, ThemeColor.Ink)]
        [TestCase(UiColorRole.High, ThemeColor.High)]
        public void ColorFor_ThemeRole_IsTheThemesColourOfThatName(UiColorRole role, ThemeColor expected)
        {
            var config = ScriptableObject.CreateInstance<UiConfig>();
            var themes = TestThemes.CreateDefaults();
            try
            {
                var theme = themes.Themes[TestThemes.Night];

                var color = UiTint.ColorFor(role, config, theme);

                Assert.AreEqual(theme.ColorOf(expected), color);
            }
            finally
            {
                Object.DestroyImmediate(themes);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ColorFor_Scrim_IsTheThemesInkAtTheConfigsAlpha()
        {
            var config = ScriptableObject.CreateInstance<UiConfig>();
            var themes = TestThemes.CreateDefaults();
            try
            {
                var theme = themes.Themes[TestThemes.Sunset];

                var color = UiTint.ColorFor(UiColorRole.Scrim, config, theme);

                var ink = theme.ColorOf(ThemeColor.Ink);
                Assert.AreEqual(new Color(ink.r, ink.g, ink.b, config.ScrimAlpha), color);
            }
            finally
            {
                Object.DestroyImmediate(themes);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ColorFor_ThemeRoleWithoutTheme_Throws()
        {
            var config = ScriptableObject.CreateInstance<UiConfig>();
            try
            {
                Assert.Throws<ArgumentNullException>(() => UiTint.ColorFor(UiColorRole.Deep, config, null));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Apply_ThemeRoleWithoutTheme_KeepsItsColour()
        {
            SetRole((int)UiColorRole.Deep);
            var image = owner.GetComponent<Image>();
            image.color = Color.magenta;
            var config = ScriptableObject.CreateInstance<UiConfig>();
            try
            {
                tint.Apply(config, null);

                Assert.AreEqual(Color.magenta, image.color);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Apply_ConfigRoleWithTheme_TakesTheConfigsColour()
        {
            SetRole((int)UiColorRole.Icon);
            var config = ScriptableObject.CreateInstance<UiConfig>();
            var themes = TestThemes.CreateDefaults();
            try
            {
                tint.Apply(config, themes.Themes[0]);

                Assert.AreEqual(config.IconColor, owner.GetComponent<Image>().color);
            }
            finally
            {
                Object.DestroyImmediate(themes);
                Object.DestroyImmediate(config);
            }
        }

        private void SetRole(int role)
        {
            using (var serialized = new SerializedObject(tint))
            {
                serialized.FindProperty("role").intValue = role;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
