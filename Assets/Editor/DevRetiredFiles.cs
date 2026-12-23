using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// <i>Gate Rush → Dev → Delete Retired Files</i> (Module 50): deletes the
    /// project files the interface no longer uses, from one list,
    /// <see cref="Paths"/>, after a check that nothing still refers to them.
    /// </summary>
    /// <remarks>
    /// <para>The run shows the files it would delete and asks once; it
    /// deletes through the Asset Database, each file with its .meta, and logs
    /// what it deleted. A file already gone is skipped. It refuses the whole
    /// run, deleting nothing, when a path lies outside Assets or names a
    /// folder, when any asset outside the list refers to a listed file, in
    /// Play Mode, and while scripts compile.</para>
    /// <para>When the last file of a listed file's folder is gone, the folder
    /// goes too, but only a folder under <see cref="FontsRoot"/>, where a
    /// font's folder is made for that font alone, or under
    /// <see cref="TextMeshProRoot"/>, whose folders came with the files in
    /// them. A folder that still holds anything stays. One left empty by an
    /// earlier run is deleted by the next.</para>
    /// <para>A sprite atlas refers to a file only when it names that file
    /// itself: an atlas that packs a whole folder holds the folder, so the
    /// files in it are free to go.</para>
    /// <para>Run it after <i>Gate Rush → UI → Rebuild All UI</i>, whose
    /// prefabs and configs then no longer name the retired assets; before
    /// that, the check names the prefab or config that still does, and
    /// nothing is deleted.</para>
    /// </remarks>
    public static class DevRetiredFiles
    {
        private const string MenuPath = "Gate Rush/Dev/Delete Retired Files";
        private const string DialogTitle = "Delete Retired Files";
        private const string LogPrefix = "Delete Retired Files";
        private const string AssetsRoot = "Assets/";
        private const string TitanOneFolder = FontsRoot + "TitanOne/";
        private const string FontAssetFolder = "Assets/Art/Fonts/";
        private const string MetaExtension = ".meta";

        /// <summary>The third-party fonts, each in a folder of its own, which is deleted too when the run leaves it empty.</summary>
        public const string FontsRoot = "Assets/ThirdParty/Fonts/";

        /// <summary>TextMesh Pro's own resources, whose emptied folders are deleted as well.</summary>
        public const string TextMeshProRoot = AssetsRoot + "TextMesh Pro/";

        private const string TmpFontMaterials = TextMeshProRoot + "Resources/Fonts & Materials/";
        private const string TmpSprites = TextMeshProRoot + "Sprites/";
        private const string TmpShaders = TextMeshProRoot + "Shaders/";

        private static readonly string[] AtlasExtensions = { ".spriteatlas", ".spriteatlasv2" };

        /// <summary>
        /// The retired files, the one list the command reads: Titan One's
        /// font asset and its outlined material, which Baloo 2's replaced
        /// (Module 50), and its font file with its licence, which nothing
        /// else is made from; and TextMesh Pro's sample font and sprites, which
        /// shipped only because they lie in a Resources folder, with its four
        /// sample shader graphs, which no material uses and which show their
        /// preview with that font (Module 53).
        /// </summary>
        public static IReadOnlyList<string> Paths { get; } = Array.AsReadOnly(new[]
        {
            FontAssetFolder + "TitanOne-Regular SDF.asset",
            FontAssetFolder + "TitanOne-Regular SDF - Outline Underlay.mat",
            TitanOneFolder + "TitanOne-Regular.ttf",
            TitanOneFolder + "OFL.txt",
            TmpFontMaterials + "LiberationSans SDF.asset",
            TmpFontMaterials + "LiberationSans SDF - Fallback.asset",
            TmpFontMaterials + "LiberationSans SDF - Outline.mat",
            TmpFontMaterials + "LiberationSans SDF - Drop Shadow.mat",
            TextMeshProRoot + "Fonts/LiberationSans.ttf",
            TextMeshProRoot + "Fonts/LiberationSans - OFL.txt",
            TextMeshProRoot + "Resources/Sprite Assets/EmojiOne.asset",
            TmpSprites + "EmojiOne.png",
            TmpSprites + "EmojiOne.json",
            TmpSprites + "EmojiOne Attribution.txt",
            TmpShaders + "TMP_SDF-URP Unlit.shadergraph",
            TmpShaders + "TMP_SDF-URP Lit.shadergraph",
            TmpShaders + "TMP_SDF-HDRP UNLIT.shadergraph",
            TmpShaders + "TMP_SDF-HDRP LIT.shadergraph",
        });

        /// <summary>
        /// What a run over <paramref name="paths"/> would do, deleting
        /// nothing: the files to delete, the paths already gone, the folders
        /// that would be left empty among those that may go, and the
        /// refusals — a path outside Assets, a folder, or an asset outside
        /// the list that refers to a listed file, each naming both. Any
        /// refusal stops the whole run.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="paths"/> is null.</exception>
        public static RetiredFilesCheck Check(IReadOnlyList<string> paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException(nameof(paths));
            }

            var present = new List<string>();
            var missing = new List<string>();
            var refusals = new List<string>();
            foreach (var path in paths)
            {
                if (!IsUnderAssets(path))
                {
                    refusals.Add($"{path} is not under {AssetsRoot}");
                }
                else if (AssetDatabase.IsValidFolder(path) || Directory.Exists(path))
                {
                    refusals.Add($"{path} is a folder; only files are deleted");
                }
                else if (File.Exists(path))
                {
                    present.Add(path);
                }
                else
                {
                    missing.Add(path);
                }
            }

            if (present.Count > 0)
            {
                refusals.AddRange(References(present, new HashSet<string>(paths, StringComparer.Ordinal)));
            }

            var emptied = present.Concat(missing)
                .Select(FolderOf)
                .Distinct(StringComparer.Ordinal)
                .Where(folder => IsEmptyOwnFolderWithout(folder, present))
                .ToList();
            return new RetiredFilesCheck(present, missing, emptied, refusals);
        }

        /// <summary>
        /// Deletes what <paramref name="check"/> found, asking nothing: its
        /// files, each with its .meta, then those of its folders that are
        /// empty once the files are gone. A folder still holding a file, one
        /// that could not be deleted for instance, stays.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="check"/> is null.</exception>
        /// <exception cref="InvalidOperationException"><paramref name="check"/> holds a refusal; nothing was deleted.</exception>
        public static RetiredFilesOutcome Delete(RetiredFilesCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            if (check.Refusals.Count > 0)
            {
                throw new InvalidOperationException($"Refused, nothing was deleted: {string.Join("; ", check.Refusals)}");
            }

            var failed = new List<string>();
            var files = DeleteAll(check.Present, failed);
            var emptied = check.EmptiedFolders.Where(folder => IsEmptyOwnFolderWithout(folder, Array.Empty<string>())).ToList();
            var folders = DeleteAll(emptied, failed);
            return new RetiredFilesOutcome(files, folders, failed);
        }

        /// <summary>Deletes <paramref name="paths"/> through the Asset Database, adds those it could not to <paramref name="failed"/> and returns the rest.</summary>
        private static IReadOnlyList<string> DeleteAll(IReadOnlyList<string> paths, List<string> failed)
        {
            if (paths.Count == 0)
            {
                return paths;
            }

            var refused = new List<string>();
            AssetDatabase.DeleteAssets(paths.ToArray(), refused);
            failed.AddRange(refused);
            return paths.Where(path => !refused.Contains(path)).ToList();
        }

        /// <summary>The folder <paramref name="path"/> lies in, without a closing slash.</summary>
        private static string FolderOf(string path) => path.Substring(0, path.LastIndexOf('/'));

        /// <summary>
        /// True when <paramref name="folder"/> is a folder under
        /// <see cref="FontsRoot"/> or <see cref="TextMeshProRoot"/> that holds
        /// nothing but <paramref name="going"/> and their .meta files.
        /// </summary>
        private static bool IsEmptyOwnFolderWithout(string folder, IReadOnlyList<string> going)
        {
            var isOwn = folder.StartsWith(FontsRoot, StringComparison.Ordinal) || folder.StartsWith(TextMeshProRoot, StringComparison.Ordinal);
            if (!isOwn || !Directory.Exists(folder))
            {
                return false;
            }

            var gone = new HashSet<string>(going.Concat(going.Select(path => path + MetaExtension)), StringComparer.Ordinal);
            return Directory.GetFileSystemEntries(folder).All(entry => gone.Contains(entry.Replace('\\', '/')));
        }

        /// <summary>
        /// One line for each asset outside <paramref name="listed"/> that
        /// refers to one of <paramref name="present"/>, naming both.
        /// </summary>
        private static IEnumerable<string> References(IReadOnlyList<string> present, HashSet<string> listed)
        {
            var targets = new HashSet<string>(present, StringComparer.Ordinal);
            var guids = present.ToDictionary(path => path, AssetDatabase.AssetPathToGUID, StringComparer.Ordinal);
            foreach (var asset in AssetDatabase.GetAllAssetPaths())
            {
                if (!asset.StartsWith(AssetsRoot, StringComparison.Ordinal) || listed.Contains(asset) || AssetDatabase.IsValidFolder(asset))
                {
                    continue;
                }

                if (IsAtlas(asset))
                {
                    // Only a file the atlas names itself; a packed folder is no reference.
                    var text = File.ReadAllText(asset);
                    foreach (var target in present)
                    {
                        if (!string.IsNullOrEmpty(guids[target]) && text.Contains(guids[target]))
                        {
                            yield return $"{asset} refers to {target}";
                        }
                    }

                    continue;
                }

                foreach (var dependency in AssetDatabase.GetDependencies(asset, false))
                {
                    if (targets.Contains(dependency))
                    {
                        yield return $"{asset} refers to {dependency}";
                    }
                }
            }
        }

        private static bool IsUnderAssets(string path) =>
            !string.IsNullOrEmpty(path) && path.StartsWith(AssetsRoot, StringComparison.Ordinal) && !path.Contains("..")
            && path.IndexOf('\\') < 0;

        private static bool IsAtlas(string path) =>
            AtlasExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Tell("Play Mode is running. Stop it first; nothing was deleted.");
                return;
            }

            if (EditorApplication.isCompiling)
            {
                Tell("Scripts are compiling. Wait until they finish; nothing was deleted.");
                return;
            }

            var check = Check(Paths);
            var skipped = check.Missing.Count == 0
                ? string.Empty
                : $"\n\nAlready gone, skipped:\n{string.Join("\n", check.Missing)}";
            if (check.Refusals.Count > 0)
            {
                var why = string.Join("\n", check.Refusals);
                Debug.LogError($"{LogPrefix}: refused, nothing was deleted.\n{why}");
                Tell($"Refused, nothing was deleted:\n{why}{skipped}");
                return;
            }

            if (check.Present.Count == 0 && check.EmptiedFolders.Count == 0)
            {
                Debug.Log($"{LogPrefix}: nothing to delete.{skipped}");
                Tell($"Nothing to delete.{skipped}");
                return;
            }

            var question = string.Join("\n\n", new[]
            {
                Section("Delete these files, each with its .meta?", check.Present),
                Section("Delete these folders, which are then empty?", check.EmptiedFolders),
            }.Where(section => section.Length > 0));
            if (!EditorUtility.DisplayDialog(DialogTitle, $"{question}{skipped}", "Delete", "Cancel"))
            {
                return;
            }

            var outcome = Delete(check);
            Debug.Log($"{LogPrefix}: deleted {outcome.Files.Count} files and {outcome.Folders.Count} empty folders.\n" +
                      $"{string.Join("\n", outcome.Files.Concat(outcome.Folders))}{skipped}");
            if (outcome.Failed.Count > 0)
            {
                Debug.LogError($"{LogPrefix}: could not delete:\n{string.Join("\n", outcome.Failed)}");
            }
        }

        /// <summary><paramref name="heading"/> over <paramref name="paths"/>, one a line; empty when there are none.</summary>
        private static string Section(string heading, IReadOnlyList<string> paths) =>
            paths.Count == 0 ? string.Empty : $"{heading}\n{string.Join("\n", paths)}";

        private static void Tell(string message)
        {
            EditorUtility.DisplayDialog(DialogTitle, message, "OK");
        }
    }

    /// <summary>What <see cref="DevRetiredFiles.Check"/> found: the files to delete, the paths already gone, the folders left empty, and the refusals.</summary>
    public sealed class RetiredFilesCheck
    {
        /// <summary>Takes the four lists as given.</summary>
        public RetiredFilesCheck(
            IReadOnlyList<string> present, IReadOnlyList<string> missing, IReadOnlyList<string> emptiedFolders, IReadOnlyList<string> refusals)
        {
            Present = present;
            Missing = missing;
            EmptiedFolders = emptiedFolders;
            Refusals = refusals;
        }

        /// <summary>The listed files that exist, which a run deletes when there is no refusal.</summary>
        public IReadOnlyList<string> Present { get; }

        /// <summary>The listed paths already gone, which a run skips.</summary>
        public IReadOnlyList<string> Missing { get; }

        /// <summary>The listed files' folders under <see cref="DevRetiredFiles.FontsRoot"/> or <see cref="DevRetiredFiles.TextMeshProRoot"/> that hold nothing once those files are gone, which a run deletes after them.</summary>
        public IReadOnlyList<string> EmptiedFolders { get; }

        /// <summary>Why a run would delete nothing; empty when it may go ahead.</summary>
        public IReadOnlyList<string> Refusals { get; }
    }

    /// <summary>What <see cref="DevRetiredFiles.Delete"/> did: the files and the folders it deleted, and the paths it could not.</summary>
    public sealed class RetiredFilesOutcome
    {
        /// <summary>Takes the three lists as given.</summary>
        public RetiredFilesOutcome(IReadOnlyList<string> files, IReadOnlyList<string> folders, IReadOnlyList<string> failed)
        {
            Files = files;
            Folders = folders;
            Failed = failed;
        }

        /// <summary>The files deleted, each with its .meta.</summary>
        public IReadOnlyList<string> Files { get; }

        /// <summary>The empty folders deleted.</summary>
        public IReadOnlyList<string> Folders { get; }

        /// <summary>The files and folders the Asset Database could not delete.</summary>
        public IReadOnlyList<string> Failed { get; }
    }
}
