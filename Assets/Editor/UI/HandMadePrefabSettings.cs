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
    /// <para>So far: Button Round's icon sits in a smaller, centred glyph box
    /// (a Module 45 follow-up); Button Primary wears the Theme Config's green
    /// main button and Button Secondary the theme's secondary button, which
    /// each screen's theme swaps (Module 50), each label raised onto its
    /// button's face. Every hand-made button answers a press (Module 47):
    /// Button Primary, Button Round and Level Button carry a PressFeedback on
    /// their root, which Button Secondary and Button Close, their variants,
    /// and every nested instance follow. The Top Bar, the Tab Bar and the
    /// Home Page are built by <see cref="UiPrefabBuilder"/> since Module 50.</para>
    /// <para>Every object is found by its exact Hierarchy path. Each value is
    /// compared before it is set, so a run over prefabs that already hold
    /// every value changes nothing and saves nothing; a prefab is saved only
    /// when something changed. A missing object or component refuses that
    /// prefab, and nothing of it is saved.</para>
    /// <para>The glyph box: the Kenney glyphs are drawn about 2 percent right
    /// of and below their file's centre, and a glyph centred on the round
    /// sprite's raised face reads as too high, so the box puts the glyph's
    /// centre at about (0.50, 0.505) of the button, filling about 48 percent
    /// of it.</para>
    /// </remarks>
    public static class HandMadePrefabSettings
    {
        // Button Round.

        /// <summary>Button Round's icon, anchored here with no offsets, so it scales with any button.</summary>
        public static readonly Vector2 GlyphAnchorMin = new Vector2(0.11f, 0.145f);

        /// <inheritdoc cref="GlyphAnchorMin"/>
        public static readonly Vector2 GlyphAnchorMax = new Vector2(0.86f, 0.895f);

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
        public const string LevelButtonPath = "Assets/Prefabs/UI/Level Button.prefab";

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
            ButtonPrimaryPath, ButtonSecondaryPath, ButtonRoundPath, LevelButtonPath,
        });

        /// <summary>Runs this command alone, as its menu item (<see cref="RebuildAllUi.RunAlone"/>).</summary>
        [MenuItem(MenuPath)]
        public static void ApplyFromMenu() => RebuildAllUi.RunAlone(new Step());

        /// <summary>
        /// Applies the settings to Button Primary, Button Secondary, Button
        /// Round and Level Button, and logs one line for each. Returns every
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

            Apply(ButtonPrimaryPath, (root, changes) => SetButtonPrimary(root, themes, config, changes), refusals);
            Apply(ButtonSecondaryPath, (root, changes) => SetButtonSecondary(root, themes, changes), refusals);
            Apply(ButtonRoundPath, (root, changes) => SetButtonRound(root, config, changes), refusals);
            Apply(LevelButtonPath, (root, changes) => SetRootPress(root, LevelButtonRootPath, config, changes), refusals);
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
                foreach (var path in PrefabPaths.Prepend(ThemeDefaults.ConfigPath).Prepend(UiPrefabBuilder.UiConfigPath))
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
        /// raised onto the face; and its press. Its grey disabled sprite
        /// stays. Returns the refusal, or null.
        /// </summary>
        private static string SetButtonPrimary(GameObject root, ThemeConfig themes, UiConfig config, List<string> changes)
        {
            var button = FindButton(root, ButtonPrimaryRootPath);
            var image = button == null ? null : button.GetComponent<Image>();
            var label = FindLabel(root, ButtonPrimaryLabelPath);
            var missing = new List<string>();
            AddIfMissing(missing, button, $"a Button at '{ButtonPrimaryRootPath}'");
            AddIfMissing(missing, image, $"an Image at '{ButtonPrimaryRootPath}'");
            AddIfMissing(missing, label, $"a RectTransform at '{ButtonPrimaryLabelPath}'");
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

            SetLabelRaise(label, PrimaryLabelRaise, ButtonPrimaryLabelPath, changes);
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

        /// <summary>Button Round's steps: its icon in the glyph box, and its press (Module 47). Returns the refusal, or null.</summary>
        private static string SetButtonRound(GameObject root, UiConfig config, List<string> changes)
        {
            var icon = FindByPath(root, ButtonRoundIconPath) as RectTransform;
            var button = FindButton(root, ButtonRoundRootPath);
            var missing = new List<string>();
            AddIfMissing(missing, icon, $"a RectTransform at '{ButtonRoundIconPath}'");
            AddIfMissing(missing, button, $"a Button at '{ButtonRoundRootPath}'");
            if (missing.Count > 0)
            {
                return $"it needs {string.Join(", ", missing)}";
            }

            SetAnchoredBox(icon, GlyphAnchorMin, GlyphAnchorMax, ButtonRoundIconPath, changes);
            SetPress(button, ButtonRoundRootPath, config, changes);
            return null;
        }

        /// <summary>
        /// The steps of a button whose root is its face, Level Button: its
        /// press (Module 47). Returns the refusal, or null.
        /// </summary>
        private static string SetRootPress(GameObject root, string path, UiConfig config, List<string> changes)
        {
            var button = FindButton(root, path);
            if (button == null)
            {
                return $"it needs a Button at '{path}'";
            }

            SetPress(button, path, config, changes);
            return null;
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
