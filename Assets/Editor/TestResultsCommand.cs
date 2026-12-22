using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// <i>Gate Rush → Dev → Run Tests And Save Results</i> (Module 50): runs
    /// every Edit Mode test through the Test Runner and writes
    /// <see cref="TestResultsReport"/>'s text to
    /// <see cref="OutputRelativePath"/> under the project's folder, so the
    /// results can be read without the Test Runner window. Logs one line
    /// with the counts and the path.
    /// </summary>
    /// <remarks>
    /// The run is the Test Runner's own and ends after this method returns;
    /// the file is written when it finishes. The callbacks object holds the
    /// runner and lets both go once the file is written, so nothing outlives
    /// the run.
    /// </remarks>
    public static class TestResultsCommand
    {
        /// <summary>This command's place in the menu.</summary>
        public const string MenuPath = "Gate Rush/Dev/Run Tests And Save Results";

        /// <summary>Where the results go, from the project's folder (the one holding Assets).</summary>
        public const string OutputRelativePath = "Claude outputs/tests.txt";

        private const string LogPrefix = "Run Tests And Save Results";

        /// <summary>Starts the Edit Mode run; the file is written when it ends.</summary>
        [MenuItem(MenuPath)]
        public static void RunFromMenu()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.hideFlags = HideFlags.HideAndDontSave;
            api.RegisterCallbacks(new SaveOnFinish(api, OutputPath()));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
            Debug.Log($"{LogPrefix}: the Edit Mode tests are running; the results go to {OutputRelativePath}.");
        }

        /// <summary>The full path of the results file.</summary>
        public static string OutputPath() =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, OutputRelativePath);

        /// <summary>The Test Runner's result tree as plain data.</summary>
        public static TestResultNode ToNode(ITestResultAdaptor result)
        {
            var children = new List<TestResultNode>();
            if (result.HasChildren)
            {
                foreach (var child in result.Children)
                {
                    children.Add(ToNode(child));
                }
            }

            return new TestResultNode(result.FullName, OutcomeOf(result.TestStatus), result.Message, result.StackTrace, children);
        }

        private static TestOutcome OutcomeOf(TestStatus status)
        {
            switch (status)
            {
                case TestStatus.Passed:
                    return TestOutcome.Passed;
                case TestStatus.Failed:
                    return TestOutcome.Failed;
                case TestStatus.Skipped:
                    return TestOutcome.Skipped;
                default:
                    return TestOutcome.Inconclusive;
            }
        }

        /// <summary>Writes the report when the run ends, then lets the runner go.</summary>
        private sealed class SaveOnFinish : ICallbacks
        {
            private readonly TestRunnerApi api;
            private readonly string path;

            public SaveOnFinish(TestRunnerApi api, string path)
            {
                this.api = api;
                this.path = path;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                try
                {
                    var root = ToNode(result);
                    var directory = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    File.WriteAllText(path, TestResultsReport.Format(root));
                    Debug.Log($"{LogPrefix}: {TestResultsReport.Summary(root)} Written to {OutputRelativePath}.");
                }
                catch (IOException exception)
                {
                    Debug.LogError($"{LogPrefix}: could not write {path}: {exception.Message}");
                }
                finally
                {
                    api.UnregisterCallbacks(this);
                    Object.DestroyImmediate(api);
                }
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }
        }
    }
}
