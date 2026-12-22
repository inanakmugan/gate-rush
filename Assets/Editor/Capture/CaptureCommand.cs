using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GateRush.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    /// earlier scenes again afterwards.
    /// </summary>
    /// <remarks>
    /// <para>The player's save is never read or written: every scene of the
    /// run starts from a save of its own held in memory
    /// (<see cref="DevSaveOverride"/>), the first one set here just before
    /// Play Mode starts. Any override nobody took is dropped whenever Play
    /// Mode returns to Edit Mode, whatever the reason, and when Play Mode
    /// fails to start, so a later plain Play never starts on a capture save.</para>
    /// <para>The Game view is shown, and when its size is not already the
    /// settings' width and height it is set to them as a named custom
    /// entry; a view that already has that size, through any preset, is
    /// left as it is. Its view type is put back afterwards. A size this run
    /// changed cannot be, since Unity's API cannot reselect the entry
    /// chosen before, and only then does the summary say so.</para>
    /// </remarks>
    [InitializeOnLoad]
    internal static class CaptureCommand
    {
        /// <summary>The one scene that plays levels.</summary>
        public const string LevelScenePath = "Assets/Scenes/Level.unity";

        /// <summary>The command's name in dialogs and logs.</summary>
        public const string Title = "Capture All Screens";

        private const string MenuPath = "Gate Rush/Dev/Capture All Screens";
        private const string PendingKey = "GateRush.Capture.Pending";
        private const string OutputKey = "GateRush.Capture.Output";
        private const string SummaryKey = "GateRush.Capture.Summary";
        private const string ProgressKey = "GateRush.Capture.Progress";
        private const string ViewTypeKey = "GateRush.Capture.ViewType";
        private const string SizeChangedKey = "GateRush.Capture.SizeChanged";
        private const string ScenesKey = "GateRush.Capture.Scenes";

        // One open scene per line in ScenesKey: path, loaded, active.
        private const char SceneLineSeparator = '\n';
        private const char SceneFieldSeparator = '|';
        private const string Yes = "1";

        static CaptureCommand()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
        }

        private static bool IsPending => SessionState.GetBool(PendingKey, false);

        /// <summary>The runner's summary, with the saved and skipped counts, shown when the Editor is back in Edit Mode.</summary>
        public static void LeaveSummary(string summary) => SessionState.SetString(SummaryKey, summary ?? string.Empty);

        /// <summary>Images saved so far, for the summary of a run that ended without one.</summary>
        public static void LeaveProgress(int savedCount) => SessionState.SetInt(ProgressKey, savedCount);

        [MenuItem(MenuPath)]
        private static void Start()
        {
            var refusal = Refusal();
            if (refusal != null)
            {
                Tell(refusal);
                return;
            }

            var settings = CaptureSettings.GetOrCreate();
            var choices = settings.ToChoices();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            if (!IsLevelSceneTheOnlyOpenScene())
            {
                EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single);
            }

            if (!TryPrepare(choices, out var firstSave, out var outputFolder, out var error))
            {
                RestoreScenes(setup);
                Tell(error + "\n\nNothing was captured.");
                return;
            }

            SessionState.SetInt(ViewTypeKey, (int)PlayModeWindow.GetViewType());
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            PlayModeWindow.GetRenderingResolution(out var currentWidth, out var currentHeight);
            var isSizeChanged = currentWidth != (uint)choices.Width || currentHeight != (uint)choices.Height;
            if (isSizeChanged)
            {
                PlayModeWindow.SetCustomRenderingResolution((uint)choices.Width, (uint)choices.Height, choices.GameViewEntryName);
            }

            SessionState.SetBool(SizeChangedKey, isSizeChanged);

            SessionState.SetString(ScenesKey, Encode(setup));
            SessionState.SetString(OutputKey, outputFolder);
            SessionState.EraseString(SummaryKey);
            SessionState.EraseInt(ProgressKey);
            SessionState.SetBool(PendingKey, true);

            // Set last, once nothing can stop Play Mode from being entered
            // but a failure the delayed check below catches.
            DevLevelOverride.Clear();
            DevSaveOverride.Set(firstSave);
            EditorApplication.EnterPlaymode();
            EditorApplication.delayCall += CheckPlayModeStarted;
        }

        private static string Refusal()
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

        // Reads the game's data from the Level scene, checks the settings
        // against it, builds the first save and readies the folders.
        private static bool TryPrepare(CaptureChoices choices, out string firstSave, out string outputFolder, out string error)
        {
            firstSave = null;
            outputFolder = null;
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

            var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, choices.ScreensFolder));
            if (!CaptureFolders.TryRotate(root, out error))
            {
                return false;
            }

            var seeds = new CaptureSeedBook(choices, data, rules);
            firstSave = seeds.Encode(seeds.NewPlayer, DateTime.UtcNow);
            outputFolder = CaptureFolders.LatestOf(root);
            return true;
        }

        // Play Mode refused to start: nothing ran, and the save request is dropped.
        private static void CheckPlayModeStarted()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && IsPending)
            {
                SessionState.SetString(SummaryKey, "Play Mode did not start (are there compile errors?). Nothing was captured.");
                FinishRun();
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                // Whatever the reason Play Mode ended, a capture save nobody
                // took never waits for the next plain Play.
                DevSaveOverride.Clear();
            }

            if (!IsPending)
            {
                return;
            }

            switch (change)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    var settings = CaptureSettings.Load();
                    if (settings == null)
                    {
                        SessionState.SetString(SummaryKey, $"{CaptureSettings.AssetPath} disappeared before the run started.");
                        EditorApplication.ExitPlaymode();
                        return;
                    }

                    var runner = new CaptureRunner(settings.ToChoices(), SessionState.GetString(OutputKey, string.Empty));
                    if (!runner.TryBegin(out var refusal))
                    {
                        SessionState.SetString(SummaryKey, refusal);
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
        private static void FinishRun()
        {
            if (!IsPending)
            {
                return;
            }

            SessionState.EraseBool(PendingKey);
            DevSaveOverride.Clear();
            var output = SessionState.GetString(OutputKey, string.Empty);
            var summary = SessionState.GetString(SummaryKey, string.Empty);
            if (string.IsNullOrEmpty(summary))
            {
                summary = $"The run ended before it finished; {SessionState.GetInt(ProgressKey, 0)} images were saved to {output}.";
            }

            PlayModeWindow.SetViewType((PlayModeWindow.PlayModeViewTypes)SessionState.GetInt(ViewTypeKey, (int)PlayModeWindow.PlayModeViewTypes.GameView));
            var scenes = Decode(SessionState.GetString(ScenesKey, string.Empty));
            if (scenes.Length > 0)
            {
                RestoreScenes(scenes);
            }

            SessionState.EraseString(OutputKey);
            SessionState.EraseString(SummaryKey);
            SessionState.EraseInt(ProgressKey);
            SessionState.EraseInt(ViewTypeKey);
            var isSizeChanged = SessionState.GetBool(SizeChangedKey, false);
            SessionState.EraseBool(SizeChangedKey);
            SessionState.EraseString(ScenesKey);

            if (isSizeChanged)
            {
                var settings = CaptureSettings.Load();
                var entry = settings != null ? settings.ToChoices().GameViewEntryName : string.Empty;
                summary += $"\n\nThe Game view stays on its \"{entry}\" size: Unity cannot select the earlier size again from a script.";
            }

            Debug.Log($"{Title}: {summary}");
            Tell(summary);
        }

        private static void RestoreScenes(SceneSetup[] setup)
        {
            if (setup.Length == 0 || IsSameAsOpen(setup))
            {
                return;
            }

            foreach (var scene in setup)
            {
                if (string.IsNullOrEmpty(scene.path) || !File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, scene.path)))
                {
                    Debug.LogWarning($"{Title}: the earlier scene '{scene.path}' cannot be opened again; the Level scene stays open.");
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

        private static void Tell(string message) => EditorUtility.DisplayDialog(Title, message, "OK");

        private static void Unsubscribe()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.delayCall -= CheckPlayModeStarted;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
        }
    }
}
