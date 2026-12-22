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
    /// <para>A sprite atlas refers to a file only when it names that file
    /// itself: an atlas that packs a whole folder holds the folder, so the
    /// files in it are free to go.</para>
    /// <para>Run it after <i>Gate Rush → UI → Rebuild All UI</i>, whose
    /// prefabs and configs then no longer name the retired art; before
    /// that, the check names the prefab or config that still does, and
    /// nothing is deleted.</para>
    /// </remarks>
    public static class DevRetiredFiles
    {
        private const string MenuPath = "Gate Rush/Dev/Delete Retired Files";
        private const string DialogTitle = "Delete Retired Files";
        private const string LogPrefix = "Delete Retired Files";
        private const string AssetsRoot = "Assets/";
        private const string SpritesFolder = "Assets/Art/Sprites/UI/";
        private const string GeneratedFolder = "Assets/Art/Generated/";
        private const string EditorUiFolder = "Assets/Editor/UI/";

        private static readonly string[] AtlasExtensions = { ".spriteatlas", ".spriteatlasv2" };

        /// <summary>
        /// The retired files, the one list the command reads, from Module
        /// 50's last round: Button Primary's old grey disabled face, which
        /// the baked disabled main button replaced; and the three board
        /// sprites Generate Art no longer paints — the vignette, the
        /// background ramp and the old floor tile — which nothing has drawn
        /// since the tray and the theme's sky replaced them. None belongs to
        /// a block, a gate, a mechanic or a board effect. And one editor
        /// script, DrawnBounds, whose measures GlyphBounds now gives: nothing
        /// refers to it, and the project compiles with and without it.
        /// </summary>
        public static IReadOnlyList<string> Paths { get; } = Array.AsReadOnly(new[]
        {
            SpritesFolder + "button_rect_grey.png",
            GeneratedFolder + "Vignette.png",
            GeneratedFolder + "BackgroundRamp.png",
            GeneratedFolder + "Floor.png",
            EditorUiFolder + "DrawnBounds.cs",
        });

        /// <summary>
        /// What a run over <paramref name="paths"/> would do, deleting
        /// nothing: the files to delete, the paths already gone, and the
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

            return new RetiredFilesCheck(present, missing, refusals);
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

            if (check.Present.Count == 0)
            {
                Debug.Log($"{LogPrefix}: nothing to delete.{skipped}");
                Tell($"Nothing to delete.{skipped}");
                return;
            }

            var list = string.Join("\n", check.Present);
            if (!EditorUtility.DisplayDialog(DialogTitle, $"Delete these files, each with its .meta?\n{list}{skipped}", "Delete", "Cancel"))
            {
                return;
            }

            var failed = new List<string>();
            AssetDatabase.DeleteAssets(check.Present.ToArray(), failed);
            var deleted = check.Present.Where(path => !failed.Contains(path)).ToList();
            Debug.Log($"{LogPrefix}: deleted {deleted.Count} files.\n{string.Join("\n", deleted)}{skipped}");
            if (failed.Count > 0)
            {
                Debug.LogError($"{LogPrefix}: could not delete:\n{string.Join("\n", failed)}");
            }
        }

        private static void Tell(string message)
        {
            EditorUtility.DisplayDialog(DialogTitle, message, "OK");
        }
    }

    /// <summary>What <see cref="DevRetiredFiles.Check"/> found: the files to delete, the paths already gone, and the refusals.</summary>
    public sealed class RetiredFilesCheck
    {
        /// <summary>Takes the three lists as given.</summary>
        public RetiredFilesCheck(IReadOnlyList<string> present, IReadOnlyList<string> missing, IReadOnlyList<string> refusals)
        {
            Present = present;
            Missing = missing;
            Refusals = refusals;
        }

        /// <summary>The listed files that exist, which a run deletes when there is no refusal.</summary>
        public IReadOnlyList<string> Present { get; }

        /// <summary>The listed paths already gone, which a run skips.</summary>
        public IReadOnlyList<string> Missing { get; }

        /// <summary>Why a run would delete nothing; empty when it may go ahead.</summary>
        public IReadOnlyList<string> Refusals { get; }
    }
}
