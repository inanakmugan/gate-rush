using System;
using System.Collections.Generic;
using System.IO;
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
    /// config's colours — per theme the board's tray, the square icon button
    /// and the round joker button; once, the white rounded shape and disc
    /// tinted at runtime — and each theme's sky from its painting, drawn
    /// towards the theme's body colour by its blend in the recipe
    /// (<see cref="SkyPainter"/>); writes them with their import settings
    /// (<see cref="UiArtImport"/>) and assigns them in the theme config.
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

        /// <inheritdoc />
        public IReadOnlyList<string> Outputs => Paths(DefaultFolders).All;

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
            Debug.Log($"{LogPrefix}: {report}");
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
                report.Add(UiArtImport.Write(paths.Trays[i], UiArtPainter.PaintTray(colors), UiArtRecipe.ShapePixelsPerUnit, ShapeMaxSize));
                report.Add(UiArtImport.Write(paths.IconButtons[i], UiArtPainter.PaintIconButton(colors), UiArtRecipe.ShapePixelsPerUnit, ShapeMaxSize));
                report.Add(UiArtImport.Write(paths.JokerButtons[i], UiArtPainter.PaintJokerButton(colors), UiArtRecipe.ShapePixelsPerUnit, ShapeMaxSize));
                var sky = SkyPainter.BlendTowards(PaintSky(AssetDatabase.GetAssetPath(theme.Painting)), theme.Body, UiArtRecipe.SkyBodyBlends[i]);
                report.Add(UiArtImport.Write(paths.Skies[i], sky, UiArtRecipe.ShapePixelsPerUnit, SkyMaxSize));

                var element = themeArray.GetArrayElementAtIndex(i);
                isChanged |= Assign(element, "tray", paths.Trays[i]);
                isChanged |= Assign(element, "iconButton", paths.IconButtons[i]);
                isChanged |= Assign(element, "jokerButton", paths.JokerButtons[i]);
                isChanged |= Assign(element, "sky", paths.Skies[i]);
            }

            report.Add(UiArtImport.Write(paths.RoundedShape, UiArtPainter.PaintRoundedShape(), UiArtRecipe.ShapePixelsPerUnit, ShapeMaxSize));
            report.Add(UiArtImport.Write(paths.CircleShape, UiArtPainter.PaintCircleShape(), UiArtRecipe.ShapePixelsPerUnit, ShapeMaxSize));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "roundedShape"), LoadSprite(paths.RoundedShape));
            isChanged |= SerializedWrites.Set(SerializedWrites.Find(serialized, "circleShape"), LoadSprite(paths.CircleShape));

            report.IsConfigChanged = SerializedWrites.SaveIfChanged(serialized, isChanged);
            return report;
        }

        /// <summary>Every file <see cref="Build"/> writes under <paramref name="folders"/>.</summary>
        public static ArtPaths Paths(ArtFolders folders) => new ArtPaths(folders);

        private static bool Assign(SerializedProperty theme, string field, string path) =>
            SerializedWrites.Set(SerializedWrites.Find(theme, field), LoadSprite(path));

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
                var trays = new string[ThemeNames.Count];
                var icons = new string[ThemeNames.Count];
                var jokers = new string[ThemeNames.Count];
                var skies = new string[ThemeNames.Count];
                for (var i = 0; i < ThemeNames.Count; i++)
                {
                    trays[i] = $"{folders.Interface}/tray_{ThemeNames[i]}.png";
                    icons[i] = $"{folders.Shapes}/icon_button_{ThemeNames[i]}.png";
                    jokers[i] = $"{folders.Shapes}/joker_button_{ThemeNames[i]}.png";
                    skies[i] = $"{folders.Skies}/sky_{ThemeNames[i]}.png";
                }

                Trays = trays;
                IconButtons = icons;
                JokerButtons = jokers;
                Skies = skies;
                RoundedShape = $"{folders.Shapes}/rounded.png";
                CircleShape = $"{folders.Shapes}/circle.png";

                var all = new List<string>();
                all.AddRange(trays);
                all.AddRange(icons);
                all.AddRange(jokers);
                all.AddRange(skies);
                all.Add(RoundedShape);
                all.Add(CircleShape);
                All = all;
            }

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
