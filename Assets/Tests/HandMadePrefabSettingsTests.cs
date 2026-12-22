using GateRush.Editor;
using GateRush.Runtime;
using GateRush.UI;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers the hand-made prefabs after <see cref="HandMadePrefabSettings"/>
    /// has been applied: Button Round's icon sits in the glyph box with no
    /// offsets; Button Primary wears the Theme Config's main button and
    /// Button Secondary the first theme's secondary button with a theme
    /// sprite, both sliced at their own scale with the label raised onto the
    /// face (Module 50); and every hand-made button answers a press
    /// (Module 47). The Top Bar, the Tab Bar and the Home Page are built by
    /// the UI builder since Module 50, and covered by
    /// <see cref="UiPrefabBuilderTests"/>.
    /// </summary>
    /// <remarks>
    /// These read the project's real prefabs, so they fail until the owner
    /// runs <i>Gate Rush → UI → Apply Hand-Made Prefab Settings</i> after a value
    /// here changes.
    /// </remarks>
    public class HandMadePrefabSettingsTests
    {
        // Half a canvas unit: the drawn bounds are whole pixels of the sprite.
        private const float CrossTolerance = 0.5f;

        // The disabled main button (Module 50's last corrections).
        private const string DisabledTopHex = "#C9CEE3";
        private const string DisabledFootHex = "#AEB5D1";
        private const string DisabledLipHex = "#8A92B5";

        // One step of an 8-bit channel.
        private const float ChannelTolerance = 1f / 255f;

        private GameObject buttonRound;
        private GameObject buttonPrimary;
        private GameObject buttonSecondary;
        private ThemeConfig themes;

        [OneTimeSetUp]
        public void LoadPrefabs()
        {
            buttonRound = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.ButtonRoundPath);
            buttonPrimary = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.ButtonPrimaryPath);
            buttonSecondary = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.ButtonSecondaryPath);
            themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeDefaults.ConfigPath);
            Assert.IsNotNull(buttonRound, HandMadePrefabSettings.ButtonRoundPath);
            Assert.IsNotNull(buttonPrimary, HandMadePrefabSettings.ButtonPrimaryPath);
            Assert.IsNotNull(buttonSecondary, HandMadePrefabSettings.ButtonSecondaryPath);
            Assert.IsNotNull(themes, ThemeDefaults.ConfigPath);
        }

        [Test]
        public void ButtonRound_Icon_IsAnchoredToTheGlyphBoxWithNoOffsets()
        {
            var icon = Rect(buttonRound, HandMadePrefabSettings.ButtonRoundIconPath);

            Assert.AreEqual(HandMadePrefabSettings.GlyphAnchorMin, icon.anchorMin);
            Assert.AreEqual(HandMadePrefabSettings.GlyphAnchorMax, icon.anchorMax);
            Assert.AreEqual(Vector2.zero, icon.anchoredPosition, "no offset");
            Assert.AreEqual(Vector2.zero, icon.sizeDelta, "no offset");
        }

        [Test]
        public void ButtonPrimary_Face_IsTheMainButtonSlicedAtItsOwnScaleInWhite()
        {
            var image = Rect(buttonPrimary, HandMadePrefabSettings.ButtonPrimaryRootPath).GetComponent<Image>();

            Assert.AreEqual(themes.MainButtonOf(Mathf.RoundToInt(HandMadePrefabSettings.ButtonHeight)), image.sprite, "the Theme Config's green main button baked for it");
            Assert.AreEqual(Image.Type.Sliced, image.type);
            Assert.AreEqual(1f, image.pixelsPerUnitMultiplier, "drawn at its own scale");
            Assert.AreEqual(Color.white, image.color, "the sprite keeps its own colours");
        }

        [Test]
        public void ButtonPrimary_Disabled_IsTheGreyMainButtonInTheSameBakedShapeWithAWhiteLabel()
        {
            var button = Rect(buttonPrimary, HandMadePrefabSettings.ButtonPrimaryRootPath).GetComponent<Button>();
            var label = Rect(buttonPrimary, HandMadePrefabSettings.ButtonPrimaryLabelPath).GetComponent<TMPro.TMP_Text>();
            var height = Mathf.RoundToInt(HandMadePrefabSettings.ButtonHeight);

            var disabled = button.spriteState.disabledSprite;

            Assert.AreEqual(Selectable.Transition.SpriteSwap, button.transition, "the disabled look is a sprite");
            Assert.AreEqual(themes.DisabledMainButtonOf(height), disabled, "the Theme Config's disabled main button for its height");
            Assert.AreEqual(themes.MainButtonOf(height).border, disabled.border, "the same baked shape as the green face");
            Assert.AreEqual(themes.MainButtonOf(height).rect.size, disabled.rect.size, "the same baked shape as the green face");
            Assert.AreEqual(Color.white, label.color, "its label stays white");
            AssertColourNear(DisabledTopHex, themes.DisabledTop);
            AssertColourNear(DisabledFootHex, themes.DisabledFoot);
            AssertColourNear(DisabledLipHex, themes.DisabledLip);
        }

        [Test]
        public void ButtonPrimary_Face_IsBakedForItsHeightSoNothingStretches()
        {
            // Baked at the button's own height, its top and bottom borders
            // take the whole of it: drawn there, no row of its gradient is
            // stretched, and the gradient runs from the top edge to the lip.
            var rect = Rect(buttonPrimary, HandMadePrefabSettings.ButtonPrimaryRootPath);
            var sprite = rect.GetComponent<Image>().sprite;

            Assert.AreEqual(HandMadePrefabSettings.ButtonHeight, rect.sizeDelta.y, "the popups' button height");
            Assert.AreEqual(rect.sizeDelta.y, sprite.border.y + sprite.border.w, 1e-3f, "the borders take the whole height");
            Assert.AreEqual(rect.sizeDelta.y, sprite.rect.height, 1e-3f, "the sprite is the button's height at its own scale");
        }

        [Test]
        public void ButtonSecondary_Face_IsTheFirstThemesSecondaryButtonSwappedByTheTheme()
        {
            var rect = Rect(buttonSecondary, HandMadePrefabSettings.ButtonSecondaryRootPath);
            var image = rect.GetComponent<Image>();
            var themeSprite = rect.GetComponent<UiThemeSprite>();
            var button = rect.GetComponent<Button>();

            var height = Mathf.RoundToInt(HandMadePrefabSettings.ButtonHeight);
            Assert.AreEqual(themes.Themes[0].SurfaceOf(ThemeSurface.SecondaryButton, height), image.sprite);
            Assert.AreEqual(Image.Type.Sliced, image.type);
            Assert.AreEqual(1f, image.pixelsPerUnitMultiplier, "drawn at its own scale");
            Assert.IsNotNull(themeSprite, "each screen's theme swaps it");
            using (var serialized = new SerializedObject(themeSprite))
            {
                Assert.AreEqual((int)ThemeSurface.SecondaryButton, serialized.FindProperty("surface").intValue);
                Assert.AreEqual(height, serialized.FindProperty("height").intValue, "the height its sprite is baked for");
                Assert.AreEqual(image, serialized.FindProperty("target").objectReferenceValue);
            }

            Assert.IsNull(button.spriteState.pressedSprite, "no pressed sprite undoes the theme's");
            Assert.IsNull(button.spriteState.disabledSprite, "no disabled sprite undoes the theme's");
        }

        [TestCase(HandMadePrefabSettings.ButtonPrimaryPath, HandMadePrefabSettings.ButtonPrimaryLabelPath, HandMadePrefabSettings.PrimaryLabelRaise)]
        [TestCase(HandMadePrefabSettings.ButtonSecondaryPath, HandMadePrefabSettings.ButtonSecondaryLabelPath, HandMadePrefabSettings.SecondaryLabelRaise)]
        public void Button_Label_IsRaisedHalfItsLipOntoTheFace(string prefabPath, string labelPath, float raise)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            var label = Rect(prefab, labelPath);

            Assert.AreEqual(new Vector2(0f, raise), label.anchoredPosition);
        }

        // ----- Module 50, pass 3: the level button and the red close ------------

        [Test]
        public void LevelButton_Face_IsTheThemesLevelButtonAtItsSideSwappedByTheTheme()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.LevelButtonPath);
            var rect = Rect(prefab, HandMadePrefabSettings.LevelButtonRootPath);
            var image = rect.GetComponent<Image>();
            var themeSprite = rect.GetComponent<UiThemeSprite>();

            var side = HandMadePrefabSettings.LevelButtonSize;

            Assert.AreEqual(new Vector2(side, side), rect.sizeDelta);
            Assert.AreEqual(themes.Themes[0].SurfaceOf(ThemeSurface.LevelButton), image.sprite);
            Assert.AreEqual(Color.white, image.color, "the sprite keeps its own colours");
            Assert.IsNotNull(themeSprite, "each screen's theme swaps it");
            Assert.IsTrue(themeSprite.enabled);
            Assert.AreEqual(Selectable.Transition.None, rect.GetComponent<Button>().transition, "its looks are children");
        }

        [Test]
        public void LevelButton_Looks_AreTheGreenFaceAndTheDeepLockedLookUnderAWhiteNumber()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.LevelButtonPath);
            var completed = Rect(prefab, HandMadePrefabSettings.LevelButtonCompletedPath);
            var locked = Rect(prefab, HandMadePrefabSettings.LevelButtonLockedPath);
            var number = Rect(prefab, HandMadePrefabSettings.LevelButtonNumberPath);

            var lockedTint = locked.GetComponent<UiTint>();

            Assert.AreEqual(themes.LevelButtonPlayed, completed.GetComponent<Image>().sprite, "played: the green face");
            Assert.AreEqual(themes.RoundedShape, locked.GetComponent<Image>().sprite, "locked: the flat shape, no lip");
            Assert.IsNotNull(lockedTint);
            Assert.AreEqual(UiColorRole.Deep, lockedTint.Role, "locked: the theme's deep");
            Assert.IsFalse(locked.gameObject.activeSelf, "saved hidden: the game never locks a level");
            Assert.That(number.GetSiblingIndex(), Is.GreaterThan(completed.GetSiblingIndex()).And.GreaterThan(locked.GetSiblingIndex()));
            Assert.AreEqual(Color.white, number.GetComponent<TMPro.TMP_Text>().color, "the numbers are white");
        }

        [Test]
        public void ButtonClose_Face_IsTheRedSquareInEveryTheme()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.ButtonClosePath);
            var rect = Rect(prefab, HandMadePrefabSettings.ButtonCloseRootPath);
            var themeSprite = rect.GetComponent<UiThemeSprite>();

            var image = rect.GetComponent<Image>();

            Assert.AreEqual(themes.CloseButton, image.sprite);
            Assert.AreEqual(HandMadePrefabSettings.ButtonCloseSize, rect.sizeDelta);
            Assert.IsTrue(themeSprite == null || !themeSprite.enabled, "no theme swaps the red face");
        }

        private static void AssertColourNear(string hex, Color actual)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var expected), hex);
            Assert.AreEqual(expected.r, actual.r, ChannelTolerance, $"{hex}: red");
            Assert.AreEqual(expected.g, actual.g, ChannelTolerance, $"{hex}: green");
            Assert.AreEqual(expected.b, actual.b, ChannelTolerance, $"{hex}: blue");
        }

        [Test]
        public void ButtonClose_Cross_DrawnShapeIsHalfTheFaceAboveTheLip()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePrefabSettings.ButtonClosePath);
            var icon = Rect(prefab, HandMadePrefabSettings.ButtonCloseIconPath);
            var sprite = icon.GetComponent<Image>().sprite;

            var faceHeight = UiArtRecipe.CloseButtonHeightPixels - UiArtRecipe.CloseButtonLipPixels;
            var box = (icon.anchorMax.y - icon.anchorMin.y) * UiArtRecipe.CloseButtonHeightPixels;
            var drawn = box * GlyphBounds.Fraction(sprite);

            Assert.That(icon.GetComponent<Image>().preserveAspect, Is.True, "the cross keeps its shape in its box");
            Assert.AreEqual(HandMadePrefabSettings.CrossShare * faceHeight, drawn, CrossTolerance, "the drawn cross, not its sprite's box, is half the face");
        }

        // ----- Module 47, pass 3: every hand-made button answers a press -----

        [TestCase(HandMadePrefabSettings.ButtonPrimaryPath, HandMadePrefabSettings.ButtonPrimaryRootPath)]
        [TestCase(HandMadePrefabSettings.ButtonRoundPath, HandMadePrefabSettings.ButtonRoundRootPath)]
        [TestCase(HandMadePrefabSettings.LevelButtonPath, HandMadePrefabSettings.LevelButtonRootPath)]
        public void Button_AtItsPath_HasAPressOnItsOwnObjectReadingTheUiConfig(string prefabPath, string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, prefabPath);
            var target = HandMadePrefabSettings.FindByPath(prefab, path);
            Assert.IsNotNull(target, path);

            var press = target.GetComponent<PressFeedback>();

            Assert.IsNotNull(target.GetComponent<Button>(), $"{path} is a button");
            Assert.IsNotNull(press, $"{path} answers a press");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<UiConfig>(UiPrefabBuilder.UiConfigPath), press.Config, $"{path}'s press reads the UI Config");
        }

        [TestCase(HandMadePrefabSettings.ButtonSecondaryPath)]
        [TestCase("Assets/Prefabs/UI/Button Close.prefab")]
        public void Prefab_ThatFollowsAnotherButton_InheritsItsPress(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, prefabPath);

            var buttons = prefab.GetComponentsInChildren<Button>(true);

            Assert.That(buttons, Is.Not.Empty, $"{prefabPath} holds a button");
            foreach (var button in buttons)
            {
                Assert.IsNotNull(button.GetComponent<PressFeedback>(), $"{prefabPath}: '{button.name}' answers a press");
            }
        }

        private static RectTransform Rect(GameObject root, string path)
        {
            var found = HandMadePrefabSettings.FindByPath(root, path) as RectTransform;
            Assert.IsNotNull(found, path);
            return found;
        }
    }
}
