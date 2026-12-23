using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// <i>Gate Rush → UI → Rebuild All UI</i> (Module 50): asks once, checks
    /// the inputs of every step before any runs, then runs Apply Theme
    /// Defaults, Build UI Art, Apply Hand-Made Prefab Settings and Build UI
    /// Prefabs in that order, stopping at the first step that fails and naming
    /// it. Each command's own menu item runs its step through
    /// <see cref="RunAlone"/>, the same path with one step.
    /// </summary>
    /// <remarks>
    /// The order puts the colours in the config before the art is drawn from
    /// them, and the art before the prefabs that use it. Every step compares
    /// before it writes and writes whole files only, so after a failure is
    /// fixed a second rebuild redoes only what is still different.
    /// </remarks>
    public static class RebuildAllUi
    {
        /// <summary>This command's place in the menu.</summary>
        public const string MenuPath = "Gate Rush/UI/Rebuild All UI";

        private const string Title = "Rebuild All UI";
        private const string Proceed = "Rebuild";
        private const string Cancel = "Cancel";
        private const string Close = "OK";

        /// <summary>The four steps, in the order they run.</summary>
        public static IReadOnlyList<IRebuildStep> Steps() => new IRebuildStep[]
        {
            new ThemeDefaults(),
            new UiArtCommand(),
            new HandMadePrefabSettings.Step(),
            new UiPrefabBuilder.Step(),
        };

        /// <summary>Asks once, then runs every step.</summary>
        [MenuItem(MenuPath)]
        public static void RebuildFromMenu()
        {
            var steps = Steps();
            var names = new List<string>();
            foreach (var step in steps)
            {
                names.Add(step.Name);
            }

            if (!EditorUtility.DisplayDialog(
                    Title, $"This runs {string.Join(", ", names)}, in that order, and updates what they write.", Proceed, Cancel))
            {
                Debug.Log($"{Title}: cancelled; nothing was written.");
                return;
            }

            Report(Title, Execute(steps));
        }

        /// <summary>Runs <paramref name="step"/> alone, with the same checks and reports: the path of each command's own menu item.</summary>
        public static void RunAlone(IRebuildStep step) => Report(step.Name, Execute(new[] { step }));

        /// <summary>
        /// Checks every step's inputs, each step counting the outputs of the
        /// steps before it as there; when anything is missing, runs nothing.
        /// Otherwise runs the steps in order and stops at the first that
        /// throws. Shows no dialog: <see cref="Report"/> does.
        /// </summary>
        public static RebuildResult Execute(IReadOnlyList<IRebuildStep> steps)
        {
            var missing = new List<string>();
            var earlierOutputs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var step in steps)
            {
                foreach (var problem in step.CheckInputs(earlierOutputs.Contains))
                {
                    missing.Add($"{step.Name}: {problem}");
                }

                earlierOutputs.UnionWith(step.Outputs);
            }

            if (missing.Count > 0)
            {
                return RebuildResult.NotStarted(missing);
            }

            var finished = new List<string>();
            for (var i = 0; i < steps.Count; i++)
            {
                try
                {
                    steps[i].Run();
                }
                catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException || exception is IOException)
                {
                    var notRun = new List<string>();
                    for (var j = i + 1; j < steps.Count; j++)
                    {
                        notRun.Add(steps[j].Name);
                    }

                    return RebuildResult.Stopped(finished, steps[i].Name, exception.Message, notRun);
                }

                finished.Add(steps[i].Name);
            }

            return RebuildResult.Done(finished);
        }

        private static void Report(string title, RebuildResult result)
        {
            var message = result.Describe();
            if (result.IsDone)
            {
                Debug.Log($"{title}: {message}");
                return;
            }

            Debug.LogError($"{title}: {message}");
            EditorUtility.DisplayDialog(title, message, Close);
        }
    }

    /// <summary>What a rebuild did: nothing, for missing inputs; every step; or the steps up to one that failed.</summary>
    public sealed class RebuildResult
    {
        private RebuildResult(
            IReadOnlyList<string> missingInputs, IReadOnlyList<string> finished, string failedStep, string failure,
            IReadOnlyList<string> notRun)
        {
            MissingInputs = missingInputs;
            Finished = finished;
            FailedStep = failedStep;
            Failure = failure;
            NotRun = notRun;
        }

        /// <summary>Every missing input, each naming its step; empty when the steps ran.</summary>
        public IReadOnlyList<string> MissingInputs { get; }

        /// <summary>The steps that finished, in order.</summary>
        public IReadOnlyList<string> Finished { get; }

        /// <summary>The step that failed; null when none did.</summary>
        public string FailedStep { get; }

        /// <summary>Why it failed; null when none did.</summary>
        public string Failure { get; }

        /// <summary>The steps after the failed one, which did not run.</summary>
        public IReadOnlyList<string> NotRun { get; }

        /// <summary>True when every step ran.</summary>
        public bool IsDone => MissingInputs.Count == 0 && FailedStep == null;

        /// <summary>The result when an input was missing: nothing ran.</summary>
        public static RebuildResult NotStarted(IReadOnlyList<string> missing) =>
            new RebuildResult(missing, Array.Empty<string>(), null, null, Array.Empty<string>());

        /// <summary>The result when <paramref name="failedStep"/> threw.</summary>
        public static RebuildResult Stopped(IReadOnlyList<string> finished, string failedStep, string failure, IReadOnlyList<string> notRun) =>
            new RebuildResult(Array.Empty<string>(), finished, failedStep, failure, notRun);

        /// <summary>The result when every step ran.</summary>
        public static RebuildResult Done(IReadOnlyList<string> finished) =>
            new RebuildResult(Array.Empty<string>(), finished, null, null, Array.Empty<string>());

        /// <summary>One paragraph for the Console and the dialog.</summary>
        public string Describe()
        {
            if (MissingInputs.Count > 0)
            {
                return $"nothing was written; these inputs are missing:\n- {string.Join("\n- ", MissingInputs)}";
            }

            if (FailedStep == null)
            {
                return $"done: {string.Join(", ", Finished)}.";
            }

            var finished = Finished.Count > 0
                ? $"{string.Join(", ", Finished)} finished and their output is complete"
                : "no step finished";
            var notRun = NotRun.Count > 0 ? $"; {string.Join(", ", NotRun)} did not run" : string.Empty;
            return $"stopped at {FailedStep}: {Failure} {finished}{notRun}.";
        }
    }
}
