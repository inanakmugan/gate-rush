using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// <i>Gate Rush → Dev → Apply Web Build Settings</i> (Module 53): what the
    /// lighter web build needs and only Unity can write. The sprite atlases of
    /// <see cref="ArtAtlases"/> with their import settings, the pictures
    /// imported by their rule, atlases in use in Play Mode, Medium stripping
    /// for the web, a gzip build without Decompression Fallback (D89), and
    /// Unity's splash logo left out.
    /// </summary>
    /// <remarks>
    /// It compares first and changes only what differs, so a second run
    /// changes nothing, and it reads every value back. With a sprite or a
    /// folder missing it changes nothing at all.
    /// </remarks>
    public static class WebBuildSettings
    {
        /// <summary>The command as a person finds it; the tests that need it name it so.</summary>
        public const string CommandName = "Gate Rush > Dev > Apply Web Build Settings";

        /// <summary>The managed stripping of the web build (D88).</summary>
        public const ManagedStrippingLevel Stripping = ManagedStrippingLevel.Medium;

        /// <summary>
        /// The compression of the web build (D89): itch.io sends a gzip data
        /// file on compressed, a Brotli one at its full size.
        /// </summary>
        public const WebGLCompressionFormat Compression = WebGLCompressionFormat.Gzip;

        /// <summary>The packer mode in which sprites come from their atlas in Play Mode as well as in a build.</summary>
        public const SpritePackerMode PackerMode = SpritePackerMode.SpriteAtlasV2;

        private const string MenuPath = "Gate Rush/Dev/Apply Web Build Settings";
        private const string Title = "Apply Web Build Settings";
        private const string WebPlatform = "WebGL";
        private const string DefaultPlatform = "DefaultTexturePlatform";
        private const string NoAtlas = "no atlas";
        private const char PathSeparator = '\n';

        private static readonly Regex GuidPattern = new Regex("guid: ([0-9a-f]{32})", RegexOptions.CultureInvariant);

        /// <summary>Every setting of the command, in the order they are set.</summary>
        public static IReadOnlyList<WantedSetting> Settings()
        {
            var settings = new List<WantedSetting>
            {
                new WantedSetting("Sprite packer mode", PackerMode.ToString(),
                    () => EditorSettings.spritePackerMode.ToString(), () => EditorSettings.spritePackerMode = PackerMode),
                // Before the atlases, which pack what was imported.
                new WantedSetting("Pictures not imported by their rule", Listed(Array.Empty<string>()),
                    () => Listed(WronglyImported()), ImportPictures, TellListed)
            };

            foreach (var plan in ArtAtlases.All())
            {
                settings.Add(new WantedSetting($"Content of the {plan.Name}", Listed(plan.Packables),
                    () => Listed(PackablesIn(plan.Path)), () => WriteContent(plan), TellListed));
                settings.Add(new WantedSetting($"Settings of the {plan.Name}", SettingsText(plan),
                    () => SettingsText(plan.Path), () => WriteSettings(plan)));
            }

            settings.Add(new WantedSetting("Managed stripping for the web", Stripping.ToString(),
                () => PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL).ToString(),
                () => PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, Stripping)));
            settings.Add(new WantedSetting("Web compression format", Compression.ToString(),
                () => PlayerSettings.WebGL.compressionFormat.ToString(), () => PlayerSettings.WebGL.compressionFormat = Compression));
            settings.Add(new WantedSetting("Decompression Fallback", false.ToString(),
                () => PlayerSettings.WebGL.decompressionFallback.ToString(), () => PlayerSettings.WebGL.decompressionFallback = false));
            settings.Add(new WantedSetting("Unity's splash logo", false.ToString(),
                () => PlayerSettings.SplashScreen.showUnityLogo.ToString(), () => PlayerSettings.SplashScreen.showUnityLogo = false));
            return settings;
        }

        /// <summary>The paths the atlas file at <paramref name="atlasPath"/> packs; none when there is no such file.</summary>
        /// <remarks>
        /// Read from the file, because Unity offers no way to ask the asset.
        /// Every GUID in the file is a packable: the project has no variant
        /// atlas and no custom packer, whose references would stand there too.
        /// </remarks>
        public static IReadOnlyList<string> PackablesIn(string atlasPath) =>
            !File.Exists(atlasPath)
                ? new List<string>()
                : GuidPattern.Matches(File.ReadAllText(atlasPath)).Cast<Match>()
                    .Select(match => AssetPathOrGuid(match.Groups[1].Value))
                    .ToList();

        /// <summary>The import settings <paramref name="plan"/> wants, in words.</summary>
        public static string SettingsText(AtlasPlan plan) =>
            Text(plan.MaxPageSize, plan.Compression, true, plan.MaxPageSize, plan.WebFormat, ArtAtlases.Padding, false, false, false, FilterMode.Bilinear, true);

        /// <summary>The import settings of the atlas at <paramref name="atlasPath"/>, in the same words.</summary>
        public static string SettingsText(string atlasPath)
        {
            var importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            if (importer == null)
            {
                return NoAtlas;
            }

            var other = importer.GetPlatformSettings(DefaultPlatform);
            var web = importer.GetPlatformSettings(WebPlatform);
            var packing = importer.packingSettings;
            var texture = importer.textureSettings;
            return Text(other.maxTextureSize, other.textureCompression, web.overridden, web.maxTextureSize, web.format,
                packing.padding, packing.enableRotation, packing.enableTightPacking, texture.generateMipMaps, texture.filterMode,
                importer.includeInBuild);
        }

        private static string AssetPathOrGuid(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? guid : path;
        }

        private static string Text(
            int otherSize, TextureImporterCompression otherCompression, bool isWebOwn, int webSize, TextureImporterFormat webFormat,
            int padding, bool isRotated, bool isTight, bool hasMipMaps, FilterMode filter, bool isInBuild) =>
            $"{(isWebOwn ? $"web pages up to {webSize} in {webFormat}" : "no format of its own for the web")}, "
            + $"other pages up to {otherSize} and {otherCompression}, padding {padding}, rotation {isRotated}, tight packing {isTight}, "
            + $"mipmaps {hasMipMaps}, filter {filter}, in the build {isInBuild}";

        private static void WriteContent(AtlasPlan plan)
        {
            // The whole file anew: its .meta, with the GUID and the import
            // settings, is another file and stays.
            var atlas = new SpriteAtlasAsset();
            try
            {
                atlas.Add(plan.Packables.Select(AssetDatabase.LoadMainAssetAtPath).ToArray());
                SpriteAtlasAsset.Save(atlas, plan.Path);
            }
            finally
            {
                Object.DestroyImmediate(atlas);
            }

            AssetDatabase.ImportAsset(plan.Path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        private static void WriteSettings(AtlasPlan plan)
        {
            var importer = AssetImporter.GetAtPath(plan.Path) as SpriteAtlasImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"{plan.Path} was not imported as a sprite atlas.");
            }

            var packing = importer.packingSettings;
            packing.padding = ArtAtlases.Padding;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            importer.packingSettings = packing;

            var texture = importer.textureSettings;
            texture.generateMipMaps = false;
            texture.filterMode = FilterMode.Bilinear;
            importer.textureSettings = texture;

            var other = importer.GetPlatformSettings(DefaultPlatform);
            other.maxTextureSize = plan.MaxPageSize;
            other.format = TextureImporterFormat.Automatic;
            other.textureCompression = plan.Compression;
            importer.SetPlatformSettings(other);

            var web = importer.GetPlatformSettings(WebPlatform);
            web.overridden = true;
            web.maxTextureSize = plan.MaxPageSize;
            web.format = plan.WebFormat;
            importer.SetPlatformSettings(web);

            importer.includeInBuild = true;
            importer.SaveAndReimport();
        }

        private static IReadOnlyList<string> WronglyImported() =>
            ArtAtlases.Pictures().Where(path => ImporterOf(path).textureCompression != RuleOf(path).Compression).ToList();

        private static void ImportPictures()
        {
            foreach (var path in WronglyImported())
            {
                var importer = ImporterOf(path);
                importer.textureCompression = RuleOf(path).Compression;
                importer.SaveAndReimport();
            }
        }

        private static TextureImporter ImporterOf(string path) =>
            AssetImporter.GetAtPath(path) as TextureImporter
            ?? throw new InvalidOperationException($"{path} is not imported as a texture.");

        private static InterfaceArtImportRules.ImportRule RuleOf(string path) =>
            InterfaceArtImportRules.TryGetRule(path, out var rule)
                ? rule
                : throw new InvalidOperationException($"{path} has no import rule.");

        // Sorted, so the order in a file does not count as a difference.
        private static string Listed(IEnumerable<string> paths) =>
            string.Join(PathSeparator.ToString(), paths.OrderBy(path => path, StringComparer.Ordinal));

        private static string TellListed(string before, string after)
        {
            var earlier = before.Split(new[] { PathSeparator }, StringSplitOptions.RemoveEmptyEntries);
            var later = after.Split(new[] { PathSeparator }, StringSplitOptions.RemoveEmptyEntries);
            return $"{later.Except(earlier).Count()} added, {earlier.Except(later).Count()} taken out, {later.Length} now";
        }

        private static IReadOnlyList<string> MissingFiles() =>
            ArtAtlases.All().SelectMany(plan => plan.Packables)
                .Where(path => !AssetDatabase.IsValidFolder(path) && AssetDatabase.LoadMainAssetAtPath(path) == null)
                .ToList();

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Tell("Play Mode is running. Stop it, then run the command again.");
                return;
            }

            if (EditorApplication.isCompiling)
            {
                Tell("Scripts are compiling. Run the command again once they are done.");
                return;
            }

            var missing = MissingFiles();
            if (missing.Count > 0)
            {
                Tell("Nothing was changed. These files belong in an atlas and are missing:\n" + string.Join("\n", missing));
                return;
            }

            var outcome = SettingsRun.Apply(Settings());
            // The Player and Editor Settings are no assets of the Assets
            // folder; this is the call that writes them to disk.
            AssetDatabase.SaveAssets();
            if (outcome.Exception != null)
            {
                Debug.LogException(outcome.Exception);
            }

            Tell(Report(outcome));
        }

        /// <summary><paramref name="outcome"/> in words.</summary>
        public static string Report(SettingsOutcome outcome)
        {
            if (outcome == null)
            {
                throw new ArgumentNullException(nameof(outcome));
            }

            var changes = outcome.Changes.Count == 0 ? null : "Changed:\n" + string.Join("\n", outcome.Changes);
            if (outcome.Failure == null)
            {
                return changes ?? "Nothing to change: every setting already has its value.";
            }

            var notReached = outcome.NotReached.Count == 0 ? null : "Not looked at:\n" + string.Join("\n", outcome.NotReached);
            return string.Join("\n\n", new[] { "Stopped. " + outcome.Failure, changes ?? "Nothing before it was changed.", notReached }
                .Where(part => part != null));
        }

        private static void Tell(string message)
        {
            Debug.Log($"{Title}: {message}");
            EditorUtility.DisplayDialog(Title, message, "OK");
        }
    }
}
