using System;
using System.Collections;
using System.Collections.Generic;
using GateRush.Core;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.Serialization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The Play Mode half of Gate Rush > Dev > Measure Performance: brings the
    /// real game into each situation several times, counts its frames with
    /// Unity's own profiler counters (<see cref="FrameRecorders"/>), and
    /// writes the medians and the worst frames to a dated file and to the
    /// latest one. Nothing of the game is changed for it. One setting is, for
    /// some situations: the SRP Batcher, see below.
    /// </summary>
    /// <remarks>
    /// <para><b>A run</b> of a situation is prepared, left alone for a few
    /// frames, and then counted from its input until the board is free again
    /// (<see cref="BoardView.IsBusy"/>), or for a set number of frames when
    /// nothing is done. The first run is not counted: it pays for what is only
    /// done once. A counter's value is read a frame late, so one frame more is
    /// read at the end.</para>
    /// <para><b>Thrown away.</b> The game takes no pointer while the Game view
    /// has no focus, and Unity plays frames differently then. A run during
    /// which the focus went, or in which the game made another move than the
    /// one asked for, is thrown away and run again, up to a limit.</para>
    /// <para><b>The board redrawn.</b> <see cref="BoardView.ArriveStarted"/> is
    /// raised in the call that redraws the board, so the frame it is raised in
    /// is reported on its own as well.</para>
    /// <para><b>The SRP Batcher</b> (Module 53) decides whether the board's
    /// sprites are drawn one by one or joined. Three situations are measured a
    /// second time, in the same way, with it turned the other way. It is turned
    /// before the level is loaded, so no sprite was drawn the first way, and
    /// put back when the situation or the run ends, however it ends. Only the
    /// running pipeline's switch is turned, which no file holds.</para>
    /// </remarks>
    internal sealed class MeasureRunner : IStepScript
    {
        /// <summary>The start of a dated file's name.</summary>
        public const string DatedPrefix = "performance-";

        /// <summary>The file that is always the last run's.</summary>
        public const string LatestName = "latest.txt";

        private const string StartupName = "startup";
        private const string GameViewMenu = "Window/General/Game";
        private const string RedrawFrame = "the frame that redraws the board";
        private const string GrabFrame = "the frame of the grab";
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

        private readonly MeasureSettings settings;
        private readonly string outputFolder;
        private readonly StepRunner steps;
        private readonly GameDriver game;
        private readonly List<Situation> situations = new List<Situation>();
        private readonly List<SituationResult> results = new List<SituationResult>();
        private readonly double[] values = new double[FrameRecorders.ColumnCount];

        private readonly RenderSwitch batcher = new RenderSwitch(
            () => GraphicsSettings.useScriptableRenderPipelineBatching,
            value => GraphicsSettings.useScriptableRenderPipelineBatching = value);

        private int nextSituation;
        private Situation current;

        private CaptureGameData data;
        private MetaRules rules;
        private int busiest;
        private LevelContext level;
        private Vector2Int viewSize;
        private bool isBatcherOnInProject;
        private string atlasUse = NumberReport.NotAvailable;

        private FrameRecorders recorders;
        private VirtualPointer pointer;

        // The run being counted; null while nothing is.
        private FrameSeries counting;
        private int lastFrame;

        // What the game did since the run began.
        private bool isSpoiled;
        private bool hasDragStarted;
        private bool hasMoved;
        private bool hasRedrawn;
        private Move? expectedMove;

        private InputController input;
        private BoardView board;

        /// <summary>A runner writing into <paramref name="outputFolder"/>.</summary>
        public MeasureRunner(MeasureSettings settings, string outputFolder)
        {
            this.settings = settings ? settings : throw new ArgumentNullException(nameof(settings));
            this.outputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
            steps = new StepRunner(this, settings.TimeoutSeconds);
            game = new GameDriver(steps, settings.SettleFrames);
        }

        // The Game view is what the input system and the game mean by focus.
        private static bool HasFocus => EditorApplication.isFocused && Application.isFocused;

        /// <summary>Starts stepping on every editor update until the run is done or Play Mode ends. False with the reason outside Play Mode.</summary>
        public bool TryBegin(out string refusal) => steps.TryBegin(out refusal);

        /// <summary>The save every situation starts from, with <paramref name="livesMissing"/> lives below the cap.</summary>
        public static string Save(MetaRules rules, CaptureGameData data, int livesMissing) =>
            new JsonSaveCodec().Encode(
                CaptureSeed.At("a new player", 0).WithLivesMissing(livesMissing).ToSaveData(rules, data.LevelIds, DateTime.UtcNow));

        /// <inheritdoc />
        public void Updating()
        {
            if (!HasFocus)
            {
                isSpoiled = true;
            }

            var frame = Time.frameCount;
            if (counting == null || frame == lastFrame)
            {
                return;
            }

            lastFrame = frame;
            if (recorders.TryRead(values, out var isMarked) && !counting.TryAdd(values, isMarked))
            {
                throw new CaptureSkipException($"it lasted longer than {settings.MaxCountedFrames} frames");
            }

            current.EachFrame?.Invoke(counting.Count);
        }

        /// <inheritdoc />
        public IEnumerator NextScenario()
        {
            if (recorders == null)
            {
                return Startup();
            }

            if (nextSituation >= situations.Count)
            {
                return null;
            }

            current = situations[nextSituation++];
            return Measure(current);
        }

        /// <inheritdoc />
        public void ScenarioFailed(string reason)
        {
            counting = null;
            pointer?.Release();
            if (current == null)
            {
                steps.Finish("The game could not be measured: " + reason);
                return;
            }

            results.Add(SituationResult.Failed(current.Name, reason));
            MeasureCommand.LeaveProgress(results.Count);
            Debug.LogWarning($"{MeasureCommand.Title}: {current.Name}: {reason}.");
        }

        /// <inheritdoc />
        public void RunEnded(string problem)
        {
            // Everything the run changed is put back before anything else can
            // go wrong.
            var isWaitLeftOut = recorders != null && recorders.HasWait;
            counting = null;
            batcher.Restore();
            StopListening();
            pointer?.Dispose();
            recorders?.Dispose();
            game.Unmute();
            DevSaveOverride.Clear();

            MeasureCommand.LeaveSummary(problem == null ? Write(isWaitLeftOut) : problem + "\n\nNo file was written.");
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private IEnumerator Startup()
        {
            yield return game.Connect();
            if (!CaptureGameData.TryRead(game.Parts.Bootstrap, out data, out rules, out var error))
            {
                throw new CaptureStopException(error);
            }

            game.ReadConfigs();
            game.Mute();
            PlayModeWindow.GetRenderingResolution(out var width, out var height);
            viewSize = new Vector2Int((int)width, (int)height);

            var parts = new List<int>();
            for (var number = 1; number <= data.LevelCount; number++)
            {
                parts.Add(BusiestLevel.CountParts(game.Runtime, GameDriver.Context(data, number), number));
            }

            busiest = BusiestLevel.Choose(parts);
            level = GameDriver.Context(data, busiest);

            pointer = new VirtualPointer();
            isBatcherOnInProject = batcher.IsOn;
            AddSituations();

            // Last: NextScenario takes it as the sign that the start is done.
            recorders = new FrameRecorders();
            if (!recorders.HasPlayerLoop)
            {
                throw new CaptureStopException($"This Unity has no \"{FrameRecorders.PlayerLoopName}\" marker, so no frame time can be read.");
            }
        }

        private void AddSituations()
        {
            situations.Add(new Situation("Home, standing still")
            {
                Load = () => Home(0),
                IsOver = () => counting.Count >= settings.StillFrames
            });
            situations.Add(new Situation("Home while lives refill")
            {
                Load = () => Home(settings.LivesMissing),
                IsOver = () => counting.Count >= settings.StillFrames
            });
            AddBothWays("Busiest level, standing still", StillSituation);

            var still = MovePlanner.Find(level, false, settings.MaxSetupMoves);
            var clearing = MovePlanner.Find(level, true, 0);
            situations.Add(new Situation("Busiest level, grabbing a block")
            {
                Load = Level,
                Prepare = () => BeforeGrab(still ?? clearing),
                Input = () => pointer.Press(),
                IsOver = () => hasDragStarted,
                After = LetGoInPlace,
                MarkedFrame = GrabFrame
            });
            AddBothWays("Busiest level, dragging a block", name => DragSituation(name, still));
            AddBothWays("Busiest level, a move that clears nothing", name => MoveSituation(name, still));
            situations.Add(MoveSituation("Busiest level, a move that clears", clearing));
            situations.Add(JokerSituation("Busiest level, a Rocket", JokerKind.Rocket));
            situations.Add(JokerSituation("Busiest level, a Broom", JokerKind.Broom));
        }

        // The same situation twice, one after the other: as the project draws,
        // and with the SRP Batcher the other way. The first keeps the plain
        // name in either state, so in a file made while the project drew the
        // other way that name means the other state;
        // MeasureReport.AddBatcher makes such a comparison carry a warning.
        private void AddBothWays(string name, Func<string, Situation> create)
        {
            situations.Add(create(name));
            var turned = create($"{name}, with the SRP Batcher {MeasureReport.OnOrOff(!batcher.IsOn)}");
            turned.IsBatcherTurned = true;
            situations.Add(turned);
        }

        private Situation StillSituation(string name) => new Situation(name)
        {
            Load = Level,
            Prepare = Restart,
            IsOver = () => counting.Count >= settings.StillFrames
        };

        private Situation DragSituation(string name, MovePlan plan) => new Situation(name)
        {
            Load = Level,
            Prepare = () => BeforeDrag(plan),
            EachFrame = count => pointer.MoveTo(Vector2.Lerp(from, to, Mathf.PingPong(count, settings.DragSweepFrames) / settings.DragSweepFrames)),
            IsOver = () => counting.Count >= settings.DragFrames,
            After = LetGoInPlace
        };

        private Situation MoveSituation(string name, MovePlan plan) => new Situation(name)
        {
            Load = Level,
            Prepare = () => BeforeRelease(plan),
            Input = () => pointer.Release(),
            IsOver = () => hasMoved && !board.IsBusy,
            MarkedFrame = RedrawFrame
        };

        private Situation JokerSituation(string name, JokerKind kind) => new Situation(name)
        {
            Load = Level,
            Prepare = () => BeforeJoker(kind),
            Input = () => pointer.Press(),
            IsOver = () => hasRedrawn && !board.IsBusy,
            After = Release,
            MarkedFrame = RedrawFrame
        };

        /// <summary><paramref name="situation"/> with the SRP Batcher as it asks. The step runner leaves a failed routine through its finally blocks, so the switch goes back then too.</summary>
        private IEnumerator Measure(Situation situation)
        {
            if (!situation.IsBatcherTurned)
            {
                yield return MeasureRuns(situation);
                yield break;
            }

            batcher.Turn();
            try
            {
                yield return MeasureRuns(situation);
            }
            finally
            {
                batcher.Restore();
            }
        }

        /// <summary>Every run of <paramref name="situation"/>, then its result.</summary>
        private IEnumerator MeasureRuns(Situation situation)
        {
            yield return situation.Load();
            var runs = new List<FrameSeries>();
            var discarded = 0;
            var isFirst = true;
            while (runs.Count < settings.CountedRepeats)
            {
                yield return GameViewInFront();
                BeginRun();

                // Its room is set aside well before the counted frames, so
                // that is not part of their garbage.
                var series = new FrameSeries(FrameRecorders.ColumnCount, settings.MaxCountedFrames);
                if (situation.Prepare != null)
                {
                    yield return situation.Prepare();
                }

                yield return Until("the frames before the first counted one", FramesFromNow(settings.LeadInFrames));
                hasRedrawn = false;
                lastFrame = Time.frameCount;
                counting = series;
                situation.Input?.Invoke();
                yield return Until("the end of what is measured", situation.IsOver);
                yield return StepRunner.Frames(1);
                counting = null;
                if (situation.After != null)
                {
                    yield return situation.After();
                }

                if (isSpoiled)
                {
                    pointer.Release();
                    discarded++;
                    if (discarded > settings.MaxDiscardedRepeats)
                    {
                        throw new CaptureSkipException(
                            $"{discarded} runs were thrown away, because the Game view lost focus or the game did something else");
                    }
                }
                else if (isFirst)
                {
                    isFirst = false;
                }
                else
                {
                    runs.Add(series);
                }
            }

            if (situation.IsBatcherTurned && !batcher.IsStillTurned)
            {
                throw new CaptureSkipException("something else changed the SRP Batcher during it");
            }

            results.Add(SituationResult.Measured(
                situation.Name, runs, situation.MarkedFrame, CountObjects(FindObjectsInactive.Exclude), CountObjects(FindObjectsInactive.Include)));
            MeasureCommand.LeaveProgress(results.Count);
        }

        private void BeginRun()
        {
            isSpoiled = false;
            hasDragStarted = false;
            hasMoved = false;
            hasRedrawn = false;
            expectedMove = null;
        }

        // The game reads the pointer only while its view has the focus. With
        // the Editor behind another program this waits without a limit, since
        // only time with the Editor in front counts.
        private IEnumerator GameViewInFront()
        {
            yield return steps.Until("the Editor to be in front", () => EditorApplication.isFocused);
            if (!HasFocus)
            {
                EditorApplication.ExecuteMenuItem(GameViewMenu);
                yield return steps.Until("the Game view to have the focus", () => HasFocus);
                yield return StepRunner.Frames(settings.SettleFrames);
            }
        }

        // Every wait of a run also ends when the run is spoiled.
        private StepWait Until(string what, Func<bool> isDone) => steps.Until(what, () => isSpoiled || isDone());

        private static Func<bool> FramesFromNow(int frames)
        {
            var end = Time.frameCount + frames;
            return () => Time.frameCount >= end;
        }

        private static int CountObjects(FindObjectsInactive inactive) =>
            Object.FindObjectsByType<GameObject>(inactive, FindObjectsSortMode.None).Length;

        // ---- the places ------------------------------------------------------

        private IEnumerator Home(int livesMissing)
        {
            StopListening();
            yield return game.LoadSave(Save(rules, data, livesMissing), "a new player");
        }

        private IEnumerator Level()
        {
            yield return Home(0);
            yield return game.EnterFreePlay(busiest);
            yield return game.Cards(null, null);
            input = game.Parts.Find<InputController>(CaptureParts.InputControllerField);
            board = game.Parts.Find<BoardView>(CaptureParts.BoardViewField);
            input.DragStarted += OnDragStarted;
            input.MoveApplied += OnMoveApplied;
            board.ArriveStarted += OnArriveStarted;
            atlasUse = AtlasUse();
        }

        private string AtlasUse()
        {
            var sprites = new List<(bool IsPacked, string Texture)>();
            foreach (var renderer in board.GetComponentsInChildren<SpriteRenderer>())
            {
                if (renderer.sprite != null)
                {
                    sprites.Add((renderer.sprite.packed, renderer.sprite.texture.name));
                }
            }

            return BoardAtlasUse.Text(sprites);
        }

        private void StopListening()
        {
            if (input != null)
            {
                input.DragStarted -= OnDragStarted;
                input.MoveApplied -= OnMoveApplied;
            }

            if (board != null)
            {
                board.ArriveStarted -= OnArriveStarted;
            }

            input = null;
            board = null;
        }

        private void OnDragStarted()
        {
            hasDragStarted = true;
            if (current.MarkedFrame == GrabFrame)
            {
                recorders.Mark();
            }
        }

        private void OnMoveApplied(BoardState before, Move move, Direction? push)
        {
            hasMoved = true;
            if (!expectedMove.HasValue || !expectedMove.Value.Equals(move))
            {
                isSpoiled = true;
            }
        }

        private void OnArriveStarted(MoveChanges changes)
        {
            hasRedrawn = true;
            if (current.MarkedFrame == RedrawFrame)
            {
                recorders.Mark();
            }
        }

        // ---- what comes before the counted frames ------------------------------

        // Where the pointer goes: over the block, and over where it is taken.
        private Vector2 from;
        private Vector2 to;

        // The level from its start, the countdown and the free-play jokers
        // full again.
        private IEnumerator Restart()
        {
            pointer.Release();
            yield return StepRunner.Frames(settings.SettleFrames);
            GameDriver.Press(game.Parts.LevelUi<Button>(CaptureParts.LevelUiPaths.RestartButton));
            yield return Until("the board to stand still", () => !board.IsBusy);
        }

        private IEnumerator BeforeGrab(MovePlan plan)
        {
            yield return SetUp(plan);
            pointer.MoveTo(from);
        }

        private IEnumerator BeforeDrag(MovePlan plan)
        {
            yield return SetUp(plan);
            yield return Grab();
        }

        private IEnumerator BeforeRelease(MovePlan plan)
        {
            yield return SetUp(plan);
            yield return Carry(plan.Move);
            hasMoved = false;
        }

        private IEnumerator BeforeJoker(JokerKind kind)
        {
            yield return Restart();
            var session = new LevelSession(level);
            var block = GameDriver.JokerTarget(session, kind, busiest, out _);
            from = Screen(session.State.Origins[block] + level.SpecAt(block).Cells[0], default, 0f);
            GameDriver.Press(game.Parts.LevelUi<Button>(CaptureParts.LevelUiPaths.JokerButton(kind)));
            pointer.MoveTo(from);
            yield return steps.Seconds(settings.DragHoldSeconds);
        }

        /// <summary>The level restarted, <paramref name="plan"/>'s first moves played, and the pointer's way worked out for its move.</summary>
        private IEnumerator SetUp(MovePlan plan)
        {
            if (plan == null)
            {
                throw new CaptureSkipException($"no such move was found on level {busiest}");
            }

            yield return Restart();
            var state = BoardState.CreateInitial(level);
            foreach (var move in plan.Setup)
            {
                Aim(state, move);
                yield return Carry(move);
                hasMoved = false;
                pointer.Release();
                yield return Until("a move before the measured one", () => hasMoved && !board.IsBusy);
                state = MovePlanner.After(level, state, move);
            }

            expectedMove = null;
            hasDragStarted = false;
            Aim(state, plan.Move);
        }

        private void Aim(BoardState state, Move move)
        {
            var origin = state.Origins[move.BlockIndex];
            var isPush = move.TargetOrigin == origin;
            var cell = origin + level.SpecAt(move.BlockIndex).Cells[0];
            from = Screen(cell, default, 0f);
            to = Screen(cell, MovePlanner.Toward(level, state, move), isPush ? settings.PushCells : 1f);
        }

        // The block held over where the move ends, the button still down.
        private IEnumerator Carry(Move move)
        {
            yield return Grab();
            expectedMove = move;
            pointer.MoveTo(to);
            yield return steps.Seconds(settings.DragHoldSeconds);
        }

        private IEnumerator Grab()
        {
            hasDragStarted = false;
            pointer.MoveTo(from);
            yield return StepRunner.Frames(settings.SettleFrames);
            pointer.Press();
            yield return Until("the block to be grabbed", () => hasDragStarted);
        }

        private Vector2 Screen(Coord cell, Coord direction, float cells)
        {
            var layout = BusiestLevel.Layout(game.Runtime, level);
            var place = layout.CellCenter(cell) + new Vector2(direction.X, direction.Y) * (cells * layout.CellSize);
            var camera = game.Parts.Find<Camera>(CaptureParts.BoardCameraField);
            return camera.WorldToScreenPoint(board.transform.position + (Vector3)place);
        }

        // ---- what comes after them ---------------------------------------------

        // Back over its own place first, so the release makes no move.
        private IEnumerator LetGoInPlace()
        {
            pointer.MoveTo(from);
            yield return steps.Seconds(settings.DragHoldSeconds);
            yield return Release();
        }

        private IEnumerator Release()
        {
            pointer.Release();
            yield return StepRunner.Frames(settings.SettleFrames);
            yield return Until("the board to stand still", () => !board.IsBusy);
        }

        // ---- the file ----------------------------------------------------------

        private string Write(bool isWaitLeftOut)
        {
            var now = DateTime.Now;
            var report = new NumberReport();
            report.AddFact(NumberReport.DateFact, now.ToString(DateFormat, System.Globalization.CultureInfo.InvariantCulture));
            report.AddCondition("Unity", Application.unityVersion);
            report.AddCondition("Game view", $"{viewSize.x}x{viewSize.y}");
            report.AddFact("about", "These numbers come from the Editor. They are for comparing before with after on one computer, not for how fast the web build is.");
            report.AddCondition("busiest level", busiest.ToString(System.Globalization.CultureInfo.InvariantCulture));
            MeasureReport.AddBatcher(report, isBatcherOnInProject);
            report.AddFact("board atlas", atlasUse);
            report.AddFact("frame time", isWaitLeftOut
                ? $"\"{FrameRecorders.PlayerLoopName}\" less \"{FrameRecorders.WaitName}\", the wait for vSync or a target frame rate"
                : $"the whole of \"{FrameRecorders.PlayerLoopName}\", because this Unity has no \"{FrameRecorders.WaitName}\" marker; a wait for vSync may be in it");
            report.AddFact("garbage and draw calls", "Unity counts them for the whole Editor's frame, so other visible windows add to them; keep the same ones open for two files");
            report.AddFact("runs", $"the first run of each situation is not counted, {settings.CountedRepeats} are");
            foreach (var result in results)
            {
                MeasureReport.Add(report, result);
            }

            var failed = results.FindAll(result => result.Problem != null);
            if (!NumberReport.TryWrite(report, outputFolder, DatedPrefix, LatestName, now, out var path, out var error))
            {
                return $"The numbers could not be written: {error}";
            }

            var summary = $"Measured {results.Count - failed.Count} of {situations.Count} situations into {path} and {LatestName}.";
            foreach (var result in failed)
            {
                summary += $"\n\nNot measured: {result.Name}, because {result.Problem}.";
            }

            return summary;
        }

        /// <summary>A state of the game to count frames in.</summary>
        private sealed class Situation
        {
            public Situation(string name)
            {
                Name = name;
            }

            public string Name { get; }

            /// <summary>Brings the game to the place, once.</summary>
            public Func<IEnumerator> Load { get; set; }

            /// <summary>Before each run; null for nothing.</summary>
            public Func<IEnumerator> Prepare { get; set; }

            /// <summary>The input the counting starts with; null for none.</summary>
            public Action Input { get; set; }

            /// <summary>Called for every counted frame with their number; null for nothing.</summary>
            public Action<int> EachFrame { get; set; }

            /// <summary>Whether the last frame but one has been counted.</summary>
            public Func<bool> IsOver { get; set; }

            /// <summary>After each run, not counted; null for nothing.</summary>
            public Func<IEnumerator> After { get; set; }

            /// <summary>What the frame reported on its own is; null for none.</summary>
            public string MarkedFrame { get; set; }

            /// <summary>Whether it is measured with the SRP Batcher the other way.</summary>
            public bool IsBatcherTurned { get; set; }
        }
    }
}
