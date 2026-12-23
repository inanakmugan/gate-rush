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
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The Play Mode half of Gate Rush > Dev > Capture All Screens. Created by
    /// <see cref="CaptureCommand"/> once Play Mode has started on the Level
    /// scene with the first capture save; advances through
    /// <see cref="StepRunner"/>. Each scenario loads the Level
    /// scene again on a save of its own (<see cref="DevSaveOverride"/>),
    /// reaches its states through the real buttons of the real prefabs
    /// (<see cref="GameDriver"/>), or
    /// the views' own interfaces where no quick path exists, and saves the
    /// Game view. A state that does not appear within the timeout skips the
    /// rest of its scenario with the reason; the next scenario starts clean.
    /// At the end it writes index.txt, leaves the summary for the Editor side
    /// and exits Play Mode.
    /// </summary>
    /// <remarks>
    /// <b>Focus (Module 52).</b> The game holds its countdown while it has no
    /// focus, and a click in another Editor view takes the Game view's away
    /// while the run goes on. The timer in an image would then depend on that
    /// click, so while the Editor is in front the run says, every update, that
    /// the player is here. With the Editor itself in the background nothing is
    /// said: the run's own waits stand still then too, and the countdown with
    /// them.
    /// </remarks>
    internal sealed partial class CaptureRunner : IStepScript
    {
        private const string StartupName = "startup";

        // ScreenCapture's own value for "no supersampling": the image is the
        // Game view's size. Not a tunable.
        private const int NoSuperSize = 1;

        // A ScrollRect's normalized end. Not a tunable.
        private const float ScrollBottom = 0f;

        private readonly CaptureChoices choices;
        private readonly string outputFolder;
        private readonly StepRunner steps;
        private readonly GameDriver game;
        private readonly List<CaptureShot> saved = new List<CaptureShot>();
        private readonly List<SkippedCapture> skipped = new List<SkippedCapture>();
        private readonly List<Scenario> scenarios = new List<Scenario>();

        private Scenario current;
        private int nextScenario;

        private CaptureGameData data;
        private MetaRules rules;
        private CaptureShotList list;
        private CaptureSeedBook seeds;

        /// <summary>A runner writing into <paramref name="outputFolder"/>.</summary>
        public CaptureRunner(CaptureChoices choices, string outputFolder)
        {
            this.choices = choices ?? throw new ArgumentNullException(nameof(choices));
            this.outputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
            steps = new StepRunner(this, choices.TimeoutSeconds);
            game = new GameDriver(steps, choices.SettleFrames);
            scenarios.Add(new Scenario(StartupName, Array.Empty<string>(), Startup));
        }

        private CaptureParts parts => game.Parts;

        private UiConfig ui => game.Ui;

        private RuntimeConfig runtime => game.Runtime;

        private IFrontEnd FrontEndView => game.FrontEndView;

        private ILevelUi LevelUiView => game.LevelUiView;

        /// <summary>Starts stepping on every editor update until the run is done or Play Mode ends. False with the reason outside Play Mode.</summary>
        public bool TryBegin(out string refusal) => steps.TryBegin(out refusal);

        /// <inheritdoc />
        public void Updating()
        {
            if (EditorApplication.isFocused && parts != null && parts.Bootstrap != null)
            {
                parts.Bootstrap.ReportPlayerPresent();
            }
        }

        /// <inheritdoc />
        public IEnumerator NextScenario()
        {
            if (nextScenario >= scenarios.Count)
            {
                return null;
            }

            current = scenarios[nextScenario++];
            return current.Body();
        }

        // The rest of the scenario's images are skipped with the reason; the
        // next scenario starts from a new scene and save.
        /// <inheritdoc />
        public void ScenarioFailed(string reason)
        {
            if (current == null)
            {
                return;
            }

            if (current.Name == StartupName)
            {
                steps.Finish("The game did not start: " + reason);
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

        // Writes the index, leaves the summary for the Editor side and leaves
        // Play Mode.
        /// <inheritdoc />
        public void RunEnded(string problem)
        {
            game.Unmute();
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
            yield return game.Connect();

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
            game.ReadConfigs();
            game.Mute();
            BuildScenarios();
        }

        private void Add(string name, Func<IEnumerator> body, params string[] shots) => scenarios.Add(new Scenario(name, shots, body));

        // ---- shared steps ----------------------------------------------------

        /// <summary>The Level scene loaded again on <paramref name="seed"/>, Home showing.</summary>
        private IEnumerator LoadSeed(CaptureSeed seed) => game.LoadSave(seeds.Encode(seed, DateTime.UtcNow), seed.Name);

        private static void Press(Button button) => GameDriver.Press(button);

        private static bool IsOpen(Component overlay) => GameDriver.IsOpen(overlay);

        private IEnumerator Open(Button button, Component overlay, string what) => game.Open(button, overlay, what);

        private IEnumerator Opened(Component overlay, string what) => game.Opened(overlay, what);

        private IEnumerator Close(Button button, Component overlay, string what) => game.Close(button, overlay, what);

        private IEnumerator SelectTab(string tabPath, string pagePath, string what) => game.SelectTab(tabPath, pagePath, what);

        private IEnumerator PlayCampaign() => game.PlayCampaign();

        private IEnumerator EnterFreePlay(int level) => game.EnterFreePlay(level);

        /// <summary>
        /// Shoots each introduction card as <paramref name="cardShots"/> names
        /// them, or only closes them when it is null, each with the card's
        /// Got it button, until none is open.
        /// </summary>
        private IEnumerator Cards(IReadOnlyList<string> cardShots)
        {
            if (cardShots == null)
            {
                return game.Cards(null, null);
            }

            return game.Cards(
                index => index < cardShots.Count
                    ? Shot(cardShots[index])
                    : throw new CaptureSkipException($"the level showed more than the {cardShots.Count} cards its data introduces"),
                count =>
                {
                    if (count < cardShots.Count)
                    {
                        throw new CaptureSkipException($"the level showed {count} cards, not the {cardShots.Count} its data introduces");
                    }
                });
        }

        private LevelContext Context(int level) => GameDriver.Context(data, level);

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

        private IEnumerator Motion(float seconds) => game.Motion(seconds);

        private static T Part<T>(Object owner, string path) where T : Object => GameDriver.Part<T>(owner, path);

        private StepWait Until(string what, Func<bool> isDone) => steps.Until(what, isDone);

        private StepWait Seconds(double seconds) => steps.Seconds(seconds);

        private static StepWait Frames(int count) => StepRunner.Frames(count);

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
    }
}
