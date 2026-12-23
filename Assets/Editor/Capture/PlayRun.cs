using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GateRush.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GateRush.Capture.Editor
{
    /// <summary>What a run needs before Play Mode starts, from its own settings.</summary>
    internal sealed class PlayRunPreparation
    {
        /// <summary>The text of the save the first scene starts from.</summary>
        public string FirstSave { get; set; }

        /// <summary>The folder the run writes into.</summary>
        public string OutputFolder { get; set; }

        /// <summary>The Game view's size for the run; null leaves the size as it is.</summary>
        public Vector2Int? ViewSize { get; set; }

        /// <summary>The name of the Game view's custom entry the size is set through.</summary>
        public string ViewEntryName { get; set; } = string.Empty;
    }

    /// <summary>What differs between the commands that play the game (<see cref="PlayRun"/>).</summary>
    internal interface IPlayRunCommand
    {
        /// <summary>Readies the run with the Level scene open. False with the reason, and nothing done.</summary>
        bool TryPrepare(out PlayRunPreparation preparation, out string error);

        /// <summary>Starts the run, now that Play Mode has. Null, or the reason it did not start.</summary>
        string Begin(string outputFolder);

        /// <summary>The summary of a run that ended without leaving one.</summary>
        string UnfinishedSummary(int progress, string outputFolder);
    }

    /// <summary>
    /// The Edit Mode half of a command that plays the real game in the Editor:
    /// refuses with the reason when the game cannot be played now, opens the
    /// Level scene, starts Play Mode on a save held in memory, and afterwards
    /// puts the scenes and the Game view's type back and shows the summary.
    /// Shared by Capture All Screens and Measure Performance.
    /// </summary>
    /// <remarks>
    /// <para>The player's save is never read or written: every scene of a run
    /// starts from a save of its own (<see cref="DevSaveOverride"/>), the first
    /// one set here just before Play Mode starts. Any override nobody took is
    /// dropped whenever Play Mode returns to Edit Mode, whatever the reason,
    /// and when Play Mode fails to start, so a later plain Play never starts
    /// on it.</para>
    /// <para>What must last until Play Mode is over is kept in the editor's
    /// <c>SessionState</c>, under keys of the command's own, because entering
    /// Play Mode may reload the scripts.</para>
    /// </remarks>
    internal sealed class PlayRun
    {
        /// <summary>The one scene that plays levels.</summary>
        public const string LevelScenePath = "Assets/Scenes/Level.unity";

        // One open scene per line under the scenes key: path, loaded, active.
        private const char SceneLineSeparator = '\n';
        private const char SceneFieldSeparator = '|';
        private const string Yes = "1";

        private readonly string title;
        private readonly string nothingDone;
        private readonly IPlayRunCommand command;

        private readonly string pendingKey;
        private readonly string outputKey;
        private readonly string summaryKey;
        private readonly string progressKey;
        private readonly string viewTypeKey;
        private readonly string sizeChangedKey;
        private readonly string viewEntryKey;
        private readonly string scenesKey;

        /// <summary>The run of <paramref name="command"/>.</summary>
        /// <param name="title">The command's name in dialogs and logs.</param>
        /// <param name="keyPrefix">Put before every <c>SessionState</c> key, ending in a dot.</param>
        /// <param name="nothingDone">Added to a message when the run did not start.</param>
        /// <param name="command">What differs from the other commands.</param>
        public PlayRun(string title, string keyPrefix, string nothingDone, IPlayRunCommand command)
        {
            this.title = title;
            this.nothingDone = nothingDone;
            this.command = command;
            pendingKey = keyPrefix + "Pending";
            outputKey = keyPrefix + "Output";
            summaryKey = keyPrefix + "Summary";
            progressKey = keyPrefix + "Progress";
            viewTypeKey = keyPrefix + "ViewType";
            sizeChangedKey = keyPrefix + "SizeChanged";
            viewEntryKey = keyPrefix + "ViewEntry";
            scenesKey = keyPrefix + "Scenes";
        }

        private bool IsPending => SessionState.GetBool(pendingKey, false);

        /// <summary>The project folder: Assets' parent.</summary>
        public static string ProjectFolder => Path.GetDirectoryName(Application.dataPath) ?? string.Empty;

        /// <summary>Follows Play Mode until the scripts reload. Call once, when they have loaded.</summary>
        public void Listen()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
        }

        /// <summary>The run's summary, shown when the Editor is back in Edit Mode.</summary>
        public void LeaveSummary(string summary) => SessionState.SetString(summaryKey, summary ?? string.Empty);

        /// <summary>How much is done so far, for the summary of a run that ended without one.</summary>
        public void LeaveProgress(int doneCount) => SessionState.SetInt(progressKey, doneCount);

        /// <summary>
        /// Why no command may start now, or null: Play Mode runs, scripts
        /// compile or have errors, or an open scene has unsaved changes.
        /// </summary>
        public static string EditorRefusal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return "Play Mode is running. Stop it, then run the command again.";
            }

            if (EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
            {
                return "Scripts are compiling or have compile errors. Run the command again once they compile.";
            }

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                {
                    return $"The open scene '{scene.name}' has unsaved changes. Save or discard them, then run the command again.";
                }
            }

            return null;
        }

        /// <summary>Starts the run, or tells why it does not.</summary>
        public void Start()
        {
            var refusal = EditorRefusal() ?? SceneRefusal();
            if (refusal != null)
            {
                Tell(refusal);
                return;
            }

            var setup = EditorSceneManager.GetSceneManagerSetup();
            if (!IsLevelSceneTheOnlyOpenScene())
            {
                EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single);
            }

            if (!command.TryPrepare(out var preparation, out var error))
            {
                RestoreScenes(setup);
                Tell(error + "\n\n" + nothingDone);
                return;
            }

            SessionState.SetInt(viewTypeKey, (int)PlayModeWindow.GetViewType());
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            SessionState.SetBool(sizeChangedKey, TrySetViewSize(preparation));
            SessionState.SetString(viewEntryKey, preparation.ViewEntryName);

            SessionState.SetString(scenesKey, Encode(setup));
            SessionState.SetString(outputKey, preparation.OutputFolder);
            SessionState.EraseString(summaryKey);
            SessionState.EraseInt(progressKey);
            SessionState.SetBool(pendingKey, true);

            // Set last, once nothing can stop Play Mode from being entered
            // but a failure the delayed check below catches.
            DevLevelOverride.Clear();
            DevSaveOverride.Set(preparation.FirstSave);
            EditorApplication.EnterPlaymode();
            EditorApplication.delayCall += CheckPlayModeStarted;
        }

        /// <summary>Shows <paramref name="message"/> in a dialog under the command's name.</summary>
        public void Tell(string message) => EditorUtility.DisplayDialog(title, message, "OK");

        private static string SceneRefusal()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenePath) == null)
            {
                return $"There is no scene at {LevelScenePath}.";
            }

            var start = EditorSceneManager.playModeStartScene;
            if (start != null && AssetDatabase.GetAssetPath(start) != LevelScenePath)
            {
                return $"Play is set to start from {AssetDatabase.GetAssetPath(start)}. Clear that, then run the command again.";
            }

            return null;
        }

        // Whether the size had to be changed: a view that already has it,
        // through any preset, is left as it is.
        private static bool TrySetViewSize(PlayRunPreparation preparation)
        {
            if (!preparation.ViewSize.HasValue)
            {
                return false;
            }

            var size = preparation.ViewSize.Value;
            PlayModeWindow.GetRenderingResolution(out var width, out var height);
            if (width == (uint)size.x && height == (uint)size.y)
            {
                return false;
            }

            PlayModeWindow.SetCustomRenderingResolution((uint)size.x, (uint)size.y, preparation.ViewEntryName);
            return true;
        }

        // Play Mode refused to start: nothing ran, and the save request is dropped.
        private void CheckPlayModeStarted()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && IsPending)
            {
                LeaveSummary("Play Mode did not start (are there compile errors?). " + nothingDone);
                FinishRun();
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                // Whatever the reason Play Mode ended, a save nobody took
                // never waits for the next plain Play.
                DevSaveOverride.Clear();
            }

            if (!IsPending)
            {
                return;
            }

            switch (change)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    var refusal = command.Begin(SessionState.GetString(outputKey, string.Empty));
                    if (refusal != null)
                    {
                        LeaveSummary(refusal);
                        EditorApplication.ExitPlaymode();
                    }

                    break;
                case PlayModeStateChange.EnteredEditMode:
                    EditorApplication.delayCall += FinishRun;
                    break;
            }
        }

        // Back in Edit Mode: the view type and the scenes are put back, then
        // the summary is shown.
        private void FinishRun()
        {
            if (!IsPending)
            {
                return;
            }

            SessionState.EraseBool(pendingKey);
            DevSaveOverride.Clear();
            var summary = SessionState.GetString(summaryKey, string.Empty);
            if (string.IsNullOrEmpty(summary))
            {
                summary = command.UnfinishedSummary(
                    SessionState.GetInt(progressKey, 0), SessionState.GetString(outputKey, string.Empty));
            }

            PlayModeWindow.SetViewType((PlayModeWindow.PlayModeViewTypes)SessionState.GetInt(viewTypeKey, (int)PlayModeWindow.PlayModeViewTypes.GameView));
            var scenes = Decode(SessionState.GetString(scenesKey, string.Empty));
            if (scenes.Length > 0)
            {
                RestoreScenes(scenes);
            }

            if (SessionState.GetBool(sizeChangedKey, false))
            {
                summary += $"\n\nThe Game view stays on its \"{SessionState.GetString(viewEntryKey, string.Empty)}\" size: Unity cannot select the earlier size again from a script.";
            }

            SessionState.EraseString(outputKey);
            SessionState.EraseString(summaryKey);
            SessionState.EraseInt(progressKey);
            SessionState.EraseInt(viewTypeKey);
            SessionState.EraseBool(sizeChangedKey);
            SessionState.EraseString(viewEntryKey);
            SessionState.EraseString(scenesKey);

            Debug.Log($"{title}: {summary}");
            Tell(summary);
        }

        private void RestoreScenes(SceneSetup[] setup)
        {
            if (setup.Length == 0 || IsSameAsOpen(setup))
            {
                return;
            }

            foreach (var scene in setup)
            {
                if (string.IsNullOrEmpty(scene.path) || !File.Exists(Path.Combine(ProjectFolder, scene.path)))
                {
                    Debug.LogWarning($"{title}: the earlier scene '{scene.path}' cannot be opened again; the Level scene stays open.");
                    return;
                }
            }

            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        private static bool IsSameAsOpen(SceneSetup[] setup) =>
            setup.Length == 1 && SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == setup[0].path;

        private static bool IsLevelSceneTheOnlyOpenScene() =>
            SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == LevelScenePath;

        private static string Encode(SceneSetup[] setup)
        {
            var text = new StringBuilder();
            foreach (var scene in setup)
            {
                text.Append(scene.path).Append(SceneFieldSeparator)
                    .Append(scene.isLoaded ? Yes : string.Empty).Append(SceneFieldSeparator)
                    .Append(scene.isActive ? Yes : string.Empty).Append(SceneLineSeparator);
            }

            return text.ToString();
        }

        private static SceneSetup[] Decode(string text)
        {
            var scenes = new List<SceneSetup>();
            foreach (var line in text.Split(new[] { SceneLineSeparator }, StringSplitOptions.RemoveEmptyEntries))
            {
                var fields = line.Split(SceneFieldSeparator);
                if (fields.Length < 3 || fields[0].Length == 0)
                {
                    continue;
                }

                scenes.Add(new SceneSetup { path = fields[0], isLoaded = fields[1] == Yes, isActive = fields[2] == Yes });
            }

            return scenes.ToArray();
        }

        private void Unsubscribe()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.delayCall -= CheckPlayModeStarted;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
        }
    }
}
