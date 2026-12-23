using System;
using System.Collections.Generic;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// <i>Gate Rush → UI → Apply Theme Defaults</i> (Module 50): writes the
    /// spec's themes into <see cref="ConfigPath"/> — each theme's start level,
    /// painting and seven colours, and the colours shared by every theme —
    /// creating the asset when it is missing, linking it from the project's
    /// <see cref="RuntimeConfig"/> and writing there the floor's thin line
    /// (<see cref="RuntimeConfig.DefaultFloorUnderlayCells"/>). This file is where a theme
    /// colour is tuned: the command writes these values back every time it
    /// runs, so a colour changed in the Inspector does not last.
    /// </summary>
    /// <remarks>
    /// It compares each value before it sets it and saves only on a change,
    /// so a second run leaves the asset as it was. The sprites
    /// <i>Build UI Art</i> draws are left alone, except that the list keeps
    /// one entry per theme.
    /// </remarks>
    public sealed class ThemeDefaults : IRebuildStep
    {
        /// <summary>This command's place in the menu.</summary>
        public const string MenuPath = "Gate Rush/UI/Apply Theme Defaults";

        /// <summary>Where the theme config lives.</summary>
        public const string ConfigPath = "Assets/Config/ThemeConfig.asset";

        /// <summary>The front end's paintings, from the first theme to the last.</summary>
        public static readonly IReadOnlyList<string> PaintingPaths = Array.AsReadOnly(new[]
        {
            "Assets/Art/Backgrounds/bg_town_day.png",
            "Assets/Art/Backgrounds/bg_town_sunset.png",
            "Assets/Art/Backgrounds/bg_town_night.png",
        });

        // The campaign levels the themes start at (Module 50): day, sunset, night.
        private static readonly int[] StartLevels = { 1, 11, 21 };

        // Module 50's theme colours, one per theme in the order above.
        private static readonly Color32[] Rim = { Hex(0xA9D0FF), Hex(0xD3B6FF), Hex(0x8E98F5) };
        private static readonly Color32[] High = { Hex(0x5E9BFA), Hex(0x9C72F2), Hex(0x5F69DC) };
        private static readonly Color32[] Body = { Hex(0x3F7DE8), Hex(0x7A50DA), Hex(0x454EBE) };
        private static readonly Color32[] Deep = { Hex(0x2A5CC0), Hex(0x5A37B2), Hex(0x333A98) };
        private static readonly Color32[] Floor = { Hex(0x173B8C), Hex(0x35207A), Hex(0x1A1D5C) };
        private static readonly Color32[] Cell = { Hex(0x1E489F), Hex(0x40298D), Hex(0x23276F) };
        private static readonly Color32[] Ink = { Hex(0x12306F), Hex(0x2A1863), Hex(0x12143F) };

        // Module 50's colours that are the same in every theme.
        private static readonly Color32 GreenTop = Hex(0x8BE85A);
        private static readonly Color32 GreenMiddle = Hex(0x47C22E);
        private static readonly Color32 GreenFoot = Hex(0x3DB427);
        private static readonly Color32 GreenRim = Hex(0xD2FFB0);
        private static readonly Color32 GreenLip = Hex(0x2A8A1C);
        private static readonly Color32 RedTop = Hex(0xFF8288);
        private static readonly Color32 RedFoot = Hex(0xEE4453);
        private static readonly Color32 RedLip = Hex(0xB02638);
        private static readonly Color32 GoldTop = Hex(0xFFD75A);
        private static readonly Color32 GoldFoot = Hex(0xFFA91E);
        private static readonly Color32 GoldLip = Hex(0xC9780B);
        private static readonly Color32 PanelTop = Hex(0xFFFFFF);
        private static readonly Color32 PanelFoot = Hex(0xEEF1FF);
        private static readonly Color32 TagText = Hex(0x6B3A00);
        private static readonly Color32 LossText = Hex(0xEE4453);
        private static readonly Color32 HighlightTop = Hex(0xFFE98F);
        private static readonly Color32 HighlightFoot = Hex(0xFFC94A);
        private static readonly Color32 FirstPlaceRing = Hex(0xFFAE22);
        private static readonly Color32 SecondPlaceRing = Hex(0xA9B6D4);
        private static readonly Color32 ThirdPlaceRing = Hex(0xCF7C3F);
        private static readonly Color32 SwitchOnTop = Hex(0x47C22E);
        private static readonly Color32 SwitchOnFoot = Hex(0x6FD94A);
        private static readonly Color32 SwitchOff = Hex(0xB9BEDA);
        private static readonly Color32 DisabledTop = Hex(0xC9CEE3);
        private static readonly Color32 DisabledFoot = Hex(0xAEB5D1);
        private static readonly Color32 DisabledLip = Hex(0x8A92B5);

        // The UI Config's values Module 50 changed or added: the gold packs'
        // ribbons, the player's highlight on Ranks, the idle tabs' colour, the
        // Store's count and unlock lines, the markers' wins, the Ranks title,
        // "You", the End of Content title and the result's wide Home. The defaults are the UI Config's own field values, so
        // they are written in one place, UiConfig.cs; this command carries
        // them into the asset, which keeps the values it was created with.
        private const string RibbonsField = "ribbons";
        private const string RibbonProductIdField = "productId";
        private const string RibbonTextField = "text";

        private static readonly string[] UiColorFields = { "leaderboardHighlightColor", "idleTabIconColor" };

        private static readonly string[] UiTextFields =
        {
            "jokerCountFormat", "unlocksAtFormat", "markerWinsFormat", "ranksTitle", "youLabel", "endOfContentTitle",
            "resultHomeLabel",
        };

        private const string ThemesField = "themes";
        private const string RuntimeThemeField = "themeConfig";
        private const string FloorUnderlayField = "floorUnderlayCells";

        // The introduction card's tags and title (Module 50).
        private const string IntroTagField = "introSubtitle";
        private const string HowToPlayTagField = "howToPlaySubtitle";
        private const string NewJokerTagField = "newJokerSubtitle";
        private const string IntroTitleColorField = "introTitleColor";
        private const string LogPrefix = "Apply Theme Defaults";

        // The introduction card's picture and button as the last corrections
        // set them: the glow behind the picture, its sprite the round glow
        // the joker bar draws too; the joker's picture, the sparkles and the
        // button's label size, copied from the Runtime Config's own field
        // defaults; and the titles without their exclamation marks.
        private const string IntroGlowSpriteField = "introGlowSprite";
        private const string IntroGlowSpritePath = "Assets/Art/Generated/RoundGlow.png";
        private const string MechanicIntroductionsField = "mechanicIntroductions";
        private const string JokerIntroductionsField = "jokerIntroductions";
        private const string MechanicKeyField = "mechanic";
        private const string JokerKeyField = "joker";
        private const string TitleField = "title";

        private static readonly string[] IntroDefaultFields =
        {
            "introGlowSizeUnits", "introGlowAlpha", "newJokerIconUnits", "introSparkles", "introButtonFontSize",
        };

        /// <summary>How many themes the defaults hold.</summary>
        public static int ThemeCount => StartLevels.Length;

        /// <inheritdoc />
        public string Name => "Apply Theme Defaults";

        /// <inheritdoc />
        public IReadOnlyList<string> Outputs { get; } = Array.AsReadOnly(new[] { ConfigPath, UiPrefabBuilder.UiConfigPath });

        /// <summary>Runs this step alone, as its menu item.</summary>
        [MenuItem(MenuPath)]
        public static void ApplyFromMenu() => RebuildAllUi.RunAlone(new ThemeDefaults());

        /// <summary>The default colour of <paramref name="role"/> in theme <paramref name="index"/>.</summary>
        public static Color DefaultColor(int index, ThemeColor role)
        {
            switch (role)
            {
                case ThemeColor.Rim:
                    return Rim[index];
                case ThemeColor.High:
                    return High[index];
                case ThemeColor.Body:
                    return Body[index];
                case ThemeColor.Deep:
                    return Deep[index];
                case ThemeColor.Floor:
                    return Floor[index];
                case ThemeColor.Cell:
                    return Cell[index];
                case ThemeColor.Ink:
                    return Ink[index];
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "Not a theme colour.");
            }
        }

        /// <summary>The default start level of theme <paramref name="index"/>.</summary>
        public static int DefaultStartLevel(int index) => StartLevels[index];

        /// <inheritdoc />
        public IReadOnlyList<string> CheckInputs(Func<string, bool> willExist)
        {
            var missing = new List<string>();
            foreach (var path in PaintingPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null && !willExist(path))
                {
                    missing.Add($"{path} is missing or is not a sprite.");
                }
            }

            if (!TryFindRuntimeConfig(out _, out var error))
            {
                missing.Add(error);
            }

            if (AssetDatabase.LoadAssetAtPath<Sprite>(IntroGlowSpritePath) == null && !willExist(IntroGlowSpritePath))
            {
                missing.Add($"{IntroGlowSpritePath} is missing or is not a sprite; run Gate Rush → Generate Art.");
            }

            if (AssetDatabase.LoadAssetAtPath<UiConfig>(UiPrefabBuilder.UiConfigPath) == null)
            {
                missing.Add($"{UiPrefabBuilder.UiConfigPath} is missing.");
            }

            return missing;
        }

        /// <inheritdoc />
        public void Run()
        {
            var problems = CheckInputs(_ => false);
            if (problems.Count > 0)
            {
                throw new InvalidOperationException(string.Join(" ", problems));
            }

            var config = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<ThemeConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                Debug.Log($"{LogPrefix}: created {ConfigPath}.");
            }

            var isChanged = Write(config);
            TryFindRuntimeConfig(out var runtimeConfig, out _);
            var isRuntimeChanged = WriteRuntime(runtimeConfig, config);
            var isUiChanged = WriteUiTexts(AssetDatabase.LoadAssetAtPath<UiConfig>(UiPrefabBuilder.UiConfigPath));

            if (!isChanged && !isRuntimeChanged && !isUiChanged)
            {
                Debug.Log($"{LogPrefix}: {ConfigPath}, the Runtime Config and the UI Config already hold the defaults; nothing was written.");
                return;
            }

            var written = new List<string>();
            if (isChanged)
            {
                written.Add($"the theme defaults into {ConfigPath}");
            }

            if (isRuntimeChanged)
            {
                written.Add("the Runtime Config's link to it and floor line");
            }

            if (isUiChanged)
            {
                written.Add($"Module 50's texts and colours into {UiPrefabBuilder.UiConfigPath}");
            }

            Debug.Log($"{LogPrefix}: wrote {string.Join(", and ", written)}.");
        }

        /// <summary>
        /// Writes into <paramref name="uiConfig"/> the values Module 50 gives
        /// it — the gold packs' ribbons, the colours in <see cref="UiColorFields"/>
        /// and the formats and texts in <see cref="UiTextFields"/> — from the UI
        /// Config's own defaults, each where it differs, and saves it when
        /// anything changed. Every other value is left as it is. True when
        /// something changed. Public for the tests.
        /// </summary>
        public static bool WriteUiTexts(UiConfig uiConfig)
        {
            var defaults = ScriptableObject.CreateInstance<UiConfig>();
            try
            {
                var source = new SerializedObject(defaults);
                var target = new SerializedObject(uiConfig);
                var isChanged = false;
                foreach (var field in UiTextFields)
                {
                    isChanged |= SerializedWrites.Set(SerializedWrites.Find(target, field), SerializedWrites.Find(source, field).stringValue);
                }

                foreach (var field in UiColorFields)
                {
                    isChanged |= SerializedWrites.Set(SerializedWrites.Find(target, field), SerializedWrites.Find(source, field).colorValue);
                }

                var sourceRibbons = SerializedWrites.Find(source, RibbonsField);
                var targetRibbons = SerializedWrites.Find(target, RibbonsField);
                isChanged |= SerializedWrites.SetArraySize(targetRibbons, sourceRibbons.arraySize);
                for (var i = 0; i < sourceRibbons.arraySize; i++)
                {
                    var from = sourceRibbons.GetArrayElementAtIndex(i);
                    var to = targetRibbons.GetArrayElementAtIndex(i);
                    isChanged |= SerializedWrites.Set(
                        SerializedWrites.Find(to, RibbonProductIdField), SerializedWrites.Find(from, RibbonProductIdField).stringValue);
                    isChanged |= SerializedWrites.Set(SerializedWrites.Find(to, RibbonTextField), SerializedWrites.Find(from, RibbonTextField).stringValue);
                }

                return SerializedWrites.SaveIfChanged(target, isChanged);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
        }

        /// <summary>
        /// Writes into <paramref name="runtimeConfig"/> what this command
        /// owns there: the link to <paramref name="themeConfig"/>, the
        /// floor's thin line round the tiles
        /// (<see cref="RuntimeConfig.DefaultFloorUnderlayCells"/>), and the
        /// introduction card's gold tag texts and white title (Module 50),
        /// its glow behind the picture, the joker's picture size, the
        /// sparkles, the button's label size and the cards' titles
        /// (<see cref="IntroDefaultFields"/>, from the Runtime Config's own
        /// field defaults), each where it differs, and saves it when anything
        /// changed. Every card's text is left as it is. True when something
        /// changed. Public for the tests.
        /// </summary>
        public static bool WriteRuntime(RuntimeConfig runtimeConfig, ThemeConfig themeConfig)
        {
            var runtime = new SerializedObject(runtimeConfig);
            var isChanged = SerializedWrites.Set(SerializedWrites.Find(runtime, RuntimeThemeField), themeConfig);
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(runtime, FloorUnderlayField), RuntimeConfig.DefaultFloorUnderlayCells);
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(runtime, IntroTagField), RuntimeConfig.DefaultIntroTag);
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(runtime, HowToPlayTagField), RuntimeConfig.DefaultHowToPlayTag);
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(runtime, NewJokerTagField), RuntimeConfig.DefaultNewJokerTag);
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(runtime, IntroTitleColorField), RuntimeConfig.DefaultIntroTitleColor);
            isChanged |= SerializedWrites.Set(
                SerializedWrites.Find(runtime, IntroGlowSpriteField), AssetDatabase.LoadAssetAtPath<Sprite>(IntroGlowSpritePath));

            var defaults = ScriptableObject.CreateInstance<RuntimeConfig>();
            try
            {
                var source = new SerializedObject(defaults);
                foreach (var field in IntroDefaultFields)
                {
                    isChanged |= SerializedWrites.CopyIfDifferent(runtime, source, field);
                }

                isChanged |= WriteTitles(runtime, source, MechanicIntroductionsField, MechanicKeyField);
                isChanged |= WriteTitles(runtime, source, JokerIntroductionsField, JokerKeyField);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }

            return SerializedWrites.SaveIfChanged(runtime, isChanged);
        }

        /// <summary>
        /// Gives every entry of the list <paramref name="listField"/> in
        /// <paramref name="target"/> the title of the entry in
        /// <paramref name="source"/> with the same <paramref name="keyField"/>,
        /// leaving its text and any entry the defaults lack as they are. True
        /// when a title changed.
        /// </summary>
        private static bool WriteTitles(SerializedObject target, SerializedObject source, string listField, string keyField)
        {
            var from = SerializedWrites.Find(source, listField);
            var to = SerializedWrites.Find(target, listField);
            var isChanged = false;
            for (var i = 0; i < to.arraySize; i++)
            {
                var entry = to.GetArrayElementAtIndex(i);
                var key = SerializedWrites.Find(entry, keyField).enumValueIndex;
                for (var j = 0; j < from.arraySize; j++)
                {
                    var defaultEntry = from.GetArrayElementAtIndex(j);
                    if (SerializedWrites.Find(defaultEntry, keyField).enumValueIndex == key)
                    {
                        isChanged |= SerializedWrites.Set(
                            SerializedWrites.Find(entry, TitleField), SerializedWrites.Find(defaultEntry, TitleField).stringValue);
                        break;
                    }
                }
            }

            return isChanged;
        }

        /// <summary>
        /// Writes the defaults into <paramref name="config"/>, value by value
        /// where it differs, and saves it when anything changed. True when
        /// something changed. Public for the tests, which run it on a config
        /// of their own.
        /// </summary>
        public static bool Write(ThemeConfig config)
        {
            var serialized = new SerializedObject(config);
            var isChanged = false;

            var themes = SerializedWrites.Find(serialized, ThemesField);
            isChanged |= SerializedWrites.SetArraySize(themes, ThemeCount);
            for (var i = 0; i < ThemeCount; i++)
            {
                var theme = themes.GetArrayElementAtIndex(i);
                isChanged |= SerializedWrites.Set(SerializedWrites.Find(theme, "startLevel"), StartLevels[i]);
                isChanged |= SerializedWrites.Set(
                    SerializedWrites.Find(theme, "painting"), AssetDatabase.LoadAssetAtPath<Sprite>(PaintingPaths[i]));
                foreach (ThemeColor role in Enum.GetValues(typeof(ThemeColor)))
                {
                    isChanged |= SerializedWrites.Set(SerializedWrites.Find(theme, FieldOf(role)), DefaultColor(i, role));
                }
            }

            var shared = new (string field, Color colour)[]
            {
                ("greenTop", GreenTop), ("greenMiddle", GreenMiddle), ("greenFoot", GreenFoot), ("greenRim", GreenRim),
                ("greenLip", GreenLip), ("redTop", RedTop), ("redFoot", RedFoot), ("redLip", RedLip), ("goldTop", GoldTop),
                ("goldFoot", GoldFoot), ("goldLip", GoldLip), ("panelTop", PanelTop), ("panelFoot", PanelFoot), ("tagText", TagText),
                ("lossText", LossText), ("highlightTop", HighlightTop), ("highlightFoot", HighlightFoot),
                ("firstPlaceRing", FirstPlaceRing), ("secondPlaceRing", SecondPlaceRing), ("thirdPlaceRing", ThirdPlaceRing),
                ("switchOnTop", SwitchOnTop), ("switchOnFoot", SwitchOnFoot), ("switchOff", SwitchOff),
                ("disabledTop", DisabledTop), ("disabledFoot", DisabledFoot), ("disabledLip", DisabledLip),
            };
            foreach (var (field, colour) in shared)
            {
                isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, field), colour);
            }

            return SerializedWrites.SaveIfChanged(serialized, isChanged);
        }

        /// <summary>The project's only Runtime Config; false, with why, when there is none or more than one.</summary>
        public static bool TryFindRuntimeConfig(out RuntimeConfig config, out string error)
        {
            config = null;
            var guids = AssetDatabase.FindAssets($"t:{nameof(RuntimeConfig)}");
            if (guids.Length != 1)
            {
                error = $"the project holds {guids.Length} Runtime Configs; exactly one is expected.";
                return false;
            }

            config = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            error = config == null ? "the Runtime Config could not be loaded." : null;
            return config != null;
        }

        /// <summary>The serialized field of <see cref="Theme"/> holding <paramref name="role"/>.</summary>
        private static string FieldOf(ThemeColor role)
        {
            switch (role)
            {
                case ThemeColor.Rim:
                    return "rim";
                case ThemeColor.High:
                    return "high";
                case ThemeColor.Body:
                    return "body";
                case ThemeColor.Deep:
                    return "deep";
                case ThemeColor.Floor:
                    return "floor";
                case ThemeColor.Cell:
                    return "cell";
                case ThemeColor.Ink:
                    return "ink";
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "Not a theme colour.");
            }
        }

        // A colour from its six hex digits, as the spec writes it, opaque.
        private static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, byte.MaxValue);
    }
}
