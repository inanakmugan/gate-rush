using System.IO;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Gate Rush > Dev > Measure Performance, the Edit Mode half (Module 52):
    /// plays the real game in the Editor and writes how long its frames take,
    /// their garbage and their draw calls to a text file, with the change
    /// against the file before. Refused for the same reasons as Capture All
    /// Screens (<see cref="PlayRun"/>).
    /// </summary>
    /// <remarks>
    /// The Game view keeps the size it has: a size chosen from a script cannot
    /// be taken back, and nothing changed may be left behind. The size is in
    /// the file, and a file measured at another one says so.
    /// </remarks>
    [InitializeOnLoad]
    internal static class MeasureCommand
    {
        /// <summary>The command's name in dialogs and logs.</summary>
        public const string Title = "Measure Performance";

        private const string MenuPath = "Gate Rush/Dev/Measure Performance";
        private const string KeyPrefix = "GateRush.Measure.";
        private const string NothingDone = "Nothing was measured.";

        private static readonly PlayRun Run = new PlayRun(Title, KeyPrefix, NothingDone, new Command());

        static MeasureCommand()
        {
            Run.Listen();
        }

        /// <summary>The runner's summary, shown when the Editor is back in Edit Mode.</summary>
        public static void LeaveSummary(string summary) => Run.LeaveSummary(summary);

        /// <summary>Situations done so far, for the summary of a run that ended without one.</summary>
        public static void LeaveProgress(int doneCount) => Run.LeaveProgress(doneCount);

        [MenuItem(MenuPath)]
        private static void Start()
        {
            var isWanted = EditorUtility.DisplayDialog(
                Title,
                "The game plays itself for a few minutes. Leave the mouse and the keyboard alone until the summary appears, "
                + "and keep the Editor in front: a run in which the Game view loses focus is thrown away and run again.",
                "Measure",
                "Cancel");
            if (isWanted)
            {
                Run.Start();
            }
        }

        private sealed class Command : IPlayRunCommand
        {
            public bool TryPrepare(out PlayRunPreparation preparation, out string error)
            {
                preparation = null;
                var settings = MeasureSettings.GetOrCreate();
                var problems = settings.Problems();
                if (problems.Count > 0)
                {
                    error = $"{MeasureSettings.AssetPath} has problems:\n" + string.Join("\n", problems);
                    return false;
                }

                if (!CaptureGameData.TryRead(Object.FindAnyObjectByType<LevelBootstrap>(), out var data, out var rules, out error))
                {
                    return false;
                }

                preparation = new PlayRunPreparation
                {
                    FirstSave = MeasureRunner.Save(rules, data, 0),
                    OutputFolder = Path.GetFullPath(Path.Combine(PlayRun.ProjectFolder, settings.OutputFolder))
                };
                return true;
            }

            public string Begin(string outputFolder)
            {
                var settings = MeasureSettings.Load();
                if (settings == null)
                {
                    return $"{MeasureSettings.AssetPath} disappeared before the run started.";
                }

                return new MeasureRunner(settings, outputFolder).TryBegin(out var refusal) ? null : refusal;
            }

            public string UnfinishedSummary(int progress, string outputFolder) =>
                $"The run ended before it finished, after {progress} situations. No file was written.";
        }
    }
}
