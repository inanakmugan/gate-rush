using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GateRush.Core;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The Play Mode half of Gate Rush > Dev > Capture All Screens. Created by
    /// <see cref="CaptureCommand"/> once Play Mode has started on the Level
    /// scene with the first capture save; advances one step per
    /// <see cref="EditorApplication.update"/>. Each scenario loads the Level
    /// scene again on a save of its own (<see cref="DevSaveOverride"/>),
    /// reaches its states through the real buttons of the real prefabs, or
    /// the views' own interfaces where no quick path exists, and saves the
    /// Game view. A state that does not appear within the timeout skips the
    /// rest of its scenario with the reason; the next scenario starts clean.
    /// At the end it writes index.txt, leaves the summary for the Editor side
    /// and exits Play Mode.
    /// </summary>
    /// <remarks>
    /// Time counts toward a wait only while the Editor is the focused window
    /// (<see cref="EditorApplication.isFocused"/>) and not paused: the game
    /// may stop stepping when the Editor loses focus, and a wait must not
    /// time out because of it. Nothing of this exists in a build or during a
    /// normal Play: the object lives only from its update subscription.
    /// </remarks>
    internal sealed partial class CaptureRunner
    {
        private const string StartupName = "startup";

        // ScreenCapture's own value for "no supersampling": the image is the
        // Game view's size. Not a tunable.
        private const int NoSuperSize = 1;

        // A ScrollRect's normalized ends. Not tunables.
        private const float ScrollTop = 1f;
        private const float ScrollBottom = 0f;

        private readonly CaptureChoices choices;
        private readonly string outputFolder;
        private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private readonly List<CaptureShot> saved = new List<CaptureShot>();
        private readonly List<SkippedCapture> skipped = new List<SkippedCapture>();
        private readonly List<Scenario> scenarios = new List<Scenario>();

        private Wait wait;
        private Scenario current;
        private int nextScenario;
        private bool isStarted;
        private bool isDone;

        // Seconds counted while the Editor is in front and not paused, and
        // the editor time of the last tick.
        private double activeSeconds;
        private double lastTickTime;

        private float volumeBefore;
        private bool isMuted;

        private CaptureGameData data;
        private MetaRules rules;
        private CaptureShotList list;
        private CaptureSeedBook seeds;
        private CaptureParts parts;
        private UiConfig ui;
        private RuntimeConfig runtime;

        /// <summary>A runner writing into <paramref name="outputFolder"/>.</summary>
        public CaptureRunner(CaptureChoices choices, string outputFolder)
        {
            this.choices = choices ?? throw new ArgumentNullException(nameof(choices));
            this.outputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
        }

        /// <summary>Starts stepping on every editor update until the run is done or Play Mode ends. False with the reason outside Play Mode.</summary>
        public bool TryBegin(out string refusal)
        {
            if (!EditorApplication.isPlaying)
            {
                refusal = "Play Mode is not running.";
                return false;
            }

            refusal = null;
            lastTickTime = EditorApplication.timeSinceStartup;
            current = new Scenario(StartupName, Array.Empty<string>(), Startup);
            stack.Push(current.Body());
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            return true;
        }

        private void End()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        // The owner pressed Stop, or something else ended Play Mode: what was
        // saved is kept and listed.
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode && !isDone)
            {
                Finish("The run was stopped before it finished.");
            }
        }

        private void Tick()
        {
            var now = EditorApplication.timeSinceStartup;
            if (EditorApplication.isFocused && !EditorApplication.isPaused)
            {
                activeSeconds += now - lastTickTime;
            }

            lastTickTime = now;
            if (isDone)
            {
                End();
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                Finish("Play Mode ended before the run finished.");
                return;
            }

            if (EditorApplication.isPaused)
            {
                return;
            }

            try
            {
                while (true)
                {
                    if (wait != null)
                    {
                        if (!wait.IsDone())
                        {
                            if (activeSeconds > wait.Deadline)
                            {
                                FailScenario($"timed out after {choices.TimeoutSeconds} s waiting for {wait.What}");
                            }

                            return;
                        }

                        wait = null;
                    }

                    if (stack.Count == 0)
                    {
                        if (!StartNextScenario())
                        {
                            Finish(null);
                            return;
                        }

                        continue;
                    }

                    var top = stack.Peek();
                    if (!top.MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }

                    switch (top.Current)
                    {
                        case Wait next:
                            wait = next;
                            break;
                        case IEnumerator routine:
                            stack.Push(routine);
                            break;
                    }
                }
            }
            catch (CaptureStopException stop)
            {
                Finish(stop.Message);
            }
            catch (CaptureSkipException skip)
            {
                FailScenario(skip.Message);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                FailScenario($"{exception.GetType().Name}: {exception.Message}");
            }
        }

        private bool StartNextScenario()
        {
            if (!isStarted || nextScenario >= scenarios.Count)
            {
                return false;
            }

            current = scenarios[nextScenario++];
            stack.Push(current.Body());
            return true;
        }

        // Leaves every running step, innermost first, so their finally blocks
        // run (the bootstrap enabled again after the timer shot).
        private void Unwind()
        {
            wait = null;
            while (stack.Count > 0)
            {
                (stack.Pop() as IDisposable)?.Dispose();
            }
        }

        // The rest of the scenario's images are skipped with the reason; the
        // next scenario starts from a new scene and save.
        private void FailScenario(string reason)
        {
            Unwind();
            if (current == null)
            {
                return;
            }

            if (current.Name == StartupName)
            {
                Finish("The game did not start: " + reason);
                return;
            }

            foreach (var name in current.Shots)
            {
                if (!IsAccounted(name))
                {
                    skipped.Add(new SkippedCapture(name, reason));
                }
            }

            Debug.LogWarning($"{CaptureCommand.Title}: {current.Name}: {reason}.");
        }

        private bool IsAccounted(string name)
        {
            foreach (var shot in saved)
            {
                if (shot.Name == name)
                {
                    return true;
                }
            }

            foreach (var entry in skipped)
            {
                if (entry.Name == name)
                {
                    return true;
                }
            }

            return false;
        }

        // Writes the index, leaves the summary for the Editor side and leaves
        // Play Mode. Runs once.
        private void Finish(string problem)
        {
            if (isDone)
            {
                return;
            }

            isDone = true;
            End();
            Unwind();
            Unmute();
            DevSaveOverride.Clear();
            if (list != null)
            {
                foreach (var shot in list.Shots)
                {
                    if (!IsAccounted(shot.Name))
                    {
                        skipped.Add(new SkippedCapture(shot.Name, problem ?? "no scenario reached this image"));
                    }
                }
            }

            var summary = new StringBuilder();
            if (problem != null)
            {
                summary.Append(problem).Append("\n\n");
            }

            summary.Append($"Saved {saved.Count} images, skipped {skipped.Count}, in {outputFolder}.");
            var indexError = WriteIndex();
            if (indexError != null)
            {
                summary.Append("\n\n").Append(indexError);
            }

            summary.Append("\n\n");
            foreach (var line in CaptureIndex.SkippedLines(skipped))
            {
                summary.Append(line).Append('\n');
            }

            CaptureCommand.LeaveSummary(summary.ToString().TrimEnd());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        // The saved images in the list's order, so the index reads the same
        // from run to run; null, or the reason it could not be written.
        private string WriteIndex()
        {
            var ordered = new List<CaptureShot>(saved);
            if (list != null)
            {
                ordered.Clear();
                foreach (var shot in list.Shots)
                {
                    if (saved.Contains(shot))
                    {
                        ordered.Add(shot);
                    }
                }
            }

            var lines = CaptureIndex.Lines(ordered, skipped, choices.Width, choices.Height, DateTime.Now);
            try
            {
                File.WriteAllLines(Path.Combine(outputFolder, CaptureIndex.FileName), lines);
                return null;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return $"{CaptureIndex.FileName} could not be written: {exception.Message}";
            }
        }

        private IEnumerator Startup()
        {
            yield return Until("the Level scene's LevelBootstrap", () => FindBootstrap() != null);
            yield return Frames(1);
            RequireSaveTaken();
            parts = new CaptureParts(FindBootstrap());

            if (!CaptureGameData.TryRead(parts.Bootstrap, out data, out rules, out var error))
            {
                throw new CaptureStopException(error);
            }

            var problems = choices.Problems(data, rules);
            if (problems.Count > 0)
            {
                throw new CaptureStopException(string.Join("\n", problems));
            }

            PlayModeWindow.GetRenderingResolution(out var width, out var height);
            if (width != choices.Width || height != choices.Height)
            {
                throw new CaptureStopException(
                    $"The Game view renders at {width}x{height}, not {choices.Width}x{choices.Height}; nothing was captured.");
            }

            list = CaptureShotList.Build(data, choices);
            seeds = new CaptureSeedBook(choices, data, rules);
            skipped.AddRange(list.Skipped);
            ui = parts.FrontEnd<UiConfig>(CaptureParts.FrontEndPaths.Config);
            runtime = parts.Find<RuntimeConfig>(CaptureParts.RuntimeConfigField);
            Mute();
            BuildScenarios();
            isStarted = true;
        }

        // Sound stays silent without touching the save's sound setting.
        private void Mute()
        {
            volumeBefore = AudioListener.volume;
            AudioListener.volume = 0f;
            isMuted = true;
        }

        private void Unmute()
        {
            if (isMuted)
            {
                AudioListener.volume = volumeBefore;
                isMuted = false;
            }
        }

        private void Add(string name, Func<IEnumerator> body, params string[] shots) => scenarios.Add(new Scenario(name, shots, body));

        // ---- shared steps ----------------------------------------------------

        private static LevelBootstrap FindBootstrap() => Object.FindAnyObjectByType<LevelBootstrap>();

        private static bool IsFading()
        {
            var fade = Object.FindAnyObjectByType<ScreenFade>();
            return fade != null && fade.IsBusy;
        }

        private IFrontEnd FrontEndView =>
            parts.Find<MonoBehaviour>(CaptureParts.FrontEndField) as IFrontEnd
            ?? throw new CaptureSkipException("the bootstrap's front end is not an IFrontEnd");

        private ILevelUi LevelUiView =>
            parts.Find<MonoBehaviour>(CaptureParts.LevelUiField) as ILevelUi
            ?? throw new CaptureSkipException("the bootstrap's level interface is not an ILevelUi");

        // A bootstrap that did not take the save may have loaded the player's
        // own: the run stops before anything is pressed, so nothing is saved.
        private static void RequireSaveTaken()
        {
            if (DevSaveOverride.IsPending)
            {
                DevSaveOverride.Clear();
                throw new CaptureStopException(
                    "The Level scene's bootstrap did not take the capture save, so the run stopped before anything could be saved.");
            }
        }

        /// <summary>The Level scene loaded again on <paramref name="seed"/>, Home showing.</summary>
        private IEnumerator LoadSeed(CaptureSeed seed)
        {
            var previous = parts != null ? parts.Bootstrap : null;
            DevSaveOverride.Set(seeds.Encode(seed, DateTime.UtcNow));
            EditorSceneManager.LoadSceneInPlayMode(CaptureCommand.LevelScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return Until($"the Level scene to load on {seed.Name}", () =>
            {
                var found = FindBootstrap();
                return found != null && found != previous;
            });
            yield return Frames(1);
            RequireSaveTaken();
            parts = new CaptureParts(FindBootstrap());
            yield return Until("Home", () => FrontEndView.IsOpen && !IsFading());
            yield return Motion(ui.TabFadeSeconds);
        }

        private static void Press(Button button)
        {
            if (!button.gameObject.activeInHierarchy)
            {
                throw new CaptureSkipException($"the button '{button.name}' is not on screen");
            }

            button.onClick.Invoke();
        }

        private static bool IsOpen(Component overlay)
        {
            var motion = overlay.GetComponent<OverlayMotion>();
            return motion != null ? motion.IsOpen : overlay.gameObject.activeInHierarchy;
        }

        /// <summary>Presses <paramref name="button"/> and waits for <paramref name="overlay"/> to pop open.</summary>
        private IEnumerator Open(Button button, Component overlay, string what)
        {
            Press(button);
            yield return Until(what, () => IsOpen(overlay));
            yield return Motion(ui.OverlayPopSeconds);
        }

        /// <summary>Waits for <paramref name="overlay"/>, opened by a call, to pop open.</summary>
        private IEnumerator Opened(Component overlay, string what)
        {
            yield return Until(what, () => IsOpen(overlay));
            yield return Motion(ui.OverlayPopSeconds);
        }

        /// <summary>Presses <paramref name="button"/> and waits for <paramref name="overlay"/> to close.</summary>
        private IEnumerator Close(Button button, Component overlay, string what)
        {
            Press(button);
            yield return Until(what + " to close", () => !overlay.gameObject.activeSelf);
            yield return Frames(choices.SettleFrames);
        }

        /// <summary>Presses a tab and waits for its page to be the only one shown.</summary>
        private IEnumerator SelectTab(string tabPath, string pagePath, string what)
        {
            var page = parts.FrontEnd<Component>(pagePath);
            var home = parts.FrontEnd<Component>(CaptureParts.FrontEndPaths.Home);
            Press(parts.FrontEnd<Button>(tabPath));
            yield return Until(what, () => page.gameObject.activeSelf && !home.gameObject.activeSelf);
            yield return Motion(ui.TabPopSeconds);
        }

        /// <summary>Home's Play: waits for the campaign level to be entered under the fade.</summary>
        private IEnumerator PlayCampaign()
        {
            Press(parts.FrontEnd<Button>(CaptureParts.FrontEndPaths.PlayButton));
            yield return Until("the campaign level to start", () => LevelUiView.IsOpen && !IsFading());
        }

        /// <summary>Settings, then Levels, then the button of <paramref name="level"/>: free play.</summary>
        private IEnumerator EnterFreePlay(int level)
        {
            yield return Open(
                parts.FrontEnd<Button>(CaptureParts.FrontEndPaths.SettingsButton),
                parts.FrontEnd<Component>(CaptureParts.FrontEndPaths.Settings),
                "Settings");
            yield return Open(
                parts.FrontEnd<Button>(CaptureParts.FrontEndPaths.LevelsButton),
                parts.FrontEnd<Component>(CaptureParts.FrontEndPaths.Levels),
                "Levels");
            var buttons = parts.FrontEnd<RectTransform>(CaptureParts.FrontEndPaths.LevelsGrid).GetComponentsInChildren<LevelButton>();
            if (level < 1 || level > buttons.Length)
            {
                throw new CaptureSkipException($"the Levels overlay shows {buttons.Length} levels, not level {level}");
            }

            Press(Part<Button>(buttons[level - 1], CaptureParts.LevelButtonButton));
            yield return Until($"level {level} to start in free play", () => LevelUiView.IsOpen && !IsFading());
        }

        /// <summary>
        /// Shoots each introduction card as <paramref name="cardShots"/> names
        /// them, or only closes them when it is null, each with the card's
        /// own close button, until none is open.
        /// </summary>
        private IEnumerator Cards(IReadOnlyList<string> cardShots)
        {
            var card = parts.Find<IntroductionCard>(CaptureParts.IntroductionCardField);
            var limit = CaptureGameData.Mechanics.Count + CaptureGameData.JokerKinds.Count;
            var index = 0;
            while (card.IsOpen)
            {
                if (index >= limit)
                {
                    throw new CaptureSkipException("the introduction card did not close");
                }

                yield return Motion(runtime.IntroPopSeconds);
                if (cardShots != null)
                {
                    if (index >= cardShots.Count)
                    {
                        throw new CaptureSkipException($"the level showed more than the {cardShots.Count} cards its data introduces");
                    }

                    yield return Shot(cardShots[index]);
                }

                Press(CardCloseButton(card));
                if (!card.IsClosing)
                {
                    throw new CaptureSkipException("pressing the introduction card's own button did not start its close");
                }

                index++;

                // Moved on: the next card has opened, or the last has closed.
                yield return Until("the introduction card to move on after its close", () => !card.IsClosing);
                yield return Frames(choices.SettleFrames);
            }

            if (cardShots != null && index < cardShots.Count)
            {
                throw new CaptureSkipException($"the level showed {index} cards, not the {cardShots.Count} its data introduces");
            }

            yield return Frames(choices.SettleFrames);
        }

        private static Button CardCloseButton(IntroductionCard card) =>
            CaptureParts.TryFindCardButton(card.transform, out var button, out var error)
                ? button
                : throw new CaptureSkipException(error);

        /// <summary>The level of campaign level <paramref name="level"/>, parsed as the game parses it.</summary>
        private LevelContext Context(int level)
        {
            var text = data.LevelText(level);
            if (text == null || !LevelRoster.TryParse(text, data.LevelNames[level - 1], out var ctx, out _))
            {
                throw new CaptureSkipException($"level {level} cannot be read");
            }

            return ctx;
        }

        /// <summary>Takes the image <paramref name="name"/>: the Game view saved, then checked to be a complete PNG of the set size.</summary>
        private IEnumerator Shot(string name)
        {
            var shot = list.Find(name) ?? throw new InvalidOperationException($"{name} is not in the shot list.");
            if (IsAccounted(name))
            {
                yield break;
            }

            yield return Frames(choices.SettleFrames);
            var path = Path.Combine(outputFolder, shot.FileName);
            ScreenCapture.CaptureScreenshot(path, NoSuperSize);
            yield return Until($"{shot.FileName} to be written", () => PngFile.TryReadSize(path, out _, out _));
            Record(shot, path);
        }

        private void Record(CaptureShot shot, string path)
        {
            PngFile.TryReadSize(path, out var width, out var height);
            if (width != choices.Width || height != choices.Height)
            {
                skipped.Add(new SkippedCapture(shot.Name, $"the image is {width}x{height}, not {choices.Width}x{choices.Height}"));
                return;
            }

            saved.Add(shot);
            CaptureCommand.LeaveProgress(saved.Count);
        }

        /// <summary>A motion: its duration, then the settle frames.</summary>
        private IEnumerator Motion(float seconds)
        {
            yield return Seconds(seconds);
            yield return Frames(choices.SettleFrames);
        }

        private static T Part<T>(Object owner, string path) where T : Object
        {
            if (!CaptureParts.TryWalk(owner, path, out var found, out var error))
            {
                throw new CaptureSkipException(error);
            }

            return CaptureParts.As<T>(found) ?? throw new CaptureSkipException($"'{path}' is not a {typeof(T).Name}");
        }

        /// <summary>Waits for a state, for at most the timeout of time with the Editor in front.</summary>
        private Wait Until(string what, Func<bool> isDone) => new Wait(what, isDone, activeSeconds + choices.TimeoutSeconds);

        /// <summary>Waits seconds of time with the Editor in front.</summary>
        private Wait Seconds(double seconds)
        {
            var end = activeSeconds + Math.Max(0.0, seconds);
            return new Wait("time", () => activeSeconds >= end, double.MaxValue);
        }

        /// <summary>Waits rendered frames.</summary>
        private static Wait Frames(int count)
        {
            var end = Time.frameCount + Math.Max(0, count);
            return new Wait("frames", () => Time.frameCount >= end, double.MaxValue);
        }

        private sealed class Scenario
        {
            private readonly Func<IEnumerator> body;

            public Scenario(string name, IReadOnlyList<string> shots, Func<IEnumerator> body)
            {
                Name = name;
                Shots = shots;
                this.body = body;
            }

            public string Name { get; }

            public IReadOnlyList<string> Shots { get; }

            public IEnumerator Body() => body();
        }

        /// <summary>A condition the run waits for, with the active time it gives up at.</summary>
        private sealed class Wait
        {
            private readonly Func<bool> isDone;

            public Wait(string what, Func<bool> isDone, double deadline)
            {
                What = what;
                this.isDone = isDone;
                Deadline = deadline;
            }

            public string What { get; }

            public double Deadline { get; }

            public bool IsDone() => isDone();
        }
    }

    /// <summary>A reason the whole run stops at once: the index is written and Play Mode ends.</summary>
    internal sealed class CaptureStopException : Exception
    {
        /// <summary>A stop with its reason.</summary>
        public CaptureStopException(string message) : base(message)
        {
        }
    }
}
