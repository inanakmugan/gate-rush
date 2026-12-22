using System;
using System.Collections.Generic;

namespace GateRush.Tests
{
    /// <summary>
    /// The third-party files the 7.8 cleanup took out of the project and the
    /// places Lilita One left, kept as data so
    /// <see cref="ThirdPartyReferenceTests"/> can check that nothing points
    /// at them again.
    /// </summary>
    /// <remarks>
    /// The paths are built from folders and file names rather than written
    /// out, as the cleanup built them: 144 deleted files, the pack folders
    /// that went with them, and Lilita One's three files with their old and
    /// new places.
    /// </remarks>
    public static class RemovedThirdPartyFiles
    {
        /// <summary>The folder every third-party pack lives under.</summary>
        public const string Root = "Assets/ThirdParty";

        /// <summary>Where Lilita One was imported.</summary>
        public const string FontSourceFolder = "Assets/Art/Fonts";

        /// <summary>Lilita One's own folder among the third-party fonts.</summary>
        public const string FontTargetFolder = Root + "/Fonts/LilitaOne";

        /// <summary>Lilita One's licence, beside the font, as Fredoka and Nunito have theirs.</summary>
        public const string FontLicencePath = FontTargetFolder + "/OFL.txt";

        private const string KenneyFolder = Root + "/Kenney";
        private const string AnimalPackFolder = KenneyFolder + "/AnimalPackRedux";
        private const string AnimalPackRoundFolder = AnimalPackFolder + "/Round";
        private const string BoardGameIconsFolder = KenneyFolder + "/BoardGameIcons";
        private const string GameIconsFolder = KenneyFolder + "/GameIcons";
        private const string UiPackFolder = KenneyFolder + "/UIPack";
        private const string GameIconsNetFolder = Root + "/GameIconsNet";
        private const string FredokaFolder = Root + "/Fonts/Fredoka";

        private const string PackLicence = "License.txt";
        private const string PngExtension = ".png";

        private static readonly string[] Animals =
        {
            "bear", "buffalo", "chick", "chicken", "cow", "crocodile", "dog", "duck", "elephant", "frog",
            "giraffe", "goat", "gorilla", "hippo", "horse", "monkey", "moose", "narwhal", "owl", "panda",
            "parrot", "penguin", "pig", "rabbit", "rhino", "sloth", "snake", "walrus", "whale", "zebra",
        };

        private static readonly string[] BoardGameIcons =
        {
            "arrow_horizontal", "award", "crown_a", "exploding", "fire", "hourglass", "pouch", "suit_hearts",
            "timer_100", "token", "tokens_stack",
        };

        private static readonly string[] GameIconsNetIcons = { "cog", "hourglass", "magic-broom", "rocket" };

        private static readonly string[] UnusedGameIcons =
        {
            "gear", "information", "leaderboardsComplex", "locked", "medal1", "shoppingCart", "singleplayer", "star",
            "trophy",
        };

        private static readonly string[] UiPackColourSprites =
        {
            "button_rectangle_depth_flat", "button_rectangle_depth_gradient", "button_rectangle_flat",
            "button_round_depth_flat", "button_round_depth_gradient", "button_square_depth_flat",
            "button_square_depth_gradient", "button_square_flat", "check_square_color", "check_square_grey",
            "icon_checkmark", "icon_cross", "slide_horizontal_color", "slide_horizontal_grey", "star", "star_outline",
        };

        private static readonly string[] UnusedUiPackColours = { "Blue", "Grey", "Red", "Yellow" };
        private const string UiPackGreen = "Green";
        private const string KeptGreenSprite = "icon_checkmark";
        private const string UiPackExtra = "Extra";

        private static readonly string[] UiPackExtraSprites =
        {
            "divider", "icon_arrow_down_light", "icon_arrow_up_light", "icon_play_light", "icon_repeat_light",
            "input_outline_rectangle", "input_rectangle",
        };

        private const string FredokaSemiBold = "Fredoka-SemiBold.ttf";

        private static readonly string[] FontFileNames =
        {
            "LilitaOne-Regular.ttf", "LilitaOne-Regular SDF.asset", "LilitaOne-Regular SDF Outline.asset",
        };

        /// <summary>The files the cleanup deleted, every one under <see cref="Root"/>.</summary>
        /// <remarks>Declared after the name arrays it is built from, since static initializers run in the order written.</remarks>
        public static IReadOnlyList<string> Deleted { get; } = Array.AsReadOnly(BuildDeleted());

        /// <summary>The pack folders the cleanup removed whole.</summary>
        public static IReadOnlyList<string> RemovedFolders { get; } = Array.AsReadOnly(BuildRemovedFolders());

        /// <summary>Lilita One's files where they were imported.</summary>
        public static IReadOnlyList<string> FontOldPaths { get; } = Array.AsReadOnly(BuildFontPaths(FontSourceFolder));

        /// <summary>Lilita One's files where they are now, in the order of <see cref="FontOldPaths"/>.</summary>
        public static IReadOnlyList<string> FontNewPaths { get; } = Array.AsReadOnly(BuildFontPaths(FontTargetFolder));

        private static string[] BuildDeleted()
        {
            var paths = new List<string>();
            AddAll(paths, AnimalPackRoundFolder, Animals);
            paths.Add($"{AnimalPackFolder}/{PackLicence}");
            AddAll(paths, BoardGameIconsFolder, BoardGameIcons);
            paths.Add($"{BoardGameIconsFolder}/{PackLicence}");
            AddAll(paths, GameIconsNetFolder, GameIconsNetIcons);
            paths.Add($"{GameIconsNetFolder}/{PackLicence}");
            AddAll(paths, GameIconsFolder, UnusedGameIcons);
            foreach (var colour in UnusedUiPackColours)
            {
                AddAll(paths, $"{UiPackFolder}/{colour}", UiPackColourSprites);
            }

            foreach (var sprite in UiPackColourSprites)
            {
                if (!string.Equals(sprite, KeptGreenSprite, StringComparison.Ordinal))
                {
                    paths.Add($"{UiPackFolder}/{UiPackGreen}/{sprite}{PngExtension}");
                }
            }

            AddAll(paths, $"{UiPackFolder}/{UiPackExtra}", UiPackExtraSprites);
            paths.Add($"{FredokaFolder}/{FredokaSemiBold}");
            return paths.ToArray();
        }

        private static string[] BuildRemovedFolders()
        {
            var folders = new List<string> { AnimalPackFolder, BoardGameIconsFolder, GameIconsNetFolder, $"{UiPackFolder}/{UiPackExtra}" };
            foreach (var colour in UnusedUiPackColours)
            {
                folders.Add($"{UiPackFolder}/{colour}");
            }

            return folders.ToArray();
        }

        private static string[] BuildFontPaths(string folder)
        {
            var paths = new string[FontFileNames.Length];
            for (var i = 0; i < FontFileNames.Length; i++)
            {
                paths[i] = $"{folder}/{FontFileNames[i]}";
            }

            return paths;
        }

        private static void AddAll(List<string> paths, string folder, IEnumerable<string> names)
        {
            foreach (var name in names)
            {
                paths.Add($"{folder}/{name}{PngExtension}");
            }
        }
    }
}
