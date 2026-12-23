using System;
using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using GateRush.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// <i>Gate Rush → UI → Apply Hand-Made Prefab Settings</i>: the one home of the
    /// values of the hand-made prefabs, which <see cref="UiPrefabBuilder"/>
    /// never writes. Each value is a named constant here, applied by a step
    /// of its prefab; a new hand-made change is added here as a constant and
    /// a step, never as a new one-shot script. Safe to run at any time.
    /// </summary>
    /// <remarks>
    /// <para>So far (Module 50): Button Primary wears the Theme Config's green
    /// main button and Button Secondary the theme's secondary button, each
    /// label raised onto its button's face; Button Round is the theme's square
    /// icon button and Button Close, its variant, the red square, each glyph
    /// in a box centred on the face above the lip; Level Button is the square
    /// button's shape in the theme's face, with the green face of a completed
    /// level and the theme's deep of a locked one over it, and its number in
    /// white. Each screen's theme swaps the themed faces through a
    /// <see cref="UiThemeSprite"/>. Every hand-made button answers a press (Module 47):
    /// Button Primary, Button Round and Level Button carry a PressFeedback on
    /// their root, which Button Secondary and Button Close, their variants,
    /// and every nested instance follow. The Top Bar, the Tab Bar and the
    /// Home Page are built by <see cref="UiPrefabBuilder"/> since Module 50.</para>
    /// <para>Every object is found by its exact Hierarchy path. Each value is
    /// compared before it is set, so a run over prefabs that already hold
    /// every value changes nothing and saves nothing; a prefab is saved only
    /// when something changed. A missing object or component refuses that
    /// prefab, and nothing of it is saved. The one object it adds, Level
    /// Button's locked look, is added once and found by its path after.</para>
    /// </remarks>
    public static class HandMadePrefabSettings
    {
        // Button Round (Module 50): the theme's square icon button, drawn whole
        // with its shadow margin, so its rect is the face, the lip and the margin.

        /// <summary>Button Round's side: the icon button's face and its shadow margin on both sides.</summary>
        public const float ButtonRoundSize = UiArtRecipe.IconButtonPixels + 2f * UiArtRecipe.ShadowPadPixels;

        /// <summary>The glyph's share of the face's height above the lip, on Button Round and Button Close.</summary>
        public const float GlyphShare = 0.55f;

        /// <summary>Button Round's icon, anchored here with no offsets: a square <see cref="GlyphShare"/> of the face above the lip, centred on it.</summary>
        public static readonly Vector2 GlyphAnchorMin = GlyphBox(
            ButtonRoundSize, ButtonRoundSize, UiArtRecipe.ShadowPadPixels, UiArtRecipe.IconButtonLipPixels, GlyphShare, false);

        /// <inheritdoc cref="GlyphAnchorMin"/>
        public static readonly Vector2 GlyphAnchorMax = GlyphBox(
            ButtonRoundSize, ButtonRoundSize, UiArtRecipe.ShadowPadPixels, UiArtRecipe.IconButtonLipPixels, GlyphShare, true);

        // Button Close (Module 50): the red square, with no shadow margin.

        /// <summary>Button Close's size: the red square's face and lip.</summary>
        public static readonly Vector2 ButtonCloseSize = new Vector2(UiArtRecipe.CloseButtonWidthPixels, UiArtRecipe.CloseButtonHeightPixels);

        /// <summary>The drawn cross's share of Button Close's face height above the lip: the cross itself, not its sprite's box.</summary>
        public const float CrossShare = 0.5f;

        /// <summary>
        /// Button Close's cross box, as anchors with no offsets, centred on
        /// the face above the lip: large enough that <paramref name="cross"/>'s
        /// drawn shape, inside the clear margin its PNG leaves, is
        /// <see cref="CrossShare"/> of the face.
        /// </summary>
        public static (Vector2 min, Vector2 max) CrossAnchors(Sprite cross)
        {
            var share = CrossShare / GlyphBounds.Fraction(cross);
            return (
                GlyphBox(UiArtRecipe.CloseButtonWidthPixels, UiArtRecipe.CloseButtonHeightPixels, 0f, UiArtRecipe.CloseButtonLipPixels, share, false),
                GlyphBox(UiArtRecipe.CloseButtonWidthPixels, UiArtRecipe.CloseButtonHeightPixels, 0f, UiArtRecipe.CloseButtonLipPixels, share, true));
        }

        // Level Button (Module 50): the square button's shape at its present size.

        /// <summary>Level Button's side, its lip included; Build UI Art bakes its faces at it.</summary>
        public const float LevelButtonSize = 170f;

        /// <summary>Level Button's number raised onto the face: half the lip.</summary>
        public const float LevelNumberRaise = UiArtRecipe.IconButtonLipPixels / 2f;

        /// <summary>
        /// The locked look's Pixels Per Unit Multiplier: the white rounded
        /// shape's corner drawn as the icon button's, so the three looks share
        /// one outline.
        /// </summary>
        public const float LockedCornerScale = (float)UiArtRecipe.RoundedShapeCornerPixels / UiArtRecipe.IconButtonCornerPixels;

        // Button Primary and Button Secondary (Module 50).

        /// <summary>
        /// Button Primary's label raised onto the main button's face: half its
        /// lip, the sprite drawn at its own scale.
        /// </summary>
        public const float PrimaryLabelRaise = UiArtRecipe.MainButtonLipPixels / 2f;

        /// <summary>Button Secondary's label raised onto the secondary button's face: half its lip.</summary>
        public const float SecondaryLabelRaise = UiArtRecipe.SecondaryButtonLipPixels / 2f;

        /// <summary>
        /// Button Primary's and Button Secondary's height: the popups' buttons
        /// are drawn at it, and Build UI Art bakes both shapes for it
        /// (<see cref="UiPrefabBuilder.MainButtonHeights"/>).
        /// </summary>
        public const float ButtonHeight = 150f;

        // Both drawn at their own scale: a sprite pixel to a canvas unit.
        private const float OwnScale = 1f;

        // The baked shapes' height, as the theme config names their sprites.
        private static int BakedHeight => Mathf.RoundToInt(ButtonHeight);

        /// <summary>The prefabs the command sets.</summary>
        public const string ButtonRoundPath = "Assets/Prefabs/UI/Button Round.prefab";

        /// <inheritdoc cref="ButtonRoundPath"/>
        public const string ButtonPrimaryPath = "Assets/Prefabs/UI/Button Primary.prefab";

        /// <inheritdoc cref="ButtonRoundPath"/>
        public const string ButtonSecondaryPath = "Assets/Prefabs/UI/Button Secondary.prefab";

        /// <inheritdoc cref="ButtonRoundPath"/>
        public const string ButtonClosePath = "Assets/Prefabs/UI/Button Close.prefab";

        /// <inheritdoc cref="ButtonRoundPath"/>
        public const string LevelButtonPath = "Assets/Prefabs/UI/Level Button.prefab";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonCloseRootPath = "Button Close";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonCloseIconPath = "Button Close/Icon";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string LevelButtonNumberPath = "Level Button/Number";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string LevelButtonCompletedPath = "Level Button/Completed";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string LevelButtonCheckPath = "Level Button/Completed/Icon";

        /// <summary>The locked look's name, a child of Level Button's root this command adds.</summary>
        public const string LevelButtonLockedName = "Locked";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string LevelButtonLockedPath = "Level Button/" + LevelButtonLockedName;

        // UiTint's and LevelButton's serialized fields.
        private const string TintRoleField = "role";
        private const string TintTargetField = "target";
        private const string LockedLookField = "lockedLook";

        /// <summary>Hierarchy paths, from each prefab's root.</summary>
        public const string ButtonRoundIconPath = "Button Round/Icon";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonRoundRootPath = "Button Round";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonPrimaryRootPath = "Button Primary";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonPrimaryLabelPath = "Button Primary/Text (TMP)";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonSecondaryRootPath = "Button Secondary";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string ButtonSecondaryLabelPath = "Button Secondary/Text (TMP)";

        /// <inheritdoc cref="ButtonRoundIconPath"/>
        public const string LevelButtonRootPath = "Level Button";

        private const string LogPrefix = "Apply Hand-Made Prefab Settings";
        private const char PathSeparator = '/';

        // PressFeedback's serialized configuration.
        private const string PressConfigField = "config";

        // UiThemeSprite's serialized surface, height and target.
        private const string ThemeSurfaceField = "surface";
        private const string ThemeHeightField = "height";
        private const string ThemeTargetField = "target";

        /// <summary>This command's place in the menu.</summary>
        public const string MenuPath = "Gate Rush/UI/Apply Hand-Made Prefab Settings";

        /// <summary>The hand-made prefabs this command writes, in the order it writes them.</summary>
        public static IReadOnlyList<string> PrefabPaths { get; } = Array.AsReadOnly(new[]
        {
            ButtonPrimaryPath, ButtonSecondaryPath, ButtonRoundPath, ButtonClosePath, LevelButtonPath,
        });

        /// <summary>Runs this command alone, as its menu item (<see cref="RebuildAllUi.RunAlone"/>).</summary>
        [MenuItem(MenuPath)]
        public static void ApplyFromMenu() => RebuildAllUi.RunAlone(new Step());

        /// <summary>
        /// Applies the settings to Button Primary, Button Secondary, Button
        /// Round, Button Close and Level Button, and logs one line for each. Returns every
        /// refusal, each naming its prefab; a refused prefab is not saved, and
        /// the others still are. Without the UI Config, which every press
        /// reads, or the Theme Config, whose shapes the buttons wear, nothing
        /// is applied.
        /// </summary>
        public static IReadOnlyList<string> ApplyAll()
        {
            var refusals = new List<string>();
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiPrefabBuilder.UiConfigPath);
            if (config == null)
            {
                refusals.Add($"{UiPrefabBuilder.UiConfigPath} is missing; the presses read it. Nothing was applied.");
                return refusals;
            }

            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeDefaults.ConfigPath);
            if (themes == null || themes.Problems().Count > 0)
            {
                refusals.Add($"{ThemeDefaults.ConfigPath} is missing or has problems; the buttons wear its shapes. Nothing was applied.");
                return refusals;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(InterfaceFont.AssetPath);
            if (font == null)
            {
                refusals.Add($"{InterfaceFont.AssetPath} is missing; the labels are drawn in it. Run Gate Rush → UI → Build UI Art. Nothing was applied.");
                return refusals;
            }

            Apply(ButtonPrimaryPath, (root, changes) => SetButtonPrimary(root, themes, config, font, changes), refusals);
            Apply(ButtonSecondaryPath, (root, changes) => SetButtonSecondary(root, themes, changes), refusals);
            Apply(ButtonRoundPath, (root, changes) => SetButtonRound(root, themes, config, changes), refusals);
            Apply(ButtonClosePath, (root, changes) => SetButtonClose(root, themes, changes), refusals);
            Apply(LevelButtonPath, (root, changes) => SetLevelButton(root, themes, config, font, changes), refusals);
            return refusals;
        }

        /// <summary>This command as a step of Rebuild All UI.</summary>
        public sealed class Step : IRebuildStep
        {
            /// <inheritdoc />
            public string Name => "Apply Hand-Made Prefab Settings";

            /// <inheritdoc />
            public IReadOnlyList<string> Outputs => PrefabPaths;

            /// <inheritdoc />
            public IReadOnlyList<string> CheckInputs(Func<string, bool> willExist)
            {
                var missing = new List<string>();
                foreach (var path in PrefabPaths.Prepend(InterfaceFont.AssetPath).Prepend(ThemeDefaults.ConfigPath).Prepend(UiPrefabBuilder.UiConfigPath))
                {
                    if (AssetDatabase.LoadMainAssetAtPath(path) == null && !willExist(path))
                    {
                        missing.Add($"{path} is missing.");
                    }
                }

                return missing;
            }

            /// <inheritdoc />
            public void Run()
            {
                var refusals = ApplyAll();
                if (refusals.Count > 0)
                {
                    throw new InvalidOperationException(string.Join(" ", refusals));
                }
            }
        }

        /// <summary>
        /// The object at <paramref name="path"/> under <paramref name="root"/>,
        /// whose first segment is the root's own name; null when any segment
        /// is missing.
        /// </summary>
        public static Transform FindByPath(GameObject root, string path)
        {
            var separator = path.IndexOf(PathSeparator);
            var rootName = separator < 0 ? path : path.Substring(0, separator);
            if (root == null || !string.Equals(root.name, rootName, StringComparison.Ordinal))
            {
                return null;
            }

            return separator < 0 ? root.transform : root.transform.Find(path.Substring(separator + 1));
        }

        /// <summary>
        /// Loads <paramref name="prefabPath"/>, runs <paramref name="steps"/> on
        /// its contents, saves only when they changed something, and logs the
        /// outcome. Returns false, with the refusal added to
        /// <paramref name="refusals"/>, when the prefab was refused.
        /// </summary>
        private static bool Apply(string prefabPath, Func<GameObject, List<string>, string> steps, List<string> refusals)
        {
            GameObject contents;
            try
            {
                contents = PrefabUtility.LoadPrefabContents(prefabPath);
            }
            catch (ArgumentException exception)
            {
                refusals.Add($"{prefabPath} refused: it cannot be loaded ({exception.Message}).");
                return false;
            }

            try
            {
                var changes = new List<string>();
                var refusal = steps(contents, changes);
                if (refusal != null)
                {
                    refusals.Add($"{prefabPath} refused: {refusal}. Nothing was saved.");
                    return false;
                }

                if (changes.Count == 0)
                {
                    Debug.Log($"{LogPrefix}: {prefabPath} unchanged.");
                    return true;
                }

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                Debug.Log($"{LogPrefix}: {prefabPath} changed: {string.Join("; ", changes)}.");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>
        /// Button Primary's steps: its height, <see cref="ButtonHeight"/>; the
        /// Theme Config's green main button baked for it, sliced at its own
        /// scale, its Image white so the sprite keeps its colours; the label
        /// raised onto the face; the Theme Config's disabled main button baked
        /// for the same height as its disabled sprite, and no other sprite
        /// for a state; and its press. Its label stays white when disabled.
        /// Returns the refusal, or null.
        /// </summary>
        private static string SetButtonPrimary(GameObject root, ThemeConfig themes, UiConfig config, TMP_FontAsset font, List<string> changes)
        {
            var button = FindButton(root, ButtonPrimaryRootPath);
            var image = button == null ? null : button.GetComponent<Image>();
            var label = FindLabel(root, ButtonPrimaryLabelPath);
            var text = label == null ? null : label.GetComponent<TMP_Text>();
            var missing = new List<string>();
            AddIfMissing(missing, button, $"a Button at '{ButtonPrimaryRootPath}'");
            AddIfMissing(missing, image, $"an Image at '{ButtonPrimaryRootPath}'");
            AddIfMissing(missing, label, $"a RectTransform at '{ButtonPrimaryLabelPath}'");
            AddIfMissing(missing, text, $"a TextMeshPro label at '{ButtonPrimaryLabelPath}'");
            if (missing.Count > 0)
            {
                return $"it needs {string.Join(", ", missing)}";
            }

            var rect = (RectTransform)button.transform;
            if (!Mathf.Approximately(rect.sizeDelta.y, ButtonHeight))
            {
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, ButtonHeight);
                changes.Add($"{ButtonPrimaryRootPath} {ButtonHeight} high");
            }

            SetSlicedFace(image, themes.MainButtonOf(BakedHeight), ButtonPrimaryRootPath, changes);
            if (image.color != Color.white)
            {
                image.color = Color.white;
                changes.Add($"{ButtonPrimaryRootPath} Image white");
            }

            var disabled = themes.DisabledMainButtonOf(BakedHeight);
            var states = button.spriteState;
            if (states.disabledSprite != disabled || states.pressedSprite != null || states.highlightedSprite != null || states.selectedSprite != null)
            {
                button.spriteState = new SpriteState { disabledSprite = disabled };
                changes.Add($"{ButtonPrimaryRootPath} disabled: {disabled.name}, no other state sprite");
            }

            SetLabelRaise(label, PrimaryLabelRaise, ButtonPrimaryLabelPath, changes);
            SetFont(text, font, ButtonPrimaryLabelPath, changes);
            SetPress(button, ButtonPrimaryRootPath, config, changes);
            return null;
        }

        /// <summary>
        /// Button Secondary's steps, on its overrides of Button Primary: the
        /// first theme's secondary button baked for <see cref="ButtonHeight"/>,
        /// Button Primary's height, sliced at its own scale, with a
        /// <see cref="UiThemeSprite"/> that swaps it for each screen's theme;
        /// no pressed or disabled sprite of its own, so the swap is never
        /// undone; and the label raised onto its face. Its press is Button
        /// Primary's. Returns the refusal, or null.
        /// </summary>
        private static string SetButtonSecondary(GameObject root, ThemeConfig themes, List<string> changes)
        {
            var button = FindButton(root, ButtonSecondaryRootPath);
            var image = button == null ? null : button.GetComponent<Image>();
            var label = FindLabel(root, ButtonSecondaryLabelPath);
            var missing = new List<string>();
            AddIfMissing(missing, button, $"a Button at '{ButtonSecondaryRootPath}'");
            AddIfMissing(missing, image, $"an Image at '{ButtonSecondaryRootPath}'");
            AddIfMissing(missing, label, $"a RectTransform at '{ButtonSecondaryLabelPath}'");
            if (missing.Count > 0)
            {
                return $"it needs {string.Join(", ", missing)}";
            }

            SetSlicedFace(image, themes.Themes[0].SurfaceOf(ThemeSurface.SecondaryButton, BakedHeight), ButtonSecondaryRootPath, changes);
            var states = button.spriteState;
            if (states.pressedSprite != null || states.disabledSprite != null || states.highlightedSprite != null || states.selectedSprite != null)
            {
                button.spriteState = default;
                changes.Add($"{ButtonSecondaryRootPath} no sprite of its own for a state");
            }

            var themeSprite = button.GetComponent<UiThemeSprite>();
            if (themeSprite == null)
            {
                themeSprite = button.gameObject.AddComponent<UiThemeSprite>();
                changes.Add($"{ButtonSecondaryRootPath} UI Theme Sprite added");
            }

            using (var serialized = new SerializedObject(themeSprite))
            {
                var surface = serialized.FindProperty(ThemeSurfaceField);
                var height = serialized.FindProperty(ThemeHeightField);
                var target = serialized.FindProperty(ThemeTargetField);
                if (surface.intValue != (int)ThemeSurface.SecondaryButton || height.intValue != BakedHeight || target.objectReferenceValue != image)
                {
                    surface.intValue = (int)ThemeSurface.SecondaryButton;
                    height.intValue = BakedHeight;
                    target.objectReferenceValue = image;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changes.Add($"{ButtonSecondaryRootPath} UI Theme Sprite wears the secondary button at {BakedHeight}");
                }
            }

            SetLabelRaise(label, SecondaryLabelRaise, ButtonSecondaryLabelPath, changes);
            return null;
        }

        /// <summary>Gives <paramref name="image"/> <paramref name="sprite"/>, sliced at its own scale, noting a change.</summary>
        private static void SetSlicedFace(Image image, Sprite sprite, string path, List<string> changes)
        {
            if (image.sprite == sprite && image.type == Image.Type.Sliced && Mathf.Approximately(image.pixelsPerUnitMultiplier, OwnScale))
            {
                return;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = OwnScale;
            changes.Add($"{path} wears {sprite.name}, sliced at its own scale");
        }

        /// <summary>Raises <paramref name="label"/> by <paramref name="raise"/> from its parent's middle, its size kept, noting a change.</summary>
        private static void SetLabelRaise(RectTransform label, float raise, string path, List<string> changes)
        {
            var position = new Vector2(0f, raise);
            if (label.anchoredPosition == position)
            {
                return;
            }

            label.anchoredPosition = position;
            changes.Add($"{path} raised {raise} onto the face");
        }

        /// <summary>
        /// Button Round's steps (Module 50): <see cref="ButtonRoundSize"/>
        /// square, wearing the first theme's square icon button whole, with a
        /// <see cref="UiThemeSprite"/> that swaps it for each screen's theme and
        /// no sprite of its own for a state; its icon in the glyph box; and its
        /// press (Module 47). Returns the refusal, or null.
        /// </summary>
        private static string SetButtonRound(GameObject root, ThemeConfig themes, UiConfig config, List<string> changes)
        {
            var icon = FindByPath(root, ButtonRoundIconPath) as RectTransform;
            var button = FindButton(root, ButtonRoundRootPath);
            var image = button == null ? null : button.GetComponent<Image>();
            var missing = new List<string>();
            AddIfMissing(missing, icon, $"a RectTransform at '{ButtonRoundIconPath}'");
            AddIfMissing(missing, button, $"a Button at '{ButtonRoundRootPath}'");
            AddIfMissing(missing, image, $"an Image at '{ButtonRoundRootPath}'");
            if (missing.Count > 0)
            {
                return $"it needs {string.Join(", ", missing)}";
            }

            SetSize((RectTransform)button.transform, new Vector2(ButtonRoundSize, ButtonRoundSize), ButtonRoundRootPath, changes);
            SetWholeFace(image, themes.Themes[0].SurfaceOf(ThemeSurface.IconButton), ButtonRoundRootPath, changes);
            ClearStateSprites(button, ButtonRoundRootPath, changes);
            SetThemeSprite(image, ThemeSurface.IconButton, 0, true, ButtonRoundRootPath, changes);
            SetAnchoredBox(icon, GlyphAnchorMin, GlyphAnchorMax, ButtonRoundIconPath, changes);
            SetPress(button, ButtonRoundRootPath, config, changes);
            return null;
        }

        /// <summary>
        /// Button Close's steps, on its overrides of Button Round (Module 50):
        /// <see cref="ButtonCloseSize"/>, wearing the Theme Config's red square
        /// whole, the same in every theme, so the theme face it inherits from
        /// Button Round is switched off; and its cross in the cross box. Its
        /// press is Button Round's. Returns the refusal, or null.
        /// </summary>
        private static string SetButtonClose(GameObject root, ThemeConfig themes, List<string> changes)
        {
            var icon = FindByPath(root, ButtonCloseIconPath) as RectTransform;
            var cross = icon == null ? null : icon.GetComponent<Image>();
            var button = FindButton(root, ButtonCloseRootPath);
            var image = button == null ? null : button.GetComponent<Image>();
            var missing = new List<string>();
            AddIfMissing(missing, icon, $"a RectTransform at '{ButtonCloseIconPath}'");
            AddIfMissing(missing, cross == null ? null : cross.sprite, $"an Image with a sprite at '{ButtonCloseIconPath}'");
            AddIfMissing(missing, button, $"a Button at '{ButtonCloseRootPath}'");
            AddIfMissing(missing, image, $"an Image at '{ButtonCloseRootPath}'");
            if (missing.Count > 0)
            {
                return $"it needs {string.Join(", ", missing)}";
            }

            SetSize((RectTransform)button.transform, ButtonCloseSize, ButtonCloseRootPath, changes);
            SetWholeFace(image, themes.CloseButton, ButtonCloseRootPath, changes);
            ClearStateSprites(button, ButtonCloseRootPath, changes);
            var themeSprite = button.GetComponent<UiThemeSprite>();
            if (themeSprite != null && themeSprite.enabled)
            {
                themeSprite.enabled = false;
                changes.Add($"{ButtonCloseRootPath} UI Theme Sprite off, so the red face stays in every theme");
            }

            var (crossMin, crossMax) = CrossAnchors(cross.sprite);
            SetAnchoredBox(icon, crossMin, crossMax, ButtonCloseIconPath, changes);
            return null;
        }

        /// <summary>
        /// Level Button's steps (Module 50): <see cref="LevelButtonSize"/>
        /// square, wearing the first theme's level button sliced side to side,
        /// with a <see cref="UiThemeSprite"/> that swaps it for each screen's
        /// theme, and no transition, since its looks are children; over it the
        /// completed look, the green face, stretched over the button with its
        /// check hidden; the locked look, the white rounded shape tinted the
        /// theme's deep with no lip, saved hidden; and the white number over
        /// both, raised onto the face. Then its press (Module 47). Returns the
        /// refusal, or null.
        /// </summary>
        private static string SetLevelButton(GameObject root, ThemeConfig themes, UiConfig config, TMP_FontAsset font, List<string> changes)
        {
            var button = FindButton(root, LevelButtonRootPath);
            var image = button == null ? null : button.GetComponent<Image>();
            var number = FindByPath(root, LevelButtonNumberPath);
            var label = number == null ? null : number.GetComponent<TMP_Text>();
            var completed = FindByPath(root, LevelButtonCompletedPath) as RectTransform;
            var completedImage = completed == null ? null : completed.GetComponent<Image>();
            var check = FindByPath(root, LevelButtonCheckPath);
            var component = root.GetComponent<LevelButton>();
            var missing = new List<string>();
            AddIfMissing(missing, button, $"a Button at '{LevelButtonRootPath}'");
            AddIfMissing(missing, image, $"an Image at '{LevelButtonRootPath}'");
            AddIfMissing(missing, label, $"a TextMeshPro label at '{LevelButtonNumberPath}'");
            AddIfMissing(missing, completedImage, $"an Image at '{LevelButtonCompletedPath}'");
            AddIfMissing(missing, check, $"an object at '{LevelButtonCheckPath}'");
            AddIfMissing(missing, component, $"a Level Button component at '{LevelButtonRootPath}'");
            if (missing.Count > 0)
            {
                return $"it needs {string.Join(", ", missing)}";
            }

            var size = new Vector2(LevelButtonSize, LevelButtonSize);
            SetSize((RectTransform)button.transform, size, LevelButtonRootPath, changes);
            SetSlicedFace(image, themes.Themes[0].SurfaceOf(ThemeSurface.LevelButton), LevelButtonRootPath, changes);
            SetThemeSprite(image, ThemeSurface.LevelButton, 0, true, LevelButtonRootPath, changes);
            ClearStateSprites(button, LevelButtonRootPath, changes);
            if (button.transition != Selectable.Transition.None)
            {
                button.transition = Selectable.Transition.None;
                changes.Add($"{LevelButtonRootPath} no transition: its looks are children");
            }

            SetAnchoredBox(completed, Vector2.zero, Vector2.one, LevelButtonCompletedPath, changes);
            SetSlicedFace(completedImage, themes.LevelButtonPlayed, LevelButtonCompletedPath, changes);
            SetWhite(completedImage, LevelButtonCompletedPath, changes);
            if (check.gameObject.activeSelf)
            {
                check.gameObject.SetActive(false);
                changes.Add($"{LevelButtonCheckPath} hidden: the green face says it");
            }

            var locked = FindByPath(root, LevelButtonLockedPath) as RectTransform;
            if (locked == null)
            {
                var lockedObject = new GameObject(LevelButtonLockedName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UiTint));
                lockedObject.layer = root.layer;
                locked = (RectTransform)lockedObject.transform;
                locked.SetParent(root.transform, false);
                lockedObject.SetActive(false);
                changes.Add($"{LevelButtonLockedPath} added");
            }

            var lockedImage = locked.GetComponent<Image>();
            SetAnchoredBox(locked, Vector2.zero, Vector2.one, LevelButtonLockedPath, changes);
            if (lockedImage.sprite != themes.RoundedShape || lockedImage.type != Image.Type.Sliced
                || !Mathf.Approximately(lockedImage.pixelsPerUnitMultiplier, LockedCornerScale) || lockedImage.raycastTarget)
            {
                lockedImage.sprite = themes.RoundedShape;
                lockedImage.type = Image.Type.Sliced;
                lockedImage.pixelsPerUnitMultiplier = LockedCornerScale;
                lockedImage.raycastTarget = false;
                changes.Add($"{LevelButtonLockedPath} wears the rounded shape at the icon button's corner");
            }

            SetTint(locked.GetComponent<UiTint>(), lockedImage, UiColorRole.Deep, themes.Themes[0].ColorOf(ThemeColor.Deep), LevelButtonLockedPath, changes);
            SetReference(component, LockedLookField, locked.gameObject, LevelButtonRootPath, changes);

            // The looks under the number: completed, then locked, then the number.
            SetSiblingIndex(completed, 0, LevelButtonCompletedPath, changes);
            SetSiblingIndex(locked, 1, LevelButtonLockedPath, changes);
            SetSiblingIndex(number, 2, LevelButtonNumberPath, changes);

            if (label.color != Color.white)
            {
                label.color = Color.white;
                changes.Add($"{LevelButtonNumberPath} white");
            }

            SetLabelRaise((RectTransform)number, LevelNumberRaise, LevelButtonNumberPath, changes);
            SetFont(label, font, LevelButtonNumberPath, changes);
            SetPress(button, LevelButtonRootPath, config, changes);
            return null;
        }

        /// <summary>
        /// Gives <paramref name="label"/> the interface font with the font's
        /// own material, noting a change: the hand-made labels are drawn in it
        /// as every built one is (Module 50).
        /// </summary>
        private static void SetFont(TMP_Text label, TMP_FontAsset font, string path, List<string> changes)
        {
            if (label.font == font && label.fontSharedMaterial == font.material)
            {
                return;
            }

            label.font = font;
            label.fontSharedMaterial = font.material;
            changes.Add($"{path} in {font.name}");
        }

        /// <summary>
        /// One corner of a glyph box: a square <paramref name="share"/> of a
        /// face's height above its lip, centred on that part of the face, as
        /// anchors of a button <paramref name="width"/> by
        /// <paramref name="height"/> whose face stands <paramref name="pad"/>
        /// inside it on every side and carries a lip of <paramref name="lip"/>;
        /// the top-right corner when <paramref name="isMax"/>.
        /// </summary>
        private static Vector2 GlyphBox(float width, float height, float pad, float lip, float share, bool isMax)
        {
            var faceHeight = height - 2f * pad - lip;
            var half = faceHeight * share / 2f;
            var centreY = pad + lip + faceHeight / 2f;
            var sign = isMax ? 1f : -1f;
            return new Vector2((width / 2f + sign * half) / width, (centreY + sign * half) / height);
        }

        /// <summary>Gives <paramref name="rect"/> <paramref name="size"/>, noting a change.</summary>
        private static void SetSize(RectTransform rect, Vector2 size, string path, List<string> changes)
        {
            if (rect.sizeDelta == size)
            {
                return;
            }

            rect.sizeDelta = size;
            changes.Add($"{path} {size.x} by {size.y}");
        }

        /// <summary>Gives <paramref name="image"/> <paramref name="sprite"/>, drawn whole, white so it keeps its colours, noting a change.</summary>
        private static void SetWholeFace(Image image, Sprite sprite, string path, List<string> changes)
        {
            if (image.sprite != sprite || image.type != Image.Type.Simple || image.preserveAspect)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                changes.Add($"{path} wears {sprite.name}, whole");
            }

            SetWhite(image, path, changes);
        }

        /// <summary>Makes <paramref name="image"/> white, so its sprite keeps its colours, noting a change.</summary>
        private static void SetWhite(Image image, string path, List<string> changes)
        {
            if (image.color == Color.white)
            {
                return;
            }

            image.color = Color.white;
            changes.Add($"{path} Image white");
        }

        /// <summary>Clears every sprite <paramref name="button"/> swaps in for a state, so a theme's face is never undone, noting a change.</summary>
        private static void ClearStateSprites(Button button, string path, List<string> changes)
        {
            var states = button.spriteState;
            if (states.pressedSprite == null && states.disabledSprite == null && states.highlightedSprite == null && states.selectedSprite == null)
            {
                return;
            }

            button.spriteState = default;
            changes.Add($"{path} no sprite of its own for a state");
        }

        /// <summary>
        /// Gives <paramref name="image"/>'s object a <see cref="UiThemeSprite"/>
        /// showing <paramref name="surface"/> at <paramref name="height"/> on
        /// it, enabled when <paramref name="isEnabled"/>, noting each change.
        /// </summary>
        private static void SetThemeSprite(Image image, ThemeSurface surface, int height, bool isEnabled, string path, List<string> changes)
        {
            var themeSprite = image.GetComponent<UiThemeSprite>();
            if (themeSprite == null)
            {
                themeSprite = image.gameObject.AddComponent<UiThemeSprite>();
                changes.Add($"{path} UI Theme Sprite added");
            }

            if (themeSprite.enabled != isEnabled)
            {
                themeSprite.enabled = isEnabled;
                changes.Add($"{path} UI Theme Sprite {(isEnabled ? "on" : "off")}");
            }

            using (var serialized = new SerializedObject(themeSprite))
            {
                var surfaceField = serialized.FindProperty(ThemeSurfaceField);
                var heightField = serialized.FindProperty(ThemeHeightField);
                var target = serialized.FindProperty(ThemeTargetField);
                if (surfaceField.intValue != (int)surface || heightField.intValue != height || target.objectReferenceValue != image)
                {
                    surfaceField.intValue = (int)surface;
                    heightField.intValue = height;
                    target.objectReferenceValue = image;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changes.Add($"{path} UI Theme Sprite wears the {surface}");
                }
            }
        }

        /// <summary>Gives <paramref name="tint"/> <paramref name="role"/> over <paramref name="target"/>, coloured <paramref name="colour"/> now, noting each change.</summary>
        private static void SetTint(UiTint tint, Graphic target, UiColorRole role, Color colour, string path, List<string> changes)
        {
            using (var serialized = new SerializedObject(tint))
            {
                var roleField = serialized.FindProperty(TintRoleField);
                var targetField = serialized.FindProperty(TintTargetField);
                if (roleField.intValue != (int)role || targetField.objectReferenceValue != target)
                {
                    roleField.intValue = (int)role;
                    targetField.objectReferenceValue = target;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changes.Add($"{path} UI Tint takes the theme's {role}");
                }
            }

            if (target.color != colour)
            {
                target.color = colour;
                changes.Add($"{path} the first theme's {role}");
            }
        }

        /// <summary>Points <paramref name="component"/>'s serialized <paramref name="field"/> at <paramref name="value"/>, noting a change.</summary>
        private static void SetReference(Object component, string field, Object value, string path, List<string> changes)
        {
            using (var serialized = new SerializedObject(component))
            {
                var property = serialized.FindProperty(field);
                if (property.objectReferenceValue == value)
                {
                    return;
                }

                property.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                changes.Add($"{path} {field} is {value.name}");
            }
        }

        /// <summary>Puts <paramref name="child"/> at <paramref name="index"/> among its siblings, noting a change.</summary>
        private static void SetSiblingIndex(Transform child, int index, string path, List<string> changes)
        {
            if (child.GetSiblingIndex() == index)
            {
                return;
            }

            child.SetSiblingIndex(index);
            changes.Add($"{path} drawn at {index} among its siblings");
        }

        /// <summary>The Button on the object at <paramref name="path"/>; null when either is missing.</summary>
        private static Button FindButton(GameObject root, string path)
        {
            var found = FindByPath(root, path);
            return found == null ? null : found.GetComponent<Button>();
        }

        /// <summary>The rect of the TextMeshPro label at <paramref name="path"/>; null when either is missing.</summary>
        private static RectTransform FindLabel(GameObject root, string path)
        {
            var found = FindByPath(root, path);
            return found == null || found.GetComponent<TMP_Text>() == null ? null : found as RectTransform;
        }

        /// <summary>
        /// Gives <paramref name="button"/>'s object a <see cref="PressFeedback"/>
        /// reading <paramref name="config"/> (Module 47), noting each change:
        /// on the button's own object, whose rect is the face a press scales.
        /// </summary>
        private static void SetPress(Button button, string path, UiConfig config, List<string> changes)
        {
            var press = button.GetComponent<PressFeedback>();
            if (press == null)
            {
                press = button.gameObject.AddComponent<PressFeedback>();
                changes.Add($"{path} Press Feedback added");
            }

            using (var serialized = new SerializedObject(press))
            {
                var field = serialized.FindProperty(PressConfigField);
                if (field.objectReferenceValue != config)
                {
                    field.objectReferenceValue = config;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changes.Add($"{path} Press Feedback reads {UiPrefabBuilder.UiConfigPath}");
                }
            }
        }

        /// <summary>Anchors <paramref name="rect"/> from <paramref name="min"/> to <paramref name="max"/> with no offsets, noting a change.</summary>
        private static void SetAnchoredBox(RectTransform rect, Vector2 min, Vector2 max, string path, List<string> changes)
        {
            if (rect.anchorMin == min && rect.anchorMax == max && rect.anchoredPosition == Vector2.zero && rect.sizeDelta == Vector2.zero)
            {
                return;
            }

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            changes.Add($"{path} anchors {min} to {max}, offsets 0");
        }

        private static void AddIfMissing(List<string> missing, Object found, string what)
        {
            if (found == null)
            {
                missing.Add(what);
            }
        }
    }
}
