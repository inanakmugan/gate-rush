using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Editor;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// <i>Gate Rush → UI → Build UI Art</i> (Module 50, D84): draws the
    /// interface's shapes from <see cref="UiArtRecipe"/> and the theme
    /// config's colours — per theme the board's tray, the square icon button,
    /// the round joker button, the card and the secondary button at every
    /// height the interface draws them at (<see cref="UiPrefabBuilder.CardHeights"/>),
    /// and the tab bar's band; once, the white rounded shape and disc tinted
    /// at runtime, and in the config's fixed colours the green main button
    /// at each of its heights, the gold tag, the streak's gold fill, the
    /// light panel, the player's fixed row, the green plus disc and the white
    /// cog — and each theme's sky from its painting, drawn
    /// towards the theme's body colour by its blend in the recipe
    /// (<see cref="SkyPainter"/>); writes them with their import settings
    /// (<see cref="UiArtImport"/>) and assigns them in the theme config. Run
    /// from the menu, it also makes the logo's font (<see cref="LogoFont"/>)
    /// and the interface's font (<see cref="InterfaceFont"/>), gives the
    /// fallback its scale, and assigns the interface font as the Runtime
    /// Config's Intro Font and TextMeshPro's default font. It runs before
    /// <i>Build UI Prefabs</i>, which draws every text in that font.
    /// </summary>
    /// <remarks>
    /// Every file and every config value is compared before it is written,
    /// so a second run changes nothing. The paintings are read from their
    /// files, so their own import settings are never touched.
    /// </remarks>
    public sealed class UiArtCommand : IRebuildStep
    {
        /// <summary>This command's place in the menu.</summary>
        public const string MenuPath = "Gate Rush/UI/Build UI Art";

        /// <summary>The board's art: one tray per theme. Not packed in the UI atlas.</summary>
        public const string InterfaceFolder = "Assets/Art/Interface";

        /// <summary>The level's skies, one per theme.</summary>
        public const string SkiesFolder = InterfaceFolder + "/Skies";

        /// <summary>The interface's shapes, inside the folder the UI atlas packs.</summary>
        public const string ShapesFolder = InterfaceArtImportRules.SpriteFolder + "/Shapes";

        /// <summary>The names the files of each theme end in, from the first theme to the last.</summary>
        public static readonly IReadOnlyList<string> ThemeNames = Array.AsReadOnly(new[] { "day", "sunset", "night" });

        // The largest size each kind of file imports at: the shapes and the
        // 384-pixel skies are drawn under it, so neither is scaled on import.
        private const int ShapeMaxSize = 512;
        private const int SkyMaxSize = 512;

        private const string LogPrefix = "Build UI Art";

        /// <inheritdoc />
        public string Name => "Build UI Art";

        /// <summary>The Runtime Config, whose Intro Font this command assigns.</summary>
        public const string RuntimeConfigPath = "Assets/Config/RuntimeConfig.asset";

        /// <summary>TextMeshPro's settings, whose default font this command assigns.</summary>
        public const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        private const string IntroFontField = "introFont";
        private const string DefaultFontField = "m_defaultFontAsset";

        /// <inheritdoc />
        public IReadOnlyList<string> Outputs => new List<string>(Paths(DefaultFolders).All) { LogoFont.AssetPath, InterfaceFont.AssetPath };

        /// <summary>The folders of the project's art.</summary>
        public static ArtFolders DefaultFolders => new ArtFolders(InterfaceFolder, SkiesFolder, ShapesFolder);

        /// <summary>Runs this step alone, as its menu item.</summary>
        [MenuItem(MenuPath)]
        public static void BuildFromMenu() => RebuildAllUi.RunAlone(new UiArtCommand());

        /// <inheritdoc />
        public IReadOnlyList<string> CheckInputs(Func<string, bool> willExist)
        {
            var missing = new List<string>();
            if (AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeDefaults.ConfigPath) == null && !willExist(ThemeDefaults.ConfigPath))
            {
                missing.Add($"{ThemeDefaults.ConfigPath} is missing; Apply Theme Defaults makes it.");
            }

            if (!File.Exists(LogoFont.SourceFontPath))
            {
                missing.Add($"{LogoFont.SourceFontPath} is missing; the logo's font is made from it, and the interface font keeps its line box.");
            }

            foreach (var (path, use) in new[]
                     {
                         (InterfaceFont.SourceFontPath, "the interface font is made from it"),
                         (InterfaceFont.FallbackAssetPath, "the interface font falls back on it"),
                         (InterfaceFont.FallbackFontPath, "the fallback's characters are read from it"),
                         (InterfaceFont.ShaderPath, "the interface's text is drawn with it"),
                         (RuntimeConfigPath, "its Intro Font is assigned"),
                         (TmpSettingsPath, "its default font is assigned"),
                     })
            {
                if (!File.Exists(path))
                {
                    missing.Add($"{path} is missing; {use}.");
                }
            }

            foreach (var painting in ThemeDefaults.PaintingPaths)
            {
                if (!File.Exists(painting))
                {
                    missing.Add($"{painting} is missing; the skies are cut from it.");
                }
            }

            return missing;
        }

        /// <inheritdoc />
        public void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeDefaults.ConfigPath);
            if (config == null)
            {
                throw new InvalidOperationException($"{ThemeDefaults.ConfigPath} is missing; run Apply Theme Defaults first.");
            }

            var report = Build(config, DefaultFolders);
            report.Add(LogoFont.Build(LogoFont.AssetPath));
            var font = InterfaceFont.Build(null);
            var assigned = AssignInterfaceFont();
            Debug.Log($"{LogPrefix}: {report}\nThe interface font: {font} {assigned}");
        }

        /// <summary>
        /// Gives the interface font to the Runtime Config's Intro Font and to
        /// TextMeshPro's default font, each only where it differs. Returns one
        /// sentence for the report.
        /// </summary>
        /// <exception cref="InvalidOperationException">An asset is missing.</exception>
        public static string AssignInterfaceFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(InterfaceFont.AssetPath)
                ?? throw new InvalidOperationException($"{InterfaceFont.AssetPath} is missing.");
            var runtime = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(RuntimeConfigPath)
                ?? throw new InvalidOperationException($"{RuntimeConfigPath} is missing.");
            var settings = AssetDatabase.LoadAssetAtPath<TMPro.TMP_Settings>(TmpSettingsPath)
                ?? throw new InvalidOperationException($"{TmpSettingsPath} is missing.");

            var isRuntimeChanged = AssignFont(runtime, IntroFontField, font);
            var isSettingsChanged = AssignFont(settings, DefaultFontField, font);
            return $"Intro Font {(isRuntimeChanged ? "assigned" : "already held it")}; TMP Settings' default font {(isSettingsChanged ? "assigned" : "already held it")}.";
        }

        private static bool AssignFont(Object target, string field, Object font)
        {
            using (var serialized = new SerializedObject(target))
            {
                return SerializedWrites.SaveIfChanged(serialized, SerializedWrites.Set(SerializedWrites.Find(serialized, field), font));
            }
        }

        /// <summary>
        /// Draws every image into <paramref name="folders"/> from
        /// <paramref name="config"/>'s colours and paintings, and assigns them
        /// in <paramref name="config"/>. The tests build into folders of their
        /// own with a config of their own.
        /// </summary>
        /// <exception cref="InvalidOperationException">The config does not hold one theme per name in <see cref="ThemeNames"/>, or a painting cannot be read.</exception>
        public static BuildReport Build(ThemeConfig config, ArtFolders folders)
        {
            var themes = config.Themes;
            if (themes.Count != ThemeNames.Count)
            {
                throw new InvalidOperationException(
                    $"{config.name} holds {themes.Count} themes; Build UI Art draws {ThemeNames.Count}. Run Apply Theme Defaults first.");
            }

            UiArtImport.EnsureFolder(folders.Interface);
            UiArtImport.EnsureFolder(folders.Skies);
            UiArtImport.EnsureFolder(folders.Shapes);

            var paths = Paths(folders);
            var report = new BuildReport();
            var serialized = new SerializedObject(config);
            var isChanged = false;
            var themeArray = SerializedWrites.Find(serialized, "themes");

            for (var i = 0; i < themes.Count; i++)
            {
                var theme = themes[i];
                if (theme == null || theme.Painting == null)
                {
                    throw new InvalidOperationException($"{config.name}: theme {i} has no painting; run Apply Theme Defaults first.");
                }

                var colors = new SurfaceColors(theme.Rim, theme.High, theme.Body, theme.Deep, theme.Ink);
                report.Add(Write(paths.Trays[i], UiArtPainter.PaintTray(colors)));
                report.Add(Write(paths.IconButtons[i], UiArtPainter.PaintIconButton(colors)));
                report.Add(Write(paths.JokerButtons[i], UiArtPainter.PaintJokerButton(colors)));
                for (var h = 0; h < paths.CardHeights.Count; h++)
                {
                    report.Add(Write(paths.Cards[i][h], UiArtPainter.PaintCard(colors, paths.CardHeights[h])));
                }

                for (var h = 0; h < paths.SecondaryButtonHeights.Count; h++)
                {
                    report.Add(Write(paths.SecondaryButtons[i][h], UiArtPainter.PaintSecondaryButton(colors, paths.SecondaryButtonHeights[h])));
                }

                report.Add(Write(paths.TabBands[i], UiArtPainter.PaintTabBand(theme.Rim, theme.Body, theme.Deep)));
                report.Add(Write(paths.LevelButtons[i], UiArtPainter.PaintLevelButton(colors, UiPrefabBuilder.LevelButtonHeight)));
                var sky = SkyPainter.BlendTowards(PaintSky(AssetDatabase.GetAssetPath(theme.Painting)), theme.Body, UiArtRecipe.SkyBodyBlends[i]);
                report.Add(UiArtImport.Write(paths.Skies[i], sky, UiArtRecipe.ShapePixelsPerUnit, SkyMaxSize));

                var element = themeArray.GetArrayElementAtIndex(i);
                isChanged |= Assign(element, "tray", paths.Trays[i]);
                isChanged |= Assign(element, "iconButton", paths.IconButtons[i]);
                isChanged |= Assign(element, "jokerButton", paths.JokerButtons[i]);
                isChanged |= AssignSized(SerializedWrites.Find(element, "cards"), paths.CardHeights, CardPad, paths.Cards[i]);
                isChanged |= AssignSized(SerializedWrites.Find(element, "secondaryButtons"), paths.SecondaryButtonHeights, 0, paths.SecondaryButtons[i]);
                isChanged |= Assign(element, "tabBand", paths.TabBands[i]);
                isChanged |= Assign(element, "levelButton", paths.LevelButtons[i]);
                isChanged |= Assign(element, "sky", paths.Skies[i]);
            }

            // The fixed-colour shapes: their colours are the config's own, the
            // same in every theme. The main button passes its middle colour
            // and shows its light line at the recipe's strength; the others'
            // rim is their top colour, so they show no light line, as in the
            // design.
            var green = new SurfaceColors(
                config.GreenRim, UiArtRecipe.MainButtonRimStrength, config.GreenTop, config.GreenMiddle, UiArtRecipe.MainButtonMiddleStop,
                config.GreenFoot, config.GreenLip, Color.clear);
            var plainGreen = new SurfaceColors(config.GreenTop, config.GreenTop, config.GreenFoot, config.GreenLip, Color.clear);
            var gold = new SurfaceColors(config.GoldTop, config.GoldTop, config.GoldFoot, config.GoldLip, Color.clear);
            var red = new SurfaceColors(config.RedTop, config.RedTop, config.RedFoot, config.RedLip, Color.clear);
            var disabled = new SurfaceColors(config.DisabledTop, config.DisabledTop, config.DisabledFoot, config.DisabledLip, Color.clear);
            report.Add(Write(paths.RoundedShape, UiArtPainter.PaintRoundedShape()));
            report.Add(Write(paths.CircleShape, UiArtPainter.PaintCircleShape()));
            for (var h = 0; h < paths.MainButtonHeights.Count; h++)
            {
                report.Add(Write(paths.MainButtons[h], UiArtPainter.PaintMainButton(green, paths.MainButtonHeights[h])));
                report.Add(Write(paths.DisabledMainButtons[h], UiArtPainter.PaintMainButton(disabled, paths.MainButtonHeights[h])));
            }

            report.Add(Write(paths.GoldTag, UiArtPainter.PaintTag(gold, UiPrefabBuilder.GoldTagHeight)));
            report.Add(Write(paths.GoldFill, UiArtPainter.PaintCapsule(config.GoldTop, config.GoldFoot, UiPrefabBuilder.GoldFillHeight)));
            report.Add(Write(paths.LightPanel, UiArtPainter.PaintLightPanel(config.PanelTop, config.PanelFoot)));
            report.Add(Write(paths.HighlightRow, UiArtPainter.PaintHighlightRow(config.HighlightTop, config.HighlightFoot, UiPrefabBuilder.HighlightRowHeight)));
            report.Add(Write(paths.PlusDisc, UiArtPainter.PaintPlusDisc(plainGreen)));
            report.Add(Write(paths.CogGlyph, UiArtPainter.PaintCogGlyph()));
            report.Add(Write(paths.RedButton, UiArtPainter.PaintMainButton(red, UiPrefabBuilder.RedButtonHeight)));
            report.Add(Write(paths.CloseButton, UiArtPainter.PaintCloseButton(red)));
            report.Add(Write(paths.SwitchOnTrack, UiArtPainter.PaintCapsule(config.SwitchOnTop, config.SwitchOnFoot, UiArtRecipe.SwitchTrackHeightPixels)));
            report.Add(Write(paths.SwitchOffTrack, UiArtPainter.PaintCapsule(config.SwitchOff, config.SwitchOff, UiArtRecipe.SwitchTrackHeightPixels)));
            report.Add(Write(paths.ChevronGlyph, UiArtPainter.PaintChevronGlyph()));
            report.Add(Write(paths.SpeakerGlyph, UiArtPainter.PaintSpeakerGlyph()));
            report.Add(Write(paths.PhoneGlyph, UiArtPainter.PaintPhoneGlyph()));
            report.Add(Write(paths.ShieldGlyph, UiArtPainter.PaintShieldGlyph()));
            report.Add(Write(paths.RaysGlyph, UiArtPainter.PaintRaysGlyph(UiArtRecipe.RaysColour)));
            report.Add(Write(paths.LevelButtonPlayed, UiArtPainter.PaintLevelButton(green, UiPrefabBuilder.LevelButtonHeight)));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "roundedShape"), LoadSprite(paths.RoundedShape));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "circleShape"), LoadSprite(paths.CircleShape));
            isChanged |= AssignSized(SerializedWrites.Find(serialized, "mainButtons"), paths.MainButtonHeights, 0, paths.MainButtons);
            isChanged |= AssignSized(SerializedWrites.Find(serialized, "disabledMainButtons"), paths.MainButtonHeights, 0, paths.DisabledMainButtons);
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "goldTag"), LoadSprite(paths.GoldTag));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "goldFill"), LoadSprite(paths.GoldFill));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "lightPanel"), LoadSprite(paths.LightPanel));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "highlightRow"), LoadSprite(paths.HighlightRow));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "plusDisc"), LoadSprite(paths.PlusDisc));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "cogGlyph"), LoadSprite(paths.CogGlyph));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "redButton"), LoadSprite(paths.RedButton));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "closeButton"), LoadSprite(paths.CloseButton));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "switchOnTrack"), LoadSprite(paths.SwitchOnTrack));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "switchOffTrack"), LoadSprite(paths.SwitchOffTrack));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "chevronGlyph"), LoadSprite(paths.ChevronGlyph));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "speakerGlyph"), LoadSprite(paths.SpeakerGlyph));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "phoneGlyph"), LoadSprite(paths.PhoneGlyph));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "shieldGlyph"), LoadSprite(paths.ShieldGlyph));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "raysGlyph"), LoadSprite(paths.RaysGlyph));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "levelButtonPlayed"), LoadSprite(paths.LevelButtonPlayed));

            report.IsConfigChanged = SerializedWrites.SaveIfChanged(serialized, isChanged);
            return report;
        }

        /// <summary>Every file <see cref="Build"/> writes under <paramref name="folders"/>.</summary>
        public static ArtPaths Paths(ArtFolders folders) => new ArtPaths(folders);

        // The card's shadow margin, on every side: its sprite is drawn this
        // much taller than its face and lip, at each end.
        private const int CardPad = UiArtRecipe.ShadowPadPixels;

        private static UiArtImport.Outcome Write(string path, ArtImage image) =>
            UiArtImport.Write(path, image, UiArtRecipe.ShapePixelsPerUnit, ShapeMaxSize);

        private static bool Assign(SerializedProperty theme, string field, string path) =>
            SerializedWrites.Set(SerializedWrites.Find(theme, field), LoadSprite(path));

        /// <summary>
        /// Fills the <see cref="SizedSprite"/> array <paramref name="array"/>
        /// with one entry per height: the height its Image is drawn at — the
        /// face and lip of <paramref name="heights"/> and the margin of
        /// <paramref name="pad"/> at each end — and the sprite at the path of
        /// the same index. True when anything changed.
        /// </summary>
        private static bool AssignSized(SerializedProperty array, IReadOnlyList<int> heights, int pad, IReadOnlyList<string> paths)
        {
            var isChanged = SerializedWrites.SetArraySize(array, heights.Count);
            for (var i = 0; i < heights.Count; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                isChanged |= SerializedWrites.Set(SerializedWrites.Find(element, "height"), heights[i] + 2 * pad);
                isChanged |= SerializedWrites.Set(SerializedWrites.Find(element, "sprite"), LoadSprite(paths[i]));
            }

            return isChanged;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException($"{path} did not import as a sprite.");
            }

            return sprite;
        }

        /// <summary>The sky of the painting at <paramref name="paintingPath"/>, read from its file.</summary>
        private static ArtImage PaintSky(string paintingPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(paintingPath)))
                {
                    throw new InvalidOperationException($"{paintingPath} could not be read as an image.");
                }

                return SkyPainter.Paint(texture.GetPixels32(), texture.width, texture.height);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        /// <summary>The three folders Build UI Art writes into.</summary>
        public readonly struct ArtFolders
        {
            /// <summary>Creates the set of folders.</summary>
            public ArtFolders(string interfaceFolder, string skies, string shapes)
            {
                Interface = interfaceFolder;
                Skies = skies;
                Shapes = shapes;
            }

            /// <summary>The trays.</summary>
            public string Interface { get; }

            /// <summary>The skies.</summary>
            public string Skies { get; }

            /// <summary>The UI shapes.</summary>
            public string Shapes { get; }
        }

        /// <summary>The path of every file Build UI Art writes, per theme where it draws one per theme.</summary>
        public sealed class ArtPaths
        {
            /// <summary>The paths under <paramref name="folders"/>.</summary>
            public ArtPaths(ArtFolders folders)
            {
                CardHeights = UiPrefabBuilder.CardHeights;
                SecondaryButtonHeights = UiPrefabBuilder.SecondaryButtonHeights;
                MainButtonHeights = UiPrefabBuilder.MainButtonHeights;

                var trays = new string[ThemeNames.Count];
                var icons = new string[ThemeNames.Count];
                var jokers = new string[ThemeNames.Count];
                var cards = new IReadOnlyList<string>[ThemeNames.Count];
                var secondaries = new IReadOnlyList<string>[ThemeNames.Count];
                var bands = new string[ThemeNames.Count];
                var levelButtons = new string[ThemeNames.Count];
                var skies = new string[ThemeNames.Count];
                for (var i = 0; i < ThemeNames.Count; i++)
                {
                    trays[i] = $"{folders.Interface}/tray_{ThemeNames[i]}.png";
                    icons[i] = $"{folders.Shapes}/icon_button_{ThemeNames[i]}.png";
                    jokers[i] = $"{folders.Shapes}/joker_button_{ThemeNames[i]}.png";
                    cards[i] = PerHeight($"{folders.Shapes}/card_{ThemeNames[i]}", CardHeights);
                    secondaries[i] = PerHeight($"{folders.Shapes}/secondary_button_{ThemeNames[i]}", SecondaryButtonHeights);
                    bands[i] = $"{folders.Shapes}/tab_band_{ThemeNames[i]}.png";
                    levelButtons[i] = $"{folders.Shapes}/level_button_{ThemeNames[i]}.png";
                    skies[i] = $"{folders.Skies}/sky_{ThemeNames[i]}.png";
                }

                Trays = trays;
                IconButtons = icons;
                JokerButtons = jokers;
                Cards = cards;
                SecondaryButtons = secondaries;
                TabBands = bands;
                LevelButtons = levelButtons;
                Skies = skies;
                RoundedShape = $"{folders.Shapes}/rounded.png";
                CircleShape = $"{folders.Shapes}/circle.png";
                MainButtons = PerHeight($"{folders.Shapes}/main_button", MainButtonHeights);
                DisabledMainButtons = PerHeight($"{folders.Shapes}/main_button_disabled", MainButtonHeights);
                GoldTag = $"{folders.Shapes}/gold_tag.png";
                GoldFill = $"{folders.Shapes}/gold_fill.png";
                LightPanel = $"{folders.Shapes}/light_panel.png";
                HighlightRow = $"{folders.Shapes}/highlight_row.png";
                PlusDisc = $"{folders.Shapes}/plus_disc.png";
                CogGlyph = $"{folders.Shapes}/cog_glyph.png";
                RedButton = $"{folders.Shapes}/red_button_{UiPrefabBuilder.RedButtonHeight}.png";
                CloseButton = $"{folders.Shapes}/close_button.png";
                SwitchOnTrack = $"{folders.Shapes}/switch_on.png";
                SwitchOffTrack = $"{folders.Shapes}/switch_off.png";
                ChevronGlyph = $"{folders.Shapes}/chevron_glyph.png";
                SpeakerGlyph = $"{folders.Shapes}/speaker_glyph.png";
                PhoneGlyph = $"{folders.Shapes}/phone_glyph.png";
                ShieldGlyph = $"{folders.Shapes}/shield_glyph.png";
                RaysGlyph = $"{folders.Shapes}/rays_glyph.png";
                LevelButtonPlayed = $"{folders.Shapes}/level_button_played.png";

                var all = new List<string>();
                all.AddRange(trays);
                all.AddRange(icons);
                all.AddRange(jokers);
                foreach (var perTheme in cards)
                {
                    all.AddRange(perTheme);
                }

                foreach (var perTheme in secondaries)
                {
                    all.AddRange(perTheme);
                }

                all.AddRange(bands);
                all.AddRange(levelButtons);
                all.AddRange(skies);
                all.Add(RoundedShape);
                all.Add(CircleShape);
                all.AddRange(MainButtons);
                all.AddRange(DisabledMainButtons);
                all.Add(GoldTag);
                all.Add(GoldFill);
                all.Add(LightPanel);
                all.Add(HighlightRow);
                all.Add(PlusDisc);
                all.Add(CogGlyph);
                all.Add(RedButton);
                all.Add(CloseButton);
                all.Add(SwitchOnTrack);
                all.Add(SwitchOffTrack);
                all.Add(ChevronGlyph);
                all.Add(SpeakerGlyph);
                all.Add(PhoneGlyph);
                all.Add(ShieldGlyph);
                all.Add(RaysGlyph);
                all.Add(LevelButtonPlayed);
                All = all;
            }

            /// <summary>The heights the cards are baked at, each its face and lip: <see cref="UiPrefabBuilder.CardHeights"/>.</summary>
            public IReadOnlyList<int> CardHeights { get; }

            /// <summary>The heights the secondary buttons are baked at: <see cref="UiPrefabBuilder.SecondaryButtonHeights"/>.</summary>
            public IReadOnlyList<int> SecondaryButtonHeights { get; }

            /// <summary>The heights the main buttons are baked at: <see cref="UiPrefabBuilder.MainButtonHeights"/>.</summary>
            public IReadOnlyList<int> MainButtonHeights { get; }

            /// <summary>The cards, by theme, then by height in the order of <see cref="CardHeights"/>.</summary>
            public IReadOnlyList<IReadOnlyList<string>> Cards { get; }

            /// <summary>The secondary buttons, by theme, then by height in the order of <see cref="SecondaryButtonHeights"/>.</summary>
            public IReadOnlyList<IReadOnlyList<string>> SecondaryButtons { get; }

            /// <summary>The tab bar's bands, by theme.</summary>
            public IReadOnlyList<string> TabBands { get; }

            /// <summary>The green main buttons, by height in the order of <see cref="MainButtonHeights"/>.</summary>
            public IReadOnlyList<string> MainButtons { get; }

            /// <summary>The main buttons' disabled look, grey in the same shape, by height as <see cref="MainButtons"/>.</summary>
            public IReadOnlyList<string> DisabledMainButtons { get; }

            /// <summary>The gold tag.</summary>
            public string GoldTag { get; }

            /// <summary>The streak track's gold fill.</summary>
            public string GoldFill { get; }

            /// <summary>The light inner panel.</summary>
            public string LightPanel { get; }

            /// <summary>The player's fixed row on Ranks.</summary>
            public string HighlightRow { get; }

            /// <summary>The round green plus button.</summary>
            public string PlusDisc { get; }

            /// <summary>The white cog glyph.</summary>
            public string CogGlyph { get; }

            /// <summary>The red destructive button at <see cref="UiPrefabBuilder.RedButtonHeight"/>.</summary>
            public string RedButton { get; }

            /// <summary>The red square close button.</summary>
            public string CloseButton { get; }

            /// <summary>A switch's track while it is on.</summary>
            public string SwitchOnTrack { get; }

            /// <summary>A switch's track while it is off.</summary>
            public string SwitchOffTrack { get; }

            /// <summary>The white chevron glyph.</summary>
            public string ChevronGlyph { get; }

            /// <summary>The Settings tiles' white glyphs: the speaker, the phone and the shield.</summary>
            public string SpeakerGlyph { get; }

            /// <inheritdoc cref="SpeakerGlyph"/>
            public string PhoneGlyph { get; }

            /// <inheritdoc cref="SpeakerGlyph"/>
            public string ShieldGlyph { get; }

            /// <summary>The gold rays.</summary>
            public string RaysGlyph { get; }

            /// <summary>A played level's green button.</summary>
            public string LevelButtonPlayed { get; }

            /// <summary>The level buttons, by theme.</summary>
            public IReadOnlyList<string> LevelButtons { get; }

            // One file per height: the stem, then the face's and the lip's height.
            private static IReadOnlyList<string> PerHeight(string stem, IReadOnlyList<int> heights) =>
                heights.Select(height => $"{stem}_{height}.png").ToList();

            /// <summary>The trays, by theme.</summary>
            public IReadOnlyList<string> Trays { get; }

            /// <summary>The square icon buttons, by theme.</summary>
            public IReadOnlyList<string> IconButtons { get; }

            /// <summary>The round joker buttons, by theme.</summary>
            public IReadOnlyList<string> JokerButtons { get; }

            /// <summary>The skies, by theme.</summary>
            public IReadOnlyList<string> Skies { get; }

            /// <summary>The white rounded shape.</summary>
            public string RoundedShape { get; }

            /// <summary>The white disc.</summary>
            public string CircleShape { get; }

            /// <summary>Every path above.</summary>
            public IReadOnlyList<string> All { get; }
        }

        /// <summary>How many files a build wrote, reimported and left as they were, and whether the config changed.</summary>
        public sealed class BuildReport
        {
            /// <summary>Files whose bytes were written.</summary>
            public int Written { get; private set; }

            /// <summary>Files whose import settings alone changed.</summary>
            public int Reimported { get; private set; }

            /// <summary>Files already right.</summary>
            public int Unchanged { get; private set; }

            /// <summary>True when a sprite reference in the theme config changed.</summary>
            public bool IsConfigChanged { get; set; }

            /// <summary>Counts one file.</summary>
            public void Add(UiArtImport.Outcome outcome)
            {
                switch (outcome)
                {
                    case UiArtImport.Outcome.Written:
                        Written++;
                        break;
                    case UiArtImport.Outcome.Reimported:
                        Reimported++;
                        break;
                    default:
                        Unchanged++;
                        break;
                }
            }

            /// <inheritdoc />
            public override string ToString() =>
                $"{Written} written, {Reimported} reimported, {Unchanged} unchanged; the theme config {(IsConfigChanged ? "was updated" : "already held them")}.";
        }
    }
}
