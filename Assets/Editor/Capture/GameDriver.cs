using System;
using System.Collections;
using GateRush.Core;
using GateRush.Runtime;
using GateRush.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Takes the running game from place to place for an editor run: loads the
    /// Level scene on a save held in memory (<see cref="DevSaveOverride"/>),
    /// presses the real buttons of the real prefabs, closes the introduction
    /// cards, and waits for each state to be there. Shared by Capture All
    /// Screens and Measure Performance.
    /// </summary>
    internal sealed class GameDriver
    {
        private readonly StepRunner steps;
        private readonly int settleFrames;

        private float volumeBefore;
        private bool isMuted;

        /// <summary>A driver whose waits run on <paramref name="steps"/>, with <paramref name="settleFrames"/> frames after every motion.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="steps"/> is null.</exception>
        public GameDriver(StepRunner steps, int settleFrames)
        {
            this.steps = steps ?? throw new ArgumentNullException(nameof(steps));
            this.settleFrames = settleFrames;
        }

        /// <summary>The loaded scene's parts; null before <see cref="Connect"/>.</summary>
        public CaptureParts Parts { get; private set; }

        /// <summary>The front end's config; null before <see cref="ReadConfigs"/>.</summary>
        public UiConfig Ui { get; private set; }

        /// <summary>The bootstrap's runtime config; null before <see cref="ReadConfigs"/>.</summary>
        public RuntimeConfig Runtime { get; private set; }

        /// <summary>The front end.</summary>
        public IFrontEnd FrontEndView =>
            Parts.Find<MonoBehaviour>(CaptureParts.FrontEndField) as IFrontEnd
            ?? throw new CaptureSkipException("the bootstrap's front end is not an IFrontEnd");

        /// <summary>The level's interface.</summary>
        public ILevelUi LevelUiView =>
            Parts.Find<MonoBehaviour>(CaptureParts.LevelUiField) as ILevelUi
            ?? throw new CaptureSkipException("the bootstrap's level interface is not an ILevelUi");

        /// <summary>Waits for the bootstrap of the scene Play Mode started on, and checks that it took the run's save.</summary>
        public IEnumerator Connect()
        {
            yield return steps.Until("the Level scene's LevelBootstrap", () => FindBootstrap() != null);
            yield return StepRunner.Frames(1);
            RequireSaveTaken();
            Parts = new CaptureParts(FindBootstrap());
        }

        /// <summary>Reads the configs whose durations the waits use.</summary>
        public void ReadConfigs()
        {
            Ui = Parts.FrontEnd<UiConfig>(CaptureParts.FrontEndPaths.Config);
            Runtime = Parts.Find<RuntimeConfig>(CaptureParts.RuntimeConfigField);
        }

        /// <summary>Silences the game without touching the save's sound setting, until <see cref="Unmute"/>.</summary>
        public void Mute()
        {
            volumeBefore = AudioListener.volume;
            AudioListener.volume = 0f;
            isMuted = true;
        }

        /// <summary>Puts the volume of before <see cref="Mute"/> back. Does nothing when it was not muted.</summary>
        public void Unmute()
        {
            if (isMuted)
            {
                AudioListener.volume = volumeBefore;
                isMuted = false;
            }
        }

        /// <summary>The Level scene loaded again on the save <paramref name="saveText"/>, named <paramref name="saveName"/> in messages, Home showing.</summary>
        public IEnumerator LoadSave(string saveText, string saveName)
        {
            var previous = Parts != null ? Parts.Bootstrap : null;
            DevSaveOverride.Set(saveText);
            EditorSceneManager.LoadSceneInPlayMode(PlayRun.LevelScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return steps.Until($"the Level scene to load on {saveName}", () =>
            {
                var found = FindBootstrap();
                return found != null && found != previous;
            });
            yield return StepRunner.Frames(1);
            RequireSaveTaken();
            Parts = new CaptureParts(FindBootstrap());
            yield return steps.Until("Home", () => FrontEndView.IsOpen && !IsFading());
            yield return Motion(Ui.TabFadeSeconds);
        }

        /// <summary>Presses <paramref name="button"/> as the player would.</summary>
        /// <exception cref="CaptureSkipException">It is not on screen.</exception>
        public static void Press(Button button)
        {
            if (!button.gameObject.activeInHierarchy)
            {
                throw new CaptureSkipException($"the button '{button.name}' is not on screen");
            }

            button.onClick.Invoke();
        }

        /// <summary>Whether <paramref name="overlay"/> is open.</summary>
        public static bool IsOpen(Component overlay)
        {
            var motion = overlay.GetComponent<OverlayMotion>();
            return motion != null ? motion.IsOpen : overlay.gameObject.activeInHierarchy;
        }

        /// <summary>Presses <paramref name="button"/> and waits for <paramref name="overlay"/> to pop open.</summary>
        public IEnumerator Open(Button button, Component overlay, string what)
        {
            Press(button);
            yield return Opened(overlay, what);
        }

        /// <summary>Waits for <paramref name="overlay"/>, opened by a call, to pop open.</summary>
        public IEnumerator Opened(Component overlay, string what)
        {
            yield return steps.Until(what, () => IsOpen(overlay));
            yield return Motion(Ui.OverlayPopSeconds);
        }

        /// <summary>Presses <paramref name="button"/> and waits for <paramref name="overlay"/> to close.</summary>
        public IEnumerator Close(Button button, Component overlay, string what)
        {
            Press(button);
            yield return steps.Until(what + " to close", () => !overlay.gameObject.activeSelf);
            yield return StepRunner.Frames(settleFrames);
        }

        /// <summary>Presses a tab and waits for its page to be the only one shown.</summary>
        public IEnumerator SelectTab(string tabPath, string pagePath, string what)
        {
            var page = Parts.FrontEnd<Component>(pagePath);
            var home = Parts.FrontEnd<Component>(CaptureParts.FrontEndPaths.Home);
            Press(Parts.FrontEnd<Button>(tabPath));
            yield return steps.Until(what, () => page.gameObject.activeSelf && !home.gameObject.activeSelf);
            yield return Motion(Ui.TabPopSeconds);
        }

        /// <summary>Home's Play: waits for the campaign level to be entered under the fade.</summary>
        public IEnumerator PlayCampaign()
        {
            Press(Parts.FrontEnd<Button>(CaptureParts.FrontEndPaths.PlayButton));
            yield return steps.Until("the campaign level to start", () => LevelUiView.IsOpen && !IsFading());
        }

        /// <summary>Settings, then Levels, then the button of <paramref name="level"/>: free play.</summary>
        public IEnumerator EnterFreePlay(int level)
        {
            yield return Open(
                Parts.FrontEnd<Button>(CaptureParts.FrontEndPaths.SettingsButton),
                Parts.FrontEnd<Component>(CaptureParts.FrontEndPaths.Settings),
                "Settings");
            yield return Open(
                Parts.FrontEnd<Button>(CaptureParts.FrontEndPaths.LevelsButton),
                Parts.FrontEnd<Component>(CaptureParts.FrontEndPaths.Levels),
                "Levels");
            var buttons = Parts.FrontEnd<RectTransform>(CaptureParts.FrontEndPaths.LevelsGrid).GetComponentsInChildren<LevelButton>();
            if (level < 1 || level > buttons.Length)
            {
                throw new CaptureSkipException($"the Levels overlay shows {buttons.Length} levels, not level {level}");
            }

            Press(Part<Button>(buttons[level - 1], CaptureParts.LevelButtonButton));
            yield return steps.Until($"level {level} to start in free play", () => LevelUiView.IsOpen && !IsFading());
        }

        /// <summary>
        /// Closes the level's introduction cards one by one, each with its Got
        /// it button, until none is open. Once a card has popped open and
        /// before it is closed, <paramref name="onCard"/>'s steps run with its
        /// index; null for none.
        /// </summary>
        /// <param name="onCard">What to do with each card.</param>
        /// <param name="onClosed">Told how many cards there were; null when that does not matter.</param>
        public IEnumerator Cards(Func<int, IEnumerator> onCard, Action<int> onClosed)
        {
            var card = Parts.Find<IntroductionCard>(CaptureParts.IntroductionCardField);
            var limit = CaptureGameData.Mechanics.Count + CaptureGameData.JokerKinds.Count;
            var index = 0;
            while (card.IsOpen)
            {
                if (index >= limit)
                {
                    throw new CaptureSkipException("the introduction card did not close");
                }

                yield return Motion(Runtime.IntroPopSeconds);
                if (onCard != null)
                {
                    yield return onCard(index);
                }

                Press(CardCloseButton(card));
                if (!card.IsClosing)
                {
                    throw new CaptureSkipException("pressing the introduction card's own button did not start its close");
                }

                index++;

                // Moved on: the next card has opened, or the last has closed.
                yield return steps.Until("the introduction card to move on after its close", () => !card.IsClosing);
                yield return StepRunner.Frames(settleFrames);
            }

            onClosed?.Invoke(index);
            yield return StepRunner.Frames(settleFrames);
        }

        /// <summary>The level of campaign level <paramref name="level"/> of <paramref name="data"/>, parsed as the game parses it.</summary>
        /// <exception cref="CaptureSkipException">It cannot be read.</exception>
        public static LevelContext Context(CaptureGameData data, int level)
        {
            var text = data.LevelText(level);
            if (text == null || !LevelRoster.TryParse(text, data.LevelNames[level - 1], out var ctx, out _))
            {
                throw new CaptureSkipException($"level {level} cannot be read");
            }

            return ctx;
        }

        /// <summary>
        /// The first block, in slot order, of <paramref name="session"/>'s
        /// board that <paramref name="kind"/>, a Rocket or a Broom, can be used
        /// on, with the colour a Broom would take.
        /// </summary>
        /// <exception cref="CaptureSkipException">There is none.</exception>
        public static int JokerTarget(LevelSession session, GateRush.Meta.JokerKind kind, int level, out BlockColor color)
        {
            var ctx = session.Context;
            var state = session.State;
            var visibility = new VisibilityLayer(ctx);
            for (var i = 0; i < ctx.TotalBlockCapacity; i++)
            {
                if (!state.Alive[i])
                {
                    continue;
                }

                var shown = visibility.Block(state, i).OuterColor;
                color = shown ?? default;
                if (kind == GateRush.Meta.JokerKind.Rocket ? session.CanRocket(i) : shown.HasValue && session.CanSweep(shown.Value))
                {
                    return i;
                }
            }

            throw new CaptureSkipException($"level {level} has no block the {kind} can be used on at its start");
        }

        /// <summary>A motion: its duration, then the settle frames.</summary>
        public IEnumerator Motion(float seconds)
        {
            yield return steps.Seconds(seconds);
            yield return StepRunner.Frames(settleFrames);
        }

        /// <summary>The part at <paramref name="path"/> from <paramref name="owner"/>.</summary>
        /// <exception cref="CaptureSkipException">It is missing or of another type.</exception>
        public static T Part<T>(Object owner, string path) where T : Object
        {
            if (!CaptureParts.TryWalk(owner, path, out var found, out var error))
            {
                throw new CaptureSkipException(error);
            }

            return CaptureParts.As<T>(found) ?? throw new CaptureSkipException($"'{path}' is not a {typeof(T).Name}");
        }

        private static LevelBootstrap FindBootstrap() => Object.FindAnyObjectByType<LevelBootstrap>();

        private static bool IsFading()
        {
            var fade = Object.FindAnyObjectByType<ScreenFade>();
            return fade != null && fade.IsBusy;
        }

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

        private static Button CardCloseButton(IntroductionCard card) =>
            CaptureParts.TryFindCardButton(card.transform, out var button, out var error)
                ? button
                : throw new CaptureSkipException(error);
    }
}
