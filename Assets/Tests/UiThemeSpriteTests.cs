using GateRush.Runtime;
using GateRush.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="UiThemeSprite"/> and <see cref="UiTheme"/> (Module
    /// 50): an Image takes the given theme's sprite for its surface, keeps
    /// its sprite with no theme, and a screen's theme reaches the inactive
    /// parts under it too, sprites and tints alike.
    /// </summary>
    public class UiThemeSpriteTests
    {
        private const int TextureSide = 4;

        private ThemeConfig themes;
        private UiConfig config;
        private Texture2D texture;
        private Sprite daySprite;
        private Sprite nightSprite;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            themes = TestThemes.CreateDefaults();
            config = ScriptableObject.CreateInstance<UiConfig>();
            texture = new Texture2D(TextureSide, TextureSide);
            daySprite = Sprite.Create(texture, new Rect(0, 0, TextureSide, TextureSide), Vector2.zero);
            nightSprite = Sprite.Create(texture, new Rect(0, 0, TextureSide, TextureSide), Vector2.zero);
            SetJokerButton(TestThemes.Day, daySprite);
            SetJokerButton(TestThemes.Night, nightSprite);
            root = new GameObject("Screen", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(daySprite);
            Object.DestroyImmediate(nightSprite);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(themes);
        }

        [Test]
        public void Apply_Theme_SetsTheTargetToTheThemesSpriteForItsSurface()
        {
            var image = AddThemed(root, ThemeSurface.JokerButton);

            image.GetComponent<UiThemeSprite>().Apply(themes.Themes[TestThemes.Night]);

            Assert.AreSame(nightSprite, image.sprite);
        }

        [Test]
        public void Apply_NoTheme_KeepsTheSprite()
        {
            var image = AddThemed(root, ThemeSurface.JokerButton);
            image.sprite = daySprite;

            image.GetComponent<UiThemeSprite>().Apply(null);

            Assert.AreSame(daySprite, image.sprite);
        }

        [Test]
        public void UiThemeApply_InactiveParts_TakeTheThemeToo()
        {
            var hidden = new GameObject("Popup", typeof(RectTransform));
            hidden.transform.SetParent(root.transform);
            hidden.SetActive(false);
            var image = AddThemed(hidden, ThemeSurface.JokerButton);
            var tinted = new GameObject("Pill", typeof(RectTransform));
            tinted.transform.SetParent(hidden.transform);
            var pill = tinted.AddComponent<Image>();
            var tint = tinted.AddComponent<UiTint>();
            using (var serialized = new SerializedObject(tint))
            {
                serialized.FindProperty("role").intValue = (int)UiColorRole.Deep;
                serialized.FindProperty("target").objectReferenceValue = pill;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var theme = themes.Themes[TestThemes.Night];
            UiTheme.Apply(root.transform, config, theme);

            Assert.AreSame(nightSprite, image.sprite, "the hidden button's sprite");
            Assert.AreEqual(theme.Deep, pill.color, "the hidden pill's tint");
        }

        private static Image AddThemed(GameObject parent, ThemeSurface surface)
        {
            var owner = new GameObject("Face", typeof(RectTransform));
            owner.transform.SetParent(parent.transform);
            var image = owner.AddComponent<Image>();
            var themed = owner.AddComponent<UiThemeSprite>();
            using (var serialized = new SerializedObject(themed))
            {
                serialized.FindProperty("surface").intValue = (int)surface;
                serialized.FindProperty("target").objectReferenceValue = image;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return image;
        }

        private void SetJokerButton(int index, Sprite sprite)
        {
            using (var serialized = new SerializedObject(themes))
            {
                serialized.FindProperty("themes").GetArrayElementAtIndex(index).FindPropertyRelative("jokerButton").objectReferenceValue = sprite;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
