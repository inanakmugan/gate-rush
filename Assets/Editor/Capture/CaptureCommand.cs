using System;
using System.IO;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Gate Rush > Dev > Capture All Screens, the Edit Mode half: plays the real
    /// game in the Editor, brings up every screen and popup, and saves one
    /// PNG of each into &lt;screens&gt;/latest with an index.txt. Refused, with
    /// the reason, in Play Mode, while scripts compile or fail to compile,
    /// when an open scene has unsaved changes, and when Play is set to start
    /// from another scene. Opens the Level scene when another is open, and the
    /// earlier scenes again afterwards (<see cref="PlayRun"/>).
    /// </summary>
    /// <remarks>
    /// The Game view is shown, and when its size is not already the
    /// settings' width and height it is set to them as a named custom
    /// entry; a view that already has that size, through any preset, is
    /// left as it is. Its view type is put back afterwards. A size this run
    /// changed cannot be, since Unity's API cannot reselect the entry
    /// chosen before, and only then does the summary say so.
    /// </remarks>
    [InitializeOnLoad]
    internal static class CaptureCommand
    {
        /// <summary>The command's name in dialogs and logs.</summary>
        public const string Title = "Capture All Screens";

        private const string MenuPath = "Gate Rush/Dev/Capture All Screens";
        private const string KeyPrefix = "GateRush.Capture.";
        private const string NothingDone = "Nothing was captured.";

        private static readonly PlayRun Run = new PlayRun(Title, KeyPrefix, NothingDone, new Command());

        static CaptureCommand()
        {
            Run.Listen();
        }

        /// <summary>The runner's summary, with the saved and skipped counts, shown when the Editor is back in Edit Mode.</summary>
        public static void LeaveSummary(string summary) => Run.LeaveSummary(summary);

        /// <summary>Images saved so far, for the summary of a run that ended without one.</summary>
        public static void LeaveProgress(int savedCount) => Run.LeaveProgress(savedCount);

        [MenuItem(MenuPath)]
        private static void Start() => Run.Start();

        private sealed class Command : IPlayRunCommand
        {
            // Reads the game's data from the Level scene, checks the settings
            // against it, builds the first save and readies the folders.
            public bool TryPrepare(out PlayRunPreparation preparation, out string error)
            {
                preparation = null;
                var choices = CaptureSettings.GetOrCreate().ToChoices();
                var bootstrap = Object.FindAnyObjectByType<LevelBootstrap>();
                if (!CaptureGameData.TryRead(bootstrap, out var data, out var rules, out error))
                {
                    return false;
                }

                var problems = choices.Problems(data, rules);
                if (problems.Count > 0)
                {
                    error = $"{CaptureSettings.AssetPath} has problems:\n" + string.Join("\n", problems);
                    return false;
                }

                try
                {
                    CaptureShotList.Build(data, choices);
                }
                catch (InvalidOperationException exception)
                {
                    error = exception.Message;
                    return false;
                }

                var root = Path.GetFullPath(Path.Combine(PlayRun.ProjectFolder, choices.ScreensFolder));
                if (!CaptureFolders.TryRotate(root, out error))
                {
                    return false;
                }

                var seeds = new CaptureSeedBook(choices, data, rules);
                preparation = new PlayRunPreparation
                {
                    FirstSave = seeds.Encode(seeds.NewPlayer, DateTime.UtcNow),
                    OutputFolder = CaptureFolders.LatestOf(root),
                    ViewSize = new Vector2Int(choices.Width, choices.Height),
                    ViewEntryName = choices.GameViewEntryName
                };
                return true;
            }

            public string Begin(string outputFolder)
            {
                var settings = CaptureSettings.Load();
                if (settings == null)
                {
                    return $"{CaptureSettings.AssetPath} disappeared before the run started.";
                }

                return new CaptureRunner(settings.ToChoices(), outputFolder).TryBegin(out var refusal) ? null : refusal;
            }

            public string UnfinishedSummary(int progress, string outputFolder) =>
                $"The run ended before it finished; {progress} images were saved to {outputFolder}.";
        }
    }
}
