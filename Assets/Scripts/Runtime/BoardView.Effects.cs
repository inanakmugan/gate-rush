using System;
using System.Collections.Generic;
using DG.Tweening;
using GateRush.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace GateRush.Runtime
{
    /// <summary>
    /// The feedback animations of <see cref="BoardView"/> (Module 18): the
    /// grabbed block's lift and outline, and the two stages that present a
    /// move.
    /// </summary>
    /// <remarks>
    /// <para><b>Two stages.</b> <see cref="Present"/> waits for the settle, then
    /// <b>leave</b> plays the clear on the old drawing — a destroyed block is
    /// handed over to debris and passes through its gate, a layered one
    /// peels — and
    /// <b>arrive</b> redraws from the new state and plays every other change
    /// on the new drawing: what went away (a shutter, a padlock and chains) as
    /// a temporary piece under <c>Effects/Stage</c> animated away, what came in
    /// (a spawned block) from its source to its place, and badges that
    /// counted down popping. A stage with nothing to play is skipped at once.
    /// <see cref="IsBusy"/> holds through both.</para>
    /// <para><b>Debris</b> — a destroyed block passing through its gate or
    /// breaking in place, the cubes, shards and sparkles, the gate's glow, and
    /// a finished elevator sinking away — plays on its own, with
    /// <see cref="debrisId"/> as its tweens' id. The blocks and the elevator
    /// move under <c>Effects/Debris</c>; every cube, shard, sparkle and glow is
    /// a renderer lent by the debris pool (<see cref="DebrisPool"/>, Module
    /// 47) and given back when it ends, so none is made or destroyed in play.
    /// It does not hold <see cref="IsBusy"/>, and the view's own redraw
    /// between the stages, which kills the view's id, leaves it playing. Only
    /// <see cref="Rebuild"/>, <see cref="Clear"/>, disabling and destroying
    /// remove it.</para>
    /// <para><b>Waiting for a pass.</b> A presentation that ends while a block
    /// is still passing through its gate reports done only once the last one
    /// is through, so the win panel waits for it without holding input.</para>
    /// </remarks>
    public sealed partial class BoardView
    {
        // Doors of the board drawing hidden while a wave rises, shown again
        // when the arrive stage ends.
        private readonly List<GameObject> hiddenDoors = new List<GameObject>();

        // A presentation holds its state, changes and callback from Present
        // until it ends; the stages flag says whether leave has started.
        private bool isPresenting;
        private bool hasStagesStarted;
        private BoardState presentedState;
        private BoardState leftState;
        private MoveChanges presentedChanges;
        private int presentedMoveNumber;
        private Action presentationDone;

        // Destroyed blocks still passing through their gates, and the
        // presentations that ended while one was: reported done once the last
        // is through.
        private readonly List<Action> doneAfterPasses = new List<Action>();
        private int passesInFlight;

        // The glow of the gate pulling the dragged block (Module 22), while
        // the drag holds it: its sprite, gate, full-opacity colour and the
        // opacity shown. Null and -1 when no gate pulls.
        private SpriteRenderer pullGlow;
        private int pullGlowGate = -1;
        private Color pullGlowTint;
        private float pullGlowAlpha;

        // The generator preview of the drag in progress, or of the last one
        // while it fades out (Module 26): its pieces' root under
        // Effects/Preview, their fade, the block whose grab showed it, the
        // opacity shown, whether it is fading toward shown or toward gone,
        // and the fade playing. Null and -1 when there is no preview.
        private Transform previewSet;
        private Fade previewFade;
        private int previewBlock = -1;
        private float previewOpacity;
        private bool isPreviewShown;
        private Tween previewTween;

        /// <summary>
        /// Raised when the leave stage of a presentation starts playing, with
        /// the move's changes — the moment its sounds start (Module 25). Never
        /// raised for a presentation that is abandoned before the stage
        /// (<see cref="Rebuild"/>, <see cref="Clear"/>) or finished at once
        /// after a disable.
        /// </summary>
        public event Action<MoveChanges> LeaveStarted;

        /// <summary>
        /// Raised when the arrive stage of a presentation starts playing, on
        /// the new drawing, with the move's changes. Never raised for a
        /// presentation that is abandoned before the stage or finished at
        /// once after a disable.
        /// </summary>
        public event Action<MoveChanges> ArriveStarted;

        /// <summary>
        /// Shows the result of a move: waits for the dragged block to settle,
        /// plays the leave stage on the old drawing, redraws from
        /// <paramref name="state"/>, plays the arrive stage, and calls
        /// <paramref name="onDone"/>. <see cref="IsBusy"/> holds throughout. A
        /// <see cref="Rebuild"/> before then abandons it, and
        /// <paramref name="onDone"/> is never called.
        /// </summary>
        /// <param name="state">The state the move produced.</param>
        /// <param name="changes">What the move changed (<see cref="MoveChanges"/>).</param>
        /// <param name="moveNumber">The move's number in this attempt at the level; seeds the bursts.</param>
        /// <param name="onDone">
        /// Called once the board shows <paramref name="state"/> at rest and
        /// every destroyed block has passed wholly through its gate.
        /// </param>
        public void Present(BoardState state, MoveChanges changes, int moveNumber, Action onDone)
        {
            Present(state, changes, moveNumber, null, onDone);
        }

        /// <summary>
        /// Shows the result of a move or, with <paramref name="approach"/>, of
        /// a Rocket or a Broom (Module 51): its approach plays first, on the
        /// old drawing, and the clears play as it hits them, in place of the
        /// leave stage; the arrive stage follows the last hit and the last
        /// peel. <see cref="IsBusy"/> holds until that stage is over, and
        /// <see cref="IsHoldingTime"/> until the last hit. A Broom still
        /// leaving from the joker before is taken away at once.
        /// </summary>
        /// <inheritdoc cref="Present(BoardState, MoveChanges, int, Action)"/>
        /// <param name="approach">The joker's approach; null for a move.</param>
        public void Present(BoardState state, MoveChanges changes, int moveNumber, JokerApproach approach, Action onDone)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (changes == null)
            {
                throw new ArgumentNullException(nameof(changes));
            }

            isPresenting = true;
            hasStagesStarted = false;
            presentedState = state;
            presentedChanges = changes;
            presentedMoveNumber = moveNumber;
            presentationDone = onDone;
            leftState = drawnState;

            if (approach != null)
            {
                EndApproach();
                presentingApproach = new RunningApproach(approach);
            }
            else
            {
                // A Broom may go on leaving over a move; a shake may not.
                presentingApproach = null;
                if (runningApproach != null)
                {
                    runningApproach.IsShakeStopped = true;
                }

                RestBoard();
            }

            // A block that is destroyed is still lifted when its exit starts.
            // Settle began its drop in this same frame, so undoing it shows
            // nothing.
            var clears = changes.Clears;
            for (var i = 0; i < clears.Count; i++)
            {
                if (clears[i].IsDestroyed
                    && drawnBlocks.TryGetValue(clears[i].BlockIndex, out var block)
                    && block.LiftGroup != null)
                {
                    block.LiftTween?.Kill();
                    block.LiftTween = null;
                    ApplyLift(block, 1f);
                }
            }

            if (settleTween == null)
            {
                StartStages();
            }
        }

        private void ResetPresentation()
        {
            isPresenting = false;
            presentingApproach = null;
            hasStagesStarted = false;
            presentedState = null;
            leftState = null;
            presentedChanges = null;
            presentationDone = null;
            hiddenDoors.Clear();
        }

        /// <summary>
        /// Ends the presentation, freeing input, and reports it done — at once
        /// when no block is still passing through a gate, otherwise when the
        /// last one is through (<see cref="OnPassEnded"/>), so a win's panel
        /// never opens over a block still leaving.
        /// </summary>
        private void EndPresentation()
        {
            var done = presentationDone;
            ResetPresentation();
            if (done == null)
            {
                return;
            }

            if (passesInFlight > 0)
            {
                doneAfterPasses.Add(done);
                return;
            }

            done();
        }

        /// <summary>
        /// A block is wholly through its gate. When it was the last one
        /// passing, every presentation waiting on the passes is reported done,
        /// in the order they ended.
        /// </summary>
        private void OnPassEnded()
        {
            passesInFlight = Math.Max(0, passesInFlight - 1);
            if (passesInFlight == 0)
            {
                ReleaseDoneAfterPasses();
            }
        }

        private void ReleaseDoneAfterPasses()
        {
            if (doneAfterPasses.Count == 0)
            {
                return;
            }

            var waiting = doneAfterPasses.ToArray();
            doneAfterPasses.Clear();
            for (var i = 0; i < waiting.Length; i++)
            {
                waiting[i]();
            }
        }

        /// <summary>
        /// Finishes an interrupted presentation at its end state, skipping what
        /// was left to play, and reports it done.
        /// </summary>
        private void FinishPresentationAtOnce()
        {
            var state = presentedState;
            var done = presentationDone;

            Rebuild(state);
            done?.Invoke();
        }

        /// <summary>
        /// Runs one stage of a move's presentation. The session has moved on
        /// already, so a stage that throws may not leave the board busy, which
        /// would refuse every later grab: the error is logged and the new
        /// state shown at once, without what was left to play. A stage often
        /// starts from a tween's callback, where DOTween would swallow the
        /// exception. Nothing is redrawn when the presentation had ended
        /// before the error, as then only its callback threw.
        /// </summary>
        private void PlayStage(Action stage)
        {
            try
            {
                stage();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                if (isPresenting)
                {
                    DrawAfresh();
                }
            }
        }

        /// <summary>
        /// The leave stage, on the old drawing: every destroyed block is handed
        /// over to debris and starts passing through its gate
        /// (<see cref="PassThroughGate"/>), which never holds the stage; every
        /// surviving layered block peels, bumps into its gate
        /// (<see cref="PeelBump"/>) and sets off its gate's glow and cubes
        /// (<see cref="PlayPeelDebris"/>), which do not hold the stage either.
        /// Then the arrive stage, at once when there is no peel or bump to
        /// wait for. A joker with an approach has no leave stage: its clears
        /// play one by one as they are hit (<see cref="PlayHit"/>).
        /// </summary>
        private void PlayLeave()
        {
            hasStagesStarted = true;
            Sequence leave = null;

            var clears = presentedChanges.Clears;
            var (cubeShares, sparkleShares) = BreakShares(clears, breakCubeBurst);
            for (var i = 0; i < clears.Count; i++)
            {
                PlayClear(clears[i], cubeShares[i], sparkleShares[i], breakCubeBurst, ref leave);
            }

            // Raised once the stage's own tweens are set up, and whatever the
            // stage holds for: a destroyed block's pass is debris, which the
            // sequence never waits on, and it sounds all the same.
            LeaveStarted?.Invoke(presentedChanges);

            if (leave == null)
            {
                PlayArrive();
                return;
            }

            leave.OnComplete(() => PlayStage(PlayArrive));
        }

        /// <summary>
        /// Plays one clear on the old drawing: the one path for a move's leave
        /// stage and a joker's hits (Module 51). What the arrive stage has to
        /// wait for, a peel or a bump, is added to
        /// <paramref name="waited"/>, made on first need and carrying this
        /// view as its id; debris is not.
        /// <para><b>A joker's clears (Module 34)</b> are in place
        /// (<see cref="ClearedBlock.IsInPlace"/>): a destroyed block breaks
        /// apart where it stands (<see cref="BreakApart"/>); a surviving one
        /// peels with no bump, glow or cubes, since no gate is involved —
        /// unless it was drawn frozen, whose colours the player may not see
        /// (M3, D13): its ice only bursts, and it stays drawn in ice until the
        /// arrive stage redraws it, thawed or not.</para>
        /// </summary>
        /// <param name="cubeCount">The block's share of the joker's cubes (<see cref="BreakShares"/>).</param>
        /// <param name="sparkleCount">Its share of the joker's sparkles.</param>
        /// <param name="cubeLayout">How the cubes of a block breaking in place fly.</param>
        private void PlayClear(ClearedBlock clear, int cubeCount, int sparkleCount, BurstSettings cubeLayout, ref Sequence waited)
        {
            if (!drawnBlocks.TryGetValue(clear.BlockIndex, out var block))
            {
                return;
            }

            if (clear.IsDestroyed)
            {
                if (clear.IsInPlace)
                {
                    BreakApart(block, clear, cubeCount, sparkleCount, cubeLayout);
                }
                else
                {
                    PassThroughGate(block, clear);
                }

                return;
            }

            if (clear.IsInPlace && block.IsIce)
            {
                // Only a joker clears a frozen block, and only in place; a
                // peel would show the colour it exposes (M3).
                ShatterBlock(clear.BlockIndex, leftState.Origins[clear.BlockIndex], BurstKind.Break);
                return;
            }

            // A gate clear's glow, cubes and bump play for every surviving
            // block, also one drawn without an inner shape, whose peel is
            // null. A clear in place has no gate, so it only peels.
            if (!clear.IsInPlace)
            {
                PlayPeelDebris(block, clear);
            }

            var peel = PeelEffect(block, clear.ExposedColor.Value);
            if (peel != null)
            {
                waited = waited ?? DOTween.Sequence().SetId(this);
                waited.Insert(0f, peel);
            }

            if (clear.IsInPlace)
            {
                return;
            }

            var bump = PeelBump(block, clear.GateEdge);
            if (bump != null)
            {
                waited = waited ?? DOTween.Sequence().SetId(this);
                waited.Insert(0f, bump);
            }
        }

        /// <summary>
        /// The arrive stage: redraws from the new state, sends the ice of thawed
        /// blocks and opened gates flying as debris, and plays the rest on the
        /// new drawing — shutters lifting, locks opening, badges popping, spawned
        /// blocks arriving. Ends the presentation at once when nothing plays.
        /// </summary>
        private void PlayArrive()
        {
            var before = leftState;
            var changes = presentedChanges;
            var state = presentedState;

            // Taken out of the old drawing before the redraw would destroy it.
            for (var i = 0; i < changes.FinishedElevators.Count; i++)
            {
                SinkElevator(changes.FinishedElevators[i]);
            }

            Redraw(state);

            for (var i = 0; i < changes.ThawedBlocks.Count; i++)
            {
                ShatterBlockIce(changes.ThawedBlocks[i], state);
            }

            for (var i = 0; i < changes.OpenedGates.Count; i++)
            {
                ShatterGateIce(changes.OpenedGates[i]);
            }

            Sequence arrive = null;
            Sequence Arrive() => arrive = arrive ?? DOTween.Sequence().SetId(this);

            for (var i = 0; i < changes.OpenedShutters.Count; i++)
            {
                Arrive().Insert(0f, LiftShutter(changes.OpenedShutters[i]));
            }

            for (var i = 0; i < changes.UnlockedBlocks.Count; i++)
            {
                var blockIndex = changes.UnlockedBlocks[i];
                Arrive().Insert(0f, OpenLock(blockIndex, state.Origins[blockIndex], before));
            }

            for (var i = 0; i < changes.CountPops.Count; i++)
            {
                if (badges.TryGetValue(changes.CountPops[i], out var badge))
                {
                    Arrive().Insert(0f, PopBadge(badge));
                }
            }

            var waves = new Dictionary<int, List<DrawnBlock>>();
            for (var i = 0; i < changes.Spawns.Count; i++)
            {
                var spawn = changes.Spawns[i];
                if (!drawnBlocks.TryGetValue(spawn.BlockIndex, out var block))
                {
                    continue;
                }

                if (spawn.Source == SpawnerKind.Generator)
                {
                    Arrive().Insert(0f, ArriveFromGenerator(block, spawn.SpawnerIndex));
                    continue;
                }

                if (!waves.TryGetValue(spawn.SpawnerIndex, out var wave))
                {
                    wave = new List<DrawnBlock>();
                    waves.Add(spawn.SpawnerIndex, wave);
                }

                wave.Add(block);
            }

            foreach (var wave in waves)
            {
                RiseFromElevator(Arrive(), wave.Key, wave.Value);
            }

            // As in the leave stage: breaking ice is debris, with no tween in
            // the sequence, and it sounds all the same.
            ArriveStarted?.Invoke(changes);

            if (arrive == null)
            {
                EndPresentation();
                return;
            }

            arrive.OnComplete(FinishArrive);
        }

        /// <summary>
        /// An elevator whose last wave cleared leaves (Module 47): its group,
        /// with every part it was drawn with — the rim and its floor shadow,
        /// baked into the rim's sprite, the hazard strips, and the closed
        /// doors with their handles and shadows — moves from the drawing to
        /// <c>Effects/Debris</c>, keeping its sorting orders, so it shows over
        /// the new floor and under every block. It then sinks: it shrinks about
        /// its region's centre to <see cref="RuntimeConfig.ElevatorSinkEndScale"/>
        /// while it fades, over <see cref="RuntimeConfig.ElevatorSinkSeconds"/>,
        /// and is destroyed. Its doors need no closing: they are drawn closed
        /// whenever no wave is rising, and a finished elevator has none. It is
        /// debris — <see cref="debrisId"/>, never <see cref="IsBusy"/> — and
        /// adds no renderer. Does nothing for an elevator that is not drawn.
        /// </summary>
        private void SinkElevator(int elevatorIndex)
        {
            if (!elevatorRoots.TryGetValue(elevatorIndex, out var root) || root == null || debris == null)
            {
                return;
            }

            elevatorRoots.Remove(elevatorIndex);
            elevatorDoors.Remove(elevatorIndex);
            MoveToDebris(root);

            var elevator = ctx.Elevators[elevatorIndex];
            var centre = RegionViewCells(elevator.Min, elevator.Max).center * layout.CellSize;
            Vector2 rest = root.localPosition;
            var endScale = config.ElevatorSinkEndScale;
            var fade = new Fade(root);
            DOVirtual.Float(0f, 1f, config.ElevatorSinkSeconds, t =>
                {
                    var scale = Mathf.LerpUnclamped(1f, endScale, t);
                    root.localScale = new Vector3(scale, scale, 1f);
                    root.localPosition = rest + (centre - rest) * (1f - scale);
                    fade.Apply(1f - t);
                })
                .SetEase(config.ElevatorSinkEase)
                .SetId(debrisId)
                .OnComplete(() =>
                {
                    if (root != null)
                    {
                        Destroy(root.gameObject);
                    }
                });
        }

        /// <summary>
        /// Hands a drawn root from <c>Board</c> to <c>Effects/Debris</c>,
        /// keeping its local position: both groups rest at this view's
        /// origin, so it stays where it is drawn, and a Rocket's shake, which
        /// moves <c>Board</c> alone, is not carried along (Module 51).
        /// </summary>
        private void MoveToDebris(Transform root)
        {
            root.SetParent(debris, false);
        }

        /// <summary>The arrive stage is over: its temporary pieces go, hidden doors come back.</summary>
        private void FinishArrive()
        {
            DestroyChildren(stage);
            for (var i = 0; i < hiddenDoors.Count; i++)
            {
                if (hiddenDoors[i] != null)
                {
                    hiddenDoors[i].SetActive(true);
                }
            }

            EndPresentation();
        }

        /// <summary>
        /// Lifts a grabbed block: its body grows about the footprint's centre, a
        /// white outline grows out from under it, and a sorting group draws the
        /// whole block above the board.
        /// </summary>
        private void Lift(DrawnBlock block)
        {
            block.LiftTween?.Kill();

            if (block.LiftGroup == null)
            {
                block.LiftGroup = block.Root.gameObject.AddComponent<SortingGroup>();
                block.LiftGroup.sortingOrder = config.LiftedBlockOrder;
            }

            if (block.Outline == null)
            {
                block.Outline = AddGroup(block.Body, "Outline", Vector2.zero);
                // The plain pieces are the block's whole silhouette, so the
                // outline grows out from its edge (Module 46).
                block.OutlineQuarters = AddQuarters(
                    block.Outline, block.Tiles, blockQuarterRect, QuarterLayer.Plain, config.OutlineColor, config.OutlineOrder);
                ApplyLift(block, block.LiftAmount);
            }

            block.LiftTween = TweenLift(block, 1f, null);
        }

        /// <summary>
        /// Drops a lifted block back to rest: the body shrinks back, the outline
        /// retracts to nothing under the face, and then the outline and the
        /// sorting group go. Does nothing for a block at rest.
        /// </summary>
        private void Drop(DrawnBlock block)
        {
            if (block.LiftGroup == null && block.Outline == null)
            {
                return;
            }

            block.LiftTween?.Kill();
            block.LiftTween = TweenLift(block, 0f, () => RemoveLift(block));
        }

        private Tween TweenLift(DrawnBlock block, float to, Action onDone) =>
            DOVirtual.Float(block.LiftAmount, to, config.LiftSeconds, amount => ApplyLift(block, amount))
                .SetEase(config.LiftEase)
                .SetId(this)
                .OnComplete(() =>
                {
                    block.LiftTween = null;
                    onDone?.Invoke();
                });

        /// <summary>
        /// Shows <paramref name="block"/> lifted by <paramref name="amount"/>,
        /// from 0 (at rest) to 1 (held): its body's scale, and its outline's
        /// reach past the block's drawing (<see cref="LiftOutline"/>).
        /// </summary>
        private void ApplyLift(DrawnBlock block, float amount)
        {
            block.LiftAmount = amount;
            SetBodyScale(block, Mathf.LerpUnclamped(1f, config.LiftScale, amount));

            if (block.OutlineQuarters == null)
            {
                return;
            }

            var width = Mathf.Max(0f, config.OutlineWidthCells * amount);
            for (var i = 0; i < block.Tiles.Count; i++)
            {
                var tile = block.Tiles[i];
                PoseQuarter(block.OutlineQuarters[i], tile, QuarterLayer.Plain, CellRectToLocal(LiftOutline.QuarterRect(tile, width)));
            }
        }

        private void RemoveLift(DrawnBlock block)
        {
            if (block.Outline != null)
            {
                Destroy(block.Outline.gameObject);
            }

            if (block.LiftGroup != null)
            {
                Destroy(block.LiftGroup);
            }

            block.Outline = null;
            block.OutlineQuarters = null;
            block.LiftGroup = null;
            block.LiftAmount = 0f;
            SetBodyScale(block, 1f);
        }

        /// <summary>
        /// Scales a block's body about its footprint's centre: shifting the
        /// body by <c>centre · (1 − scale)</c> keeps that centre where it is.
        /// </summary>
        private static void SetBodyScale(DrawnBlock block, float scale)
        {
            block.Body.localScale = new Vector3(scale, scale, 1f);
            block.Body.localPosition = block.FootprintCenter * (1f - scale);
        }

        /// <summary>
        /// A block a joker destroyed breaks apart where it stands (Modules 34
        /// and 47), as debris: it leaves the drawing for <c>Effects/Debris</c>,
        /// flashes toward white over <see cref="RuntimeConfig.BreakFlashSeconds"/>
        /// and fades over <see cref="RuntimeConfig.BreakFadeSeconds"/> where it
        /// is, then is destroyed; meanwhile <paramref name="cubeCount"/> cubes
        /// of its colour burst out of its cells in every direction, away from
        /// its centre, and <paramref name="sparkleCount"/> sparkles show over
        /// it — its shares of the joker's caps (<see cref="BreakShares"/>). A
        /// frozen block keeps its colour hidden (M3): its ice only bursts into
        /// shards, with no flash and no cubes. It travels nowhere and no gate
        /// glows. Like a pass through a gate, every tween carries
        /// <see cref="debrisId"/> and the fade is counted as a pass, so a win's
        /// panel waits for it (<see cref="EndPresentation"/>) while input does
        /// not.
        /// </summary>
        private void BreakApart(DrawnBlock block, ClearedBlock clear, int cubeCount, int sparkleCount, BurstSettings cubeLayout)
        {
            var root = block.Root;

            block.LiftTween?.Kill();
            block.LiftTween = null;
            drawnBlocks.Remove(clear.BlockIndex);
            MoveToDebris(root);

            var origin = leftState.Origins[clear.BlockIndex];
            var flash = 0f;
            if (block.IsIce)
            {
                ShatterBlock(clear.BlockIndex, origin, BurstKind.Break);
            }
            else
            {
                BurstCubes(clear, origin, cubeCount, sparkleCount, cubeLayout);
                flash = config.BreakFlashSeconds;
            }

            var fade = new Fade(root);
            var fadeSeconds = config.BreakFadeSeconds;
            var strength = config.BreakFlashStrength;
            var fadeEase = config.BreakFadeEase;
            passesInFlight++;
            DOVirtual.Float(0f, flash + fadeSeconds, flash + fadeSeconds, time =>
                {
                    // The flash rises to its height, then the block fades out
                    // still flashed: the cubes take its place.
                    var whiten = flash > 0f ? strength * Mathf.Clamp01(time / flash) : 0f;
                    var opacity = time <= flash ? 1f : 1f - DOVirtual.EasedValue(0f, 1f, (time - flash) / fadeSeconds, fadeEase);
                    fade.Apply(opacity, whiten);
                })
                .SetEase(Ease.Linear)
                .SetId(debrisId)
                .OnComplete(() =>
                {
                    if (root != null)
                    {
                        Destroy(root.gameObject);
                    }

                    OnPassEnded();
                });
        }

        /// <summary>
        /// The cubes and sparkles of a block breaking in place: cubes in the
        /// colour <paramref name="clear"/> removed, flying out from the
        /// footprint's centre with <paramref name="cubeLayout"/>, the joker's,
        /// and sparkles over it, each at most its share of the joker's caps,
        /// seeded from the kind, the block and the move.
        /// </summary>
        private void BurstCubes(ClearedBlock clear, Coord origin, int cubeCount, int sparkleCount, BurstSettings cubeLayout)
        {
            var cells = ctx.SpecAt(clear.BlockIndex).Cells;
            var centre = FootprintCenterCells(cells);
            var areas = CellAreas(cells);
            Vector2 ToLocal(Vector2 cellsInBlock) => GridToLocal(new Vector2(origin.X, origin.Y) + cellsInBlock);

            var cubes = BurstLayout.Pieces(
                areas, null, centre, BurstLayout.Seed(BurstKind.Break, clear.BlockIndex, presentedMoveNumber), cubeLayout, cubeCount);
            PlayBurst(
                cubes, ToLocal, layout.CellSize, DebrisKind.Cube, config.BlockFill(clear.RemovedColor),
                config.CubeSeconds, config.CubeEase, config.CubeEndScale, 0f);

            if (sparkleCount > 0)
            {
                var sparkles = BurstLayout.Pieces(
                    areas, null, centre, BurstLayout.Seed(BurstKind.BreakSparkle, clear.BlockIndex, presentedMoveNumber),
                    breakSparkleBurst, sparkleCount);
                PlayBurst(
                    sparkles, ToLocal, layout.CellSize, DebrisKind.Sparkle, Color.white,
                    config.BreakSparkleSeconds, config.CubeEase, config.BreakSparkleEndScale, 0f);
            }
        }

        /// <summary>
        /// Each clear's share of a joker's caps (Module 47): for every block
        /// destroyed in place and drawn unfrozen, the cubes its footprint
        /// wants under <paramref name="cubeLayout"/>'s own cap and the
        /// sparkles it wants, one a cell up to
        /// <see cref="RuntimeConfig.BreakSparkleCount"/>; then the move's caps
        /// split over them all (<see cref="BurstLayout.ShareCap"/>), so a
        /// Broom's breaks stay within one budget even when they all fly at
        /// once. Zero for every other clear.
        /// </summary>
        private (int[] cubes, int[] sparkles) BreakShares(IReadOnlyList<ClearedBlock> clears, BurstSettings cubeLayout)
        {
            var cubes = new int[clears.Count];
            var sparkles = new int[clears.Count];
            for (var i = 0; i < clears.Count; i++)
            {
                var clear = clears[i];
                if (!clear.IsDestroyed || !clear.IsInPlace
                    || !drawnBlocks.TryGetValue(clear.BlockIndex, out var block) || block.IsIce)
                {
                    continue;
                }

                var cells = ctx.SpecAt(clear.BlockIndex).Cells.Count;
                cubes[i] = Math.Min(cubeLayout.CountPerArea * cells, cubeLayout.Cap);
                sparkles[i] = Math.Min(cells, config.BreakSparkleCount);
            }

            return (BurstLayout.ShareCap(cubes, config.BreakCubeMoveCap), BurstLayout.ShareCap(sparkles, config.BreakSparkleMoveCap));
        }

        /// <summary>
        /// A destroyed block passes through its gate as debris: it leaves the
        /// drawing for <c>Effects/Debris</c>, is clipped at the gate's inner
        /// line (<see cref="ClipAtGate"/>), and slides out at a steady speed —
        /// its depth, which takes it wholly through
        /// (<see cref="GateExit.DepthCells"/>), at
        /// <see cref="RuntimeConfig.ExitSecondsPerCell"/> — while
        /// its lift drops, cubes stream out beneath the gate
        /// (<see cref="BurstLayout.Stream"/>) and the gate glows inward. Every
        /// tween carries <see cref="debrisId"/>, so the stages and the redraw
        /// never touch it and it never holds <see cref="IsBusy"/>; the pass is
        /// counted, so a win's panel waits for it (<see cref="EndPresentation"/>).
        /// </summary>
        private void PassThroughGate(DrawnBlock block, ClearedBlock clear)
        {
            var edge = clear.GateEdge;
            var root = block.Root;

            block.LiftTween?.Kill();
            block.LiftTween = null;
            drawnBlocks.Remove(clear.BlockIndex);
            MoveToDebris(root);
            var mask = ClipAtGate(block, edge, out var maskCenter);

            var depth = GateExit.DepthCells(block.Cells, edge);
            var passSeconds = depth * config.ExitSecondsPerCell;
            var travel = GateExit.Outward(edge) * CellsToWorld(depth);
            Vector2 start = root.localPosition;

            Tween drop = null;
            if (block.LiftAmount > 0f)
            {
                drop = DOVirtual.Float(block.LiftAmount, 0f, config.LiftSeconds, amount => ApplyLift(block, amount))
                    .SetEase(config.LiftEase)
                    .SetId(debrisId);
            }

            passesInFlight++;
            DOVirtual.Float(0f, 1f, passSeconds, t =>
                {
                    root.localPosition = start + travel * t;
                    mask.localPosition = maskCenter - (Vector2)root.localPosition;
                })
                .SetEase(config.ExitEase)
                .SetId(debrisId)
                .OnComplete(() =>
                {
                    drop?.Kill();
                    if (root != null)
                    {
                        Destroy(root.gameObject);
                    }

                    OnPassEnded();
                });

            StreamCubes(block, clear, BurstKind.Exit, passSeconds, 1f);
            PlayGateGlow(clear.GateIndex, passSeconds);
        }

        /// <summary>
        /// Cubes in the colour <paramref name="clear"/> removed stream out
        /// beneath its gate over <paramref name="seconds"/>, as debris:
        /// <paramref name="countFraction"/> of what a destroyed block of
        /// <paramref name="block"/>'s footprint streams
        /// (<see cref="BurstLayout.StreamCount"/>), seeded from
        /// <paramref name="kind"/>, the block and the move, so an exit's and a
        /// peel's never share pieces. The one stream for both; only the
        /// arguments differ.
        /// </summary>
        private void StreamCubes(DrawnBlock block, ClearedBlock clear, BurstKind kind, float seconds, float countFraction)
        {
            var gate = ctx.Gates[clear.GateIndex];
            var cubes = BurstLayout.Stream(
                ctx.Width, ctx.Height, clear.GateEdge, gate.Offset, gate.Width, layout.FrameThicknessCells,
                block.Cells.Count, seconds,
                BurstLayout.Seed(kind, clear.BlockIndex, presentedMoveNumber), cubeBurst, countFraction);
            if (cubes.Count == 0)
            {
                return;
            }

            PlayBurst(
                cubes, GridToLocal, layout.CellSize, DebrisKind.Cube, config.BlockFill(clear.RemovedColor),
                config.CubeSeconds, config.CubeEase, config.CubeEndScale, 0f);
        }

        /// <summary>
        /// What a peel shows at its gate beside the peel itself (Module 20):
        /// the gate glows for the peel's duration and cubes of the removed
        /// colour stream out beneath it, a
        /// <see cref="RuntimeConfig.PeelCubeFraction"/> of an exit's. Both are
        /// debris, like an exit's: the redraw between the stages never cuts
        /// them short and they never hold <see cref="IsBusy"/>. The block
        /// stays on the board, so this is not counted as a pass.
        /// </summary>
        private void PlayPeelDebris(DrawnBlock block, ClearedBlock clear)
        {
            StreamCubes(block, clear, BurstKind.Peel, config.PeelSeconds, config.PeelCubeFraction);
            PlayGateGlow(clear.GateIndex, config.PeelSeconds);
        }

        /// <summary>
        /// A peeling block's push into its gate: its root moves toward the
        /// gate by <see cref="RuntimeConfig.PeelBumpCells"/> over the first
        /// half of the peel and back over the second, each half shaped by
        /// <see cref="RuntimeConfig.PeelBumpEase"/>, and ends exactly where it
        /// started. It draws over the gate's mouth, unclipped, by that much.
        /// </summary>
        /// <remarks>
        /// <para><b>Order.</b> The leave stage starts only once the settle has
        /// finished or been stopped (<see cref="Present"/>,
        /// <see cref="OnSettled"/>), so the root is at rest in its cell and
        /// nothing else moves it while this plays. The lift's drop may still
        /// be running: it scales the block's body about the footprint's
        /// centre and never touches the root, so the two do not overwrite
        /// each other. The bump lasts as long as the peel and runs in the
        /// leave stage's sequence, so the root is back before the arrive
        /// stage redraws.</para>
        /// </remarks>
        /// <returns>The bump, to run in the leave stage's sequence; or null when the bump is 0, which disables it.</returns>
        private Tween PeelBump(DrawnBlock block, BoardEdge gateEdge)
        {
            if (!(config.PeelBumpCells > 0f))
            {
                return null;
            }

            var root = block.Root;
            Vector2 rest = root.localPosition;
            var reach = GateExit.Outward(gateEdge) * CellsToWorld(config.PeelBumpCells);
            var ease = config.PeelBumpEase;

            // Linear time: the there-and-back is the bump's whole shape. Its
            // height is 0 at both ends of the peel and 1 at the middle.
            return DOVirtual.Float(0f, 1f, config.PeelSeconds, t =>
                {
                    var height = 1f - Mathf.Abs(2f * t - 1f);
                    root.localPosition = rest + reach * DOVirtual.EasedValue(0f, 1f, height, ease);
                })
                .SetEase(Ease.Linear)
                .OnComplete(() => root.localPosition = rest);
        }

        /// <summary>
        /// Clips a passing block at its gate's inner line with a sprite mask in
        /// the block's own sorting group — the lift's, or a new one at the same
        /// order — so it masks this block and nothing else on the board. Only
        /// this block's sprites are set to show inside it. The mask covers
        /// <see cref="GateExit.MaskRect"/>: exactly the inner line on the exit
        /// side, and past the grid by the block's overhang
        /// (<see cref="GateExit.OverhangCells"/>) on the other three, so a
        /// lifted block on a border row keeps its outline there. It is the root's
        /// child, so the pass keeps it still on the board by moving it against
        /// the root; <paramref name="maskCenter"/> is where it stays, in the
        /// view's frame. Labels ignore sprite masks, and a block a move can
        /// destroy carries none; any there are hidden.
        /// </summary>
        private Transform ClipAtGate(DrawnBlock block, BoardEdge edge, out Vector2 maskCenter)
        {
            // One clip per block: an exit that follows a nudged drag replaces
            // the drag's clip rather than adding a second mask. No refresh
            // for the removal: this call ends with one.
            RemoveGateClip(block, refreshMasking: false);

            var root = block.Root;
            if (block.LiftGroup == null)
            {
                block.LiftGroup = root.gameObject.AddComponent<SortingGroup>();
                block.LiftGroup.sortingOrder = config.LiftedBlockOrder;
            }

            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.gameObject.activeSelf)
                {
                    label.gameObject.SetActive(false);
                    block.GateClipHiddenLabels.Add(label.gameObject);
                }
            }

            foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sprite.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }

            var margin = GateExit.OverhangCells(block.Cells, config.LiftScale, config.OutlineWidthCells);
            var area = GridRectToLocal(GateExit.MaskRect(ctx.Width, ctx.Height, edge, margin));
            maskCenter = area.center;

            var go = new GameObject("Exit clip");
            go.transform.SetParent(root, false);
            var mask = go.AddComponent<SpriteMask>();
            mask.sprite = config.CellSprite;
            var bounds = config.CellSprite.bounds.size;
            go.transform.localScale = new Vector3(area.width / bounds.x, area.height / bounds.y, 1f);
            go.transform.localPosition = maskCenter - (Vector2)root.localPosition;
            block.GateClip = go.transform;
            block.GateClipEdge = edge;
            block.GateClipCenter = maskCenter;
            RefreshMasking(root);
            return go.transform;
        }

        /// <summary>
        /// Makes Unity take up a change of masking under
        /// <paramref name="root"/> by turning the root off and on again within
        /// this call.
        /// </summary>
        /// <remarks>
        /// <para>Observed in Play Mode: when a <see cref="SpriteMask"/> is
        /// added and the renderers' <c>maskInteraction</c> is changed at
        /// runtime inside a <see cref="SortingGroup"/> that is already active,
        /// the block keeps drawing as it was registered before — a clipped
        /// block showed as a pale white silhouette for its whole pass — until
        /// its root is re-enabled, which registers its renderers and mask
        /// afresh. Nothing is drawn between the two calls, so the toggle is
        /// never seen.</para>
        /// <para>Nothing under a block's root is a component of this project
        /// and no tween is linked to its objects, so the toggle runs no logic
        /// and stops nothing. Labels the clip hid, and a mask on its way out,
        /// were turned off on their own objects, so they stay off.</para>
        /// <para>Skipped for a root that is not active in the hierarchy — it
        /// registers when it is activated — and when this view is not active
        /// and enabled: a clip can be removed while the view is being torn
        /// down, and nothing is activated then.</para>
        /// </remarks>
        private void RefreshMasking(Transform root)
        {
            if (!isActiveAndEnabled || !root.gameObject.activeInHierarchy)
            {
                return;
            }

            root.gameObject.SetActive(false);
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Undoes <see cref="ClipAtGate"/>: the mask goes, the block's sprites
        /// stop answering to masks, the block's masking is refreshed
        /// (<see cref="RefreshMasking"/>) and the labels the clip hid show
        /// again. The sorting group stays: while a block is dragged it is the
        /// lift's, which removes it. Does nothing at all — no refresh either —
        /// for a block that is not clipped: the drag asks this every frame.
        /// </summary>
        private void RemoveGateClip(DrawnBlock block) => RemoveGateClip(block, refreshMasking: true);

        /// <summary>
        /// The one removal of a gate clip. <paramref name="refreshMasking"/> is
        /// false only for <see cref="ClipAtGate"/>, which replaces the clip and
        /// refreshes once itself; everything else goes through
        /// <see cref="RemoveGateClip(DrawnBlock)"/>.
        /// </summary>
        private void RemoveGateClip(DrawnBlock block, bool refreshMasking)
        {
            if (block.GateClip == null)
            {
                return;
            }

            // Destroy waits for the end of the frame; off now, so it cannot
            // mask alongside a clip added in the same frame.
            block.GateClip.gameObject.SetActive(false);
            Destroy(block.GateClip.gameObject);
            block.GateClip = null;

            foreach (var sprite in block.Root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sprite.maskInteraction = SpriteMaskInteraction.None;
            }

            // Before the labels come back, so they are not toggled with it.
            if (refreshMasking)
            {
                RefreshMasking(block.Root);
            }

            foreach (var label in block.GateClipHiddenLabels)
            {
                if (label != null)
                {
                    label.SetActive(true);
                }
            }

            block.GateClipHiddenLabels.Clear();
        }

        /// <summary>
        /// Keeps a clipped block's mask still on the board while the block's
        /// root moves: the mask is the root's child, so it is moved against
        /// it. Does nothing for a block that is not clipped.
        /// </summary>
        private static void HoldGateClip(DrawnBlock block)
        {
            if (block.GateClip != null)
            {
                block.GateClip.localPosition = block.GateClipCenter - (Vector2)block.Root.localPosition;
            }
        }

        /// <summary>
        /// The clip of a dragged block (Module 22): while a gate pulls it and
        /// its own footprint, drawn at <paramref name="drawn"/>, crosses that
        /// gate's inner line (<see cref="GateExit.FootprintCrossesInnerLine"/>)
        /// — the nudge into the gate's mouth — it is clipped there exactly as
        /// a passing block is (<see cref="ClipAtGate"/>), so it goes into the
        /// mouth rather than over the gate and the frame. The clip goes the
        /// moment that stops being true. Called after the root has been moved.
        /// </summary>
        private void ClipDraggedAtGate(DrawnBlock block, Vector2 drawn, PullTarget? pull)
        {
            if (pull.HasValue)
            {
                var edge = ctx.Gates[pull.Value.GateIndex].Edge;
                if (GateExit.FootprintCrossesInnerLine(ctx.Width, ctx.Height, edge, block.Cells, drawn))
                {
                    if (block.GateClip == null || block.GateClipEdge != edge)
                    {
                        ClipAtGate(block, edge, out _);
                    }

                    HoldGateClip(block);
                    return;
                }
            }

            RemoveGateClip(block);
        }

        /// <summary>
        /// The glow inside gate <paramref name="gateIndex"/> while a block
        /// passes through it: the gradient sprite over
        /// <see cref="GateExit.GlowRect"/>, turned so its strong edge lies on the
        /// gate, tinted from the gate's colour toward white. It fades in, holds
        /// until the block is through, and fades out, as debris.
        /// </summary>
        private void PlayGateGlow(int gateIndex, float passSeconds)
        {
            // Above everything: this glow lights the passing block on purpose.
            var glow = AddGateGlow(gateIndex, config.EffectOrder, out var color);
            if (glow == null)
            {
                return;
            }

            color.a = config.GateGlowAlpha;
            var fadeIn = config.GateGlowFadeInSeconds;
            var fadeOut = config.GateGlowFadeOutSeconds;
            var holdEnd = Mathf.Max(passSeconds, fadeIn);
            var total = holdEnd + fadeOut;
            var ease = config.GateGlowEase;

            void Show(float time)
            {
                var strength = time < fadeIn
                    ? DOVirtual.EasedValue(0f, 1f, time / fadeIn, ease)
                    : time < holdEnd
                        ? 1f
                        : 1f - DOVirtual.EasedValue(0f, 1f, (time - holdEnd) / fadeOut, ease);
                var shown = color;
                shown.a *= strength;
                glow.color = shown;
            }

            Show(0f);
            DOVirtual.Float(0f, total, total, Show)
                .SetEase(Ease.Linear)
                .SetId(debrisId)
                .OnComplete(() => pool.Return(glow));
        }

        /// <summary>
        /// The glow sprite of gate <paramref name="gateIndex"/>, lent by the
        /// debris pool and fully clear, or null when the pool has none free:
        /// the 2D glow (Module 47) over <see cref="GateExit.GlowRect"/> — its
        /// bump across the gate stretched over the gate's width, its falloff
        /// over the glow's depth — turned so its strong edge lies on the gate's
        /// inner line, and drawn with the board's highlight material, which
        /// adds its colour to what is under it rather than covering it.
        /// <paramref name="tint"/> is its colour at full opacity, from the
        /// gate's colour toward white. The one placement the exit's glow and
        /// the pull's glow share; they differ in <paramref name="order"/>, the
        /// exit's above the passing block and the pull's below every block.
        /// </summary>
        private SpriteRenderer AddGateGlow(int gateIndex, int order, out Color tint)
        {
            var gate = ctx.Gates[gateIndex];
            var area = GridRectToLocal(GateExit.GlowRect(
                ctx.Width, ctx.Height, gate.Edge, gate.Offset, gate.Width, config.GateGlowDepthCells));

            // Drawn along the gate before it is turned: the sprite's strong
            // bottom edge faces the way out once turned from "down" to outward.
            var size = new Vector2(CellsToWorld(gate.Width), CellsToWorld(config.GateGlowDepthCells));
            var turn = Vector2.SignedAngle(Vector2.down, GateExit.Outward(gate.Edge));
            tint = Color.Lerp(config.BlockFill(gate.Color), Color.white, config.GateGlowWhiten);
            tint.a = 1f;

            var clear = tint;
            clear.a = 0f;
            var glow = pool?.Borrow(config.GateGlowSprite, MaterialOf(SpriteLook.Highlight), clear, order);
            if (glow != null)
            {
                var bounds = config.GateGlowSprite.bounds.size;
                PosePiece(glow.transform, area.center, turn, new Vector3(size.x / bounds.x, size.y / bounds.y, 1f));
            }

            return glow;
        }

        /// <summary>
        /// Shows the pull of the drag in progress (Module 22): the glow of the
        /// gate <paramref name="pull"/> names, at its strength times the
        /// configured opacity, or none for null. Fed every frame of a drag by
        /// <see cref="ShowDragged"/>.
        /// </summary>
        /// <remarks>
        /// The glow is not debris while the drag holds it: no tween moves it,
        /// its opacity follows the pull, closing on it at a full fade per
        /// <c>Pull Glow Fade Seconds</c> on unscaled time, so a target that
        /// appears at close range does not pop. It sorts at
        /// <see cref="RuntimeConfig.PullGlowOrder"/>, below every block, so it
        /// lights the gate's mouth and not the block in it. It sits under
        /// <c>Effects/Debris</c> because that group outlives the board's
        /// redraws. When the target goes or changes gate, and on
        /// <see cref="Settle"/>, <see cref="Snap"/> and
        /// <see cref="BeginDrag"/>, it is handed to debris to fade out
        /// (<see cref="ReleasePullGlow"/>).
        /// </remarks>
        private void ShowPullGlow(PullTarget? pull)
        {
            if (!pull.HasValue || debris == null)
            {
                ReleasePullGlow();
                return;
            }

            var target = pull.Value;
            if (pullGlow == null || pullGlowGate != target.GateIndex)
            {
                ReleasePullGlow();
                pullGlow = AddGateGlow(target.GateIndex, config.PullGlowOrder, out pullGlowTint);
                if (pullGlow == null)
                {
                    // Every pooled renderer is flying: no glow this frame; the
                    // next one asks again.
                    ForgetPullGlow();
                    return;
                }

                pullGlowGate = target.GateIndex;
                pullGlowAlpha = 0f;
            }

            var goal = target.Strength * config.PullGlowAlpha;
            var fullFadePerSecond = config.PullGlowAlpha / config.PullGlowFadeSeconds;
            pullGlowAlpha = Mathf.MoveTowards(pullGlowAlpha, goal, fullFadePerSecond * Time.unscaledDeltaTime);

            var shown = pullGlowTint;
            shown.a = pullGlowAlpha;
            pullGlow.color = shown;
        }

        /// <summary>
        /// Lets go of the pull's glow: from here it is debris, fading from the
        /// opacity it has to none over the fade time and then destroyed, with
        /// <see cref="debrisId"/> as its tween's id — so a restart, a level
        /// change, disabling and destroying remove it like any debris. Does
        /// nothing when there is no glow.
        /// </summary>
        private void ReleasePullGlow()
        {
            var glow = pullGlow;
            var tint = pullGlowTint;
            var from = pullGlowAlpha;
            ForgetPullGlow();

            if (glow == null)
            {
                return;
            }

            if (!(from > 0f))
            {
                pool.Return(glow);
                return;
            }

            DOVirtual.Float(from, 0f, config.PullGlowFadeSeconds, alpha =>
                {
                    if (glow != null)
                    {
                        var shown = tint;
                        shown.a = alpha;
                        glow.color = shown;
                    }
                })
                .SetEase(Ease.Linear)
                .SetId(debrisId)
                .OnComplete(() => pool.Return(glow));
        }

        /// <summary>
        /// Forgets the pull's glow without touching the sprite: for when the
        /// debris pool is taking every renderer back anyway.
        /// </summary>
        private void ForgetPullGlow()
        {
            pullGlow = null;
            pullGlowGate = -1;
            pullGlowAlpha = 0f;
        }

        /// <summary>
        /// Shows the generator preview for a grab of block
        /// <paramref name="blockIndex"/> (Module 26, D53): for every target
        /// <see cref="GeneratorPreview.For"/> gives on the drawn state, one
        /// rounded cell per board cell the generator's next block will
        /// occupy, in that block's outer colour — the ice colour when it
        /// would spawn frozen (M3) — fading in. Each cell is a rim piece,
        /// inset from the cell's edges, in the lip colour of its fill, and a
        /// fill piece inside the rim on top of it; both are translucent, so
        /// the rim's piece shows faintly through the fill. No studs, lip or
        /// marks: where and what colour, and the machine's screen says the
        /// rest.
        /// </summary>
        /// <remarks>
        /// <para>The pieces sit under <c>Effects/Preview</c>, which outlives
        /// the board's redraws, and sort above the floor and an elevator's
        /// doors and below every block part, so a block on a target cell,
        /// the lifted block and its outline, and a closed shutter cover
        /// them.</para>
        /// <para>A preview still fading out from the grab before is replaced.
        /// When that grab was of this same block, the new one starts from the
        /// opacity the old one had reached, so a quick second grab does not
        /// flicker; otherwise it starts clear.</para>
        /// </remarks>
        private void ShowGeneratorPreview(int blockIndex)
        {
            var from = previewSet != null && previewBlock == blockIndex ? previewOpacity : 0f;
            DiscardGeneratorPreview();

            if (preview == null || drawnState == null)
            {
                return;
            }

            var targets = GeneratorPreview.For(ctx, drawnState, blockIndex);
            if (targets.Count == 0)
            {
                return;
            }

            var inset = config.GeneratorPreviewInsetCells;
            var rimSide = 1f - 2f * inset;
            var rimThickness = CellsToWorld(config.GeneratorPreviewRimCells);
            var corner = CellsToWorld(config.GeneratorPreviewCornerCells);

            previewSet = AddGroup(preview, $"Preview for block {blockIndex}", Vector2.zero);
            for (var t = 0; t < targets.Count; t++)
            {
                var target = targets[t];

                // M3: a block that would spawn frozen shows no colour. Its rim
                // is the lip colour a frozen block is drawn with.
                var face = target.IsFrozen ? config.IceColor : config.BlockFill(target.Color.Value);
                var fill = WithOpacity(face, config.GeneratorPreviewFillAlpha);
                var rim = WithOpacity(config.LipFill(face), config.GeneratorPreviewRimAlpha);

                var group = AddGroup(previewSet, $"Generator {ctx.Generators[target.GeneratorIndex].Id}", Vector2.zero);
                for (var c = 0; c < target.Cells.Count; c++)
                {
                    var cell = target.Cells[c];
                    var outer = GridRectToLocal(new Rect(cell.X + inset, cell.Y + inset, rimSide, rimSide));
                    var inner = outer.size - new Vector2(rimThickness, rimThickness) * 2f;
                    AddSliced(
                        group, $"Rim {cell}", config.RoundedRectSprite, outer.center, outer.size, corner, rim,
                        config.GeneratorPreviewRimOrder);
                    AddSliced(
                        group, $"Fill {cell}", config.RoundedRectSprite, outer.center, inner, corner - rimThickness, fill,
                        config.GeneratorPreviewOrder);
                }
            }

            previewFade = new Fade(previewSet);
            previewBlock = blockIndex;
            ApplyGeneratorPreviewOpacity(from);
            FadeGeneratorPreview(true);
        }

        /// <summary>
        /// Fades the generator preview out and then removes it: the drag that
        /// showed it is over, whatever its outcome. Does nothing when there is
        /// none, or it is already fading out.
        /// </summary>
        private void HideGeneratorPreview()
        {
            if (previewSet != null && isPreviewShown)
            {
                FadeGeneratorPreview(false);
            }
        }

        /// <summary>
        /// Fades the preview from the opacity it has to full
        /// (<paramref name="isShown"/>) or to none, at the rate of a full fade
        /// per <see cref="RuntimeConfig.GeneratorPreviewFadeInSeconds"/> or
        /// <see cref="RuntimeConfig.GeneratorPreviewFadeOutSeconds"/>, so a
        /// fade that starts part-way takes that part of the time. The tween
        /// carries this view as its id. A preview faded to none is removed.
        /// </summary>
        /// <remarks>
        /// <see cref="previewTween"/> must be null or alive on entry: whoever
        /// killed it through the view's id clears the field first
        /// (<see cref="ResumeGeneratorPreviewFade"/>,
        /// <see cref="ForgetGeneratorPreview"/>).
        /// </remarks>
        private void FadeGeneratorPreview(bool isShown)
        {
            previewTween?.Kill();
            previewTween = null;
            isPreviewShown = isShown;

            var to = isShown ? 1f : 0f;
            var fullFade = isShown ? config.GeneratorPreviewFadeInSeconds : config.GeneratorPreviewFadeOutSeconds;
            var seconds = fullFade * Mathf.Abs(to - previewOpacity);
            if (!(seconds > 0f))
            {
                ApplyGeneratorPreviewOpacity(to);
                OnGeneratorPreviewFaded();
                return;
            }

            // Linear: an opacity has no shape to ease.
            previewTween = DOVirtual.Float(previewOpacity, to, seconds, ApplyGeneratorPreviewOpacity)
                .SetEase(Ease.Linear)
                .SetId(this)
                .OnComplete(OnGeneratorPreviewFaded);
        }

        private void ApplyGeneratorPreviewOpacity(float opacity)
        {
            previewOpacity = opacity;
            previewFade.Apply(opacity);
        }

        private void OnGeneratorPreviewFaded()
        {
            previewTween = null;
            if (!isPreviewShown)
            {
                DiscardGeneratorPreview();
            }
        }

        /// <summary>
        /// The view's own redraw killed every tween carrying its id, the
        /// preview's fade among them, and left the preview's pieces, which
        /// are not part of the <c>Board</c> group: the fade starts again from
        /// the opacity it had reached. Does nothing when there is no preview.
        /// </summary>
        private void ResumeGeneratorPreviewFade()
        {
            previewTween = null;
            if (previewSet != null)
            {
                FadeGeneratorPreview(isPreviewShown);
            }
        }

        /// <summary>
        /// Removes the generator preview at once, with its fade. Not for
        /// <see cref="OnDisable"/>, which may not change the hierarchy's
        /// activation and destroys the group's children itself.
        /// </summary>
        private void DiscardGeneratorPreview()
        {
            previewTween?.Kill();
            if (previewSet != null)
            {
                // Destroy waits for the end of the frame; off now, so it is
                // not drawn alongside a preview shown in the same frame.
                previewSet.gameObject.SetActive(false);
                Destroy(previewSet.gameObject);
            }

            ForgetGeneratorPreview();
        }

        /// <summary>
        /// Forgets the generator preview without touching its pieces or its
        /// tween: for when the tweens carrying the view's id have just been
        /// killed and the group it sits in is being destroyed anyway.
        /// </summary>
        private void ForgetGeneratorPreview()
        {
            previewSet = null;
            previewFade = null;
            previewTween = null;
            previewBlock = -1;
            previewOpacity = 0f;
            isPreviewShown = false;
        }

        /// <summary>Ice shards fly out from the centre of a block that thawed, over its unfrozen face.</summary>
        private void ShatterBlockIce(int blockIndex, BoardState state)
        {
            ShatterBlock(blockIndex, state.Origins[blockIndex], BurstKind.Thaw);
        }

        /// <summary>
        /// Ice shards fly out from the centre of block
        /// <paramref name="blockIndex"/>'s footprint at <paramref name="origin"/>,
        /// seeded from <paramref name="kind"/>, the block and the move. The one
        /// burst over a block for a thaw and for a joker's clear of a frozen
        /// block.
        /// </summary>
        private void ShatterBlock(int blockIndex, Coord origin, BurstKind kind)
        {
            var cells = ctx.SpecAt(blockIndex).Cells;
            var pieces = BurstLayout.Pieces(
                CellAreas(cells), null, FootprintCenterCells(cells),
                BurstLayout.Seed(kind, blockIndex, presentedMoveNumber), shardBurst);

            PlayShards(pieces, cellsInBlock => GridToLocal(new Vector2(origin.X, origin.Y) + cellsInBlock));
        }

        /// <summary>Ice shards burst from the ice of a gate that opened, over the coloured gate now drawn.</summary>
        private void ShatterGateIce(int gateIndex)
        {
            var gate = ctx.Gates[gateIndex];
            var areas = new Rect[gate.Width];
            for (var i = 0; i < areas.Length; i++)
            {
                areas[i] = GateCellGridRect(gateIndex, i);
            }

            var span = FrameTiling.EdgeSpanRect(
                ctx.Width, ctx.Height, gate.Edge, gate.Offset, gate.Width, layout.FrameThicknessCells);
            var pieces = BurstLayout.Pieces(
                areas, null, span.center,
                BurstLayout.Seed(BurstKind.GateOpening, gateIndex, presentedMoveNumber), shardBurst);

            PlayShards(pieces, GridToLocal);
        }

        /// <summary>Plays <paramref name="pieces"/> as ice shards, each drawn in its baked colour.</summary>
        private void PlayShards(IReadOnlyList<BurstPiece> pieces, Func<Vector2, Vector2> toLocal)
        {
            PlayBurst(
                pieces, toLocal, layout.CellSize, DebrisKind.Shard, Color.white,
                config.ShardSeconds, config.ShardEase, config.ShardEndScale, config.ShardFallCells);
        }

        /// <summary>What a burst's pieces are drawn as (Module 47).</summary>
        private enum DebrisKind
        {
            /// <summary>A cube: the lit material, tinted, with its white highlight added when <see cref="RuntimeConfig.DrawCubeHighlights"/> is on.</summary>
            Cube,

            /// <summary>An ice shard: one of the three baked sprites by the piece's index, untinted, with the plain material.</summary>
            Shard,

            /// <summary>A sparkle: white, with the plain material.</summary>
            Sparkle
        }

        // A cube's highlight sorts just above the cubes, so the specular
        // material adds it over its own cube; one order step, not a tunable.
        private const int HighlightOrderStep = 1;

        /// <summary>
        /// Plays <paramref name="pieces"/> as debris: each a renderer the debris
        /// pool lends (<see cref="DebrisPool"/>), drawn as
        /// <paramref name="kind"/> says, flying its travel, turning, shrinking
        /// to <paramref name="endScale"/>, falling <paramref name="fallCells"/>
        /// and fading, each after its delay. One tween drives them all, with
        /// <see cref="debrisId"/> as its id, and gives every renderer back when
        /// it ends. A piece the pool has no renderer for is skipped. The one
        /// path for cubes, shards and sparkles.
        /// </summary>
        /// <param name="toLocal">Where a piece's start, in the burst's cell units, is in this view's frame.</param>
        /// <param name="worldPerCell">World units per cell of travel and size.</param>
        private void PlayBurst(
            IReadOnlyList<BurstPiece> pieces, Func<Vector2, Vector2> toLocal, float worldPerCell, DebrisKind kind,
            Color color, float seconds, Ease ease, float endScale, float fallCells)
        {
            if (pieces.Count == 0 || pool == null)
            {
                return;
            }

            var hasHighlight = kind == DebrisKind.Cube && config.DrawCubeHighlights;
            var renderers = new SpriteRenderer[pieces.Count];
            var highlights = hasHighlight ? new SpriteRenderer[pieces.Count] : null;
            var starts = new Vector2[pieces.Count];
            var baseScales = new Vector3[pieces.Count];
            var longestDelay = 0f;

            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                var renderer = BorrowPiece(kind, i, color, config.EffectOrder);
                if (renderer == null)
                {
                    continue;
                }

                renderers[i] = renderer;
                starts[i] = toLocal(piece.Start);
                var side = piece.Size * worldPerCell;
                var bounds = renderer.sprite.bounds.size;
                baseScales[i] = new Vector3(side / bounds.x, side / bounds.y, 1f);
                PosePiece(renderer.transform, starts[i], 0f, baseScales[i]);
                longestDelay = Mathf.Max(longestDelay, piece.DelaySeconds);

                if (hasHighlight)
                {
                    highlights[i] = pool.Borrow(
                        config.CubeHighlightSprite, MaterialOf(SpriteLook.Highlight), Color.white, config.EffectOrder + HighlightOrderStep);
                    if (highlights[i] != null)
                    {
                        PosePiece(highlights[i].transform, starts[i], 0f, baseScales[i]);
                    }
                }
            }

            var fall = fallCells * worldPerCell;
            var total = longestDelay + seconds;
            DOVirtual.Float(0f, total, total, time =>
                {
                    for (var i = 0; i < pieces.Count; i++)
                    {
                        var renderer = renderers[i];
                        if (renderer == null)
                        {
                            continue;
                        }

                        var piece = pieces[i];
                        var u = Mathf.Clamp01((time - piece.DelaySeconds) / seconds);
                        var eased = DOVirtual.EasedValue(0f, 1f, u, ease);
                        var position = starts[i] + piece.Travel * (worldPerCell * eased) + Vector2.down * (fall * u * u);
                        var scale = baseScales[i] * Mathf.LerpUnclamped(1f, endScale, eased);
                        var spin = piece.SpinDegrees * eased;
                        PosePiece(renderer.transform, position, spin, scale);

                        var faded = color;
                        faded.a *= 1f - u;
                        renderer.color = faded;

                        var highlight = highlights?[i];
                        if (highlight != null)
                        {
                            PosePiece(highlight.transform, position, spin, scale);
                            highlight.color = new Color(1f, 1f, 1f, 1f - u);
                        }
                    }
                })
                .SetEase(Ease.Linear)
                .SetId(debrisId)
                .OnComplete(() =>
                {
                    for (var i = 0; i < renderers.Length; i++)
                    {
                        pool.Return(renderers[i]);
                        if (highlights != null)
                        {
                            pool.Return(highlights[i]);
                        }
                    }
                });
        }

        /// <summary>
        /// A renderer from the pool for piece <paramref name="index"/> of a
        /// burst of <paramref name="kind"/>, in <paramref name="color"/>; null
        /// when the pool has none free.
        /// </summary>
        private SpriteRenderer BorrowPiece(DebrisKind kind, int index, Color color, int order)
        {
            switch (kind)
            {
                case DebrisKind.Cube:
                    return pool.Borrow(config.CubeSprite, MaterialOf(SpriteLook.Lit), color, order);
                case DebrisKind.Shard:
                    return pool.Borrow(config.ShardSpriteAt(index), config.SpriteMaterial, color, order);
                default:
                    return pool.Borrow(config.SparkleSprite, config.SpriteMaterial, color, order);
            }
        }

        private static void PosePiece(Transform piece, Vector2 position, float spinDegrees, Vector3 scale)
        {
            piece.localPosition = position;
            piece.localRotation = Quaternion.Euler(0f, 0f, spinDegrees);
            piece.localScale = scale;
        }

        /// <summary>One unit rectangle per cell, in the cells' own frame: where a block's pieces start.</summary>
        private static Rect[] CellAreas(IReadOnlyList<Coord> cells)
        {
            var areas = new Rect[cells.Count];
            for (var i = 0; i < cells.Count; i++)
            {
                areas[i] = new Rect(cells[i].X, cells[i].Y, 1f, 1f);
            }

            return areas;
        }

        /// <summary>
        /// A surviving layered block peels its removed outer colour (Modules
        /// 20 and 46), on the renderers it was drawn with: the window grows
        /// from its inset to the whole body (<see cref="FaceShape"/>) — its
        /// sunken rim fading as it goes, the inner block and its highlight
        /// growing with it over the outer block and its studs — while
        /// the inner block's own studs fade out as the per-cell studs of a
        /// plain block, in <paramref name="exposed"/>'s colour, fade in. It
        /// ends as a plain block of the exposed colour, which is
        /// what the redraw then shows — with a third colour in its window when
        /// the stack goes deeper.
        /// </summary>
        /// <returns>
        /// The peel, to run in the leave stage's sequence, which carries this
        /// view as its id; or null for a block drawn without a window — one
        /// that was cleared while frozen (M3 hides its colours) — which has
        /// nothing to peel and is left to the redraw.
        /// </returns>
        private Tween PeelEffect(DrawnBlock block, BlockColor exposed)
        {
            var layer = block.Layer;
            if (layer == null)
            {
                return null;
            }

            var edgeInset = config.LayerInsetCells;
            var innerInset = config.LayerInnerInsetCells;

            // A footprint has at least one cell, so each quarter list holds
            // at least four quarters, all drawn in one colour.
            var edgeColor = layer.Edge[0].color;
            var exposedFill = config.BlockFill(exposed);
            var innerStudColors = new Color[layer.Studs.Count];
            for (var i = 0; i < innerStudColors.Length; i++)
            {
                innerStudColors[i] = layer.Studs[i].color;
            }

            var plainStuds = AddPeelStuds(block, exposedFill);

            return DOVirtual.Float(0f, 1f, config.PeelSeconds, t =>
                {
                    // An easing may overshoot; a size may follow it, an
                    // opacity may not.
                    var shown = Mathf.Clamp01(t);
                    var opacity = 1f - shown;

                    // Colours first: a quarter's seam overlap follows its
                    // opacity (QuarterLayers.SeamOverlap).
                    SetColor(layer.Edge, WithOpacity(edgeColor, opacity));

                    PoseInset(layer.Edge, block.Tiles, QuarterLayer.ReversedLit, edgeInset * (1f - t));
                    PoseInset(layer.Face, block.Tiles, QuarterLayer.Lit, innerInset * (1f - t));
                    PoseShineInset(layer.Shine, block.Tiles, innerInset * (1f - t));

                    for (var i = 0; i < layer.Studs.Count; i++)
                    {
                        layer.Studs[i].color = WithOpacity(innerStudColors[i], opacity);
                    }

                    for (var i = 0; i < plainStuds.Count; i++)
                    {
                        plainStuds[i].Renderer.color = WithOpacity(plainStuds[i].Color, shown);
                    }
                })
                .SetEase(config.PeelEase);
        }

        /// <summary>
        /// The per-cell studs and gloss of a plain block of
        /// <paramref name="exposedFill"/>, added over the window at nothing
        /// and paired with the colour each fades in to. None for a block that
        /// carries no studs. They are masked as the block's face is, should a
        /// gate's clip hold it.
        /// </summary>
        private List<(SpriteRenderer Renderer, Color Color)> AddPeelStuds(DrawnBlock block, Color exposedFill)
        {
            var studs = new List<(SpriteRenderer Renderer, Color Color)>();
            if (block.IsIce || block.Axis != MovementAxis.Free)
            {
                return studs;
            }

            IRecipeSurface<Transform, SpriteRenderer> surface = this;
            var mask = block.FaceQuarters[0].maskInteraction;
            for (var c = 0; c < block.Cells.Count; c++)
            {
                var cell = block.Cells[c];
                var center = new Vector2(cell.X + 0.5f, cell.Y + 0.5f);
                var stud = surface.Sprite(
                    block.Body, $"Peel studs {cell}", config.StudsSprite, center, Vector2.one, WithOpacity(exposedFill, 0f),
                    config.LayerStudOrder, 0f, SpriteLook.Lit);
                var gloss = surface.Sprite(
                    block.Body, $"Peel gloss {cell}", config.StudGlossSprite, center, Vector2.one,
                    WithOpacity(config.GlossColor, 0f), config.LayerGlossOrder, 0f, SpriteLook.Plain);
                stud.maskInteraction = mask;
                gloss.maskInteraction = mask;
                studs.Add((stud, exposedFill));
                studs.Add((gloss, config.GlossColor));
            }

            return studs;
        }

        private static void SetColor(List<SpriteRenderer> renderers, Color color)
        {
            for (var i = 0; i < renderers.Count; i++)
            {
                renderers[i].color = color;
            }
        }

        /// <summary><paramref name="color"/> at <paramref name="opacity"/> times its own alpha.</summary>
        private static Color WithOpacity(Color color, float opacity) =>
            new Color(color.r, color.g, color.b, color.a * opacity);

        /// <summary>
        /// An opened shutter's panel, drawn again as a temporary piece, lifts
        /// off the blocks now drawn beneath it: it shrinks toward its top edge
        /// while fading.
        /// </summary>
        private Tween LiftShutter(int shutterIndex)
        {
            var shutter = ctx.Shutters[shutterIndex];
            var top = GridToLocal(new Vector2((shutter.Min.X + shutter.Max.X + 1) * 0.5f, shutter.Max.Y + 1));
            var pivot = AddGroup(stage, $"Lifting shutter {shutter.Id}", top);
            var frame = AddGroup(pivot, "Panel", -top);
            DrawShutterPanel(frame, shutterIndex, null);
            var fade = new Fade(pivot);

            return DOVirtual.Float(0f, 1f, config.ShutterLiftSeconds, t =>
                {
                    pivot.localScale = new Vector3(1f, 1f - t, 1f);
                    fade.Apply(1f - t);
                })
                .SetEase(config.ShutterLiftEase);
        }

        /// <summary>
        /// An opened lock's padlock and chains, drawn again as a temporary piece
        /// where the old drawing had them, fade out while growing slightly about
        /// the padlock. Nothing flies.
        /// </summary>
        private Tween OpenLock(int blockIndex, Coord origin, BoardState before)
        {
            var cells = ctx.SpecAt(blockIndex).Cells;

            // The marks as the old drawing had them: the block was locked, so
            // it had its padlock, beside a time-bonus mark if it carried one.
            var shown = before != null ? visibility.Block(before, blockIndex) : default;
            var marks = MarksOf(cells, hasIcon: true, bonusSeconds: shown.TimeBonusSeconds);
            var icon = marks.Icon * layout.CellSize;
            var pivot = AddGroup(stage, $"Opening lock {blockIndex}", OriginToLocal(origin) + icon);
            var frame = AddGroup(pivot, "Lock", -icon);
            DrawLock(frame, cells, marks, null);
            var fade = new Fade(pivot);

            return DOVirtual.Float(0f, 1f, config.LockOpenSeconds, t =>
                {
                    var scale = Mathf.LerpUnclamped(1f, config.LockOpenScale, t);
                    pivot.localScale = new Vector3(scale, scale, 1f);
                    fade.Apply(1f - t);
                })
                .SetEase(config.LockOpenEase);
        }

        /// <summary>A badge scales up to the pop scale and back once, along half a sine.</summary>
        private Tween PopBadge(Transform badge)
        {
            // Linear time: the sine is the pop's whole shape.
            return DOVirtual.Float(0f, 1f, config.BadgePopSeconds, t =>
                {
                    var scale = 1f + (config.BadgePopScale - 1f) * Mathf.Sin(Mathf.PI * t);
                    badge.localScale = new Vector3(scale, scale, 1f);
                })
                .SetEase(Ease.Linear);
        }

        /// <summary>
        /// A generated block starts on its machine's screen, where and at the
        /// size the screen showed it (<see cref="SplitScreen"/>), and grows
        /// while moving to its cells.
        /// </summary>
        private Tween ArriveFromGenerator(DrawnBlock block, int generatorIndex)
        {
            var screen = SplitScreen(
                GridRectToLocal(machines[generatorIndex].Screen), config.MachineScreenCountShare, config.MachineMiniatureFillShare).block;
            var startScale = MiniatureFit(block.Cells, screen, out _) / layout.CellSize;
            Vector2 target = block.Root.localPosition;
            var start = screen.center - block.FootprintCenter;

            void Apply(float e)
            {
                block.Root.localPosition = Vector2.LerpUnclamped(start, target, e);
                SetBodyScale(block, Mathf.LerpUnclamped(startScale, 1f, e));
            }

            Apply(0f);
            return DOVirtual.Float(0f, 1f, config.GeneratorSpawnSeconds, Apply).SetEase(config.GeneratorSpawnEase);
        }

        /// <summary>
        /// An elevator delivers a wave: its doors, drawn again as two temporary
        /// doors with their handles over the hidden ones, slide apart into the
        /// recess's sides; the wave's blocks rise from slightly small and low
        /// to their cells; and the doors close again beneath them.
        /// </summary>
        private void RiseFromElevator(Sequence arrive, int elevatorIndex, List<DrawnBlock> wave)
        {
            var elevator = ctx.Elevators[elevatorIndex];

            if (elevatorDoors.TryGetValue(elevatorIndex, out var doors))
            {
                for (var i = 0; i < doors.Length; i++)
                {
                    doors[i].SetActive(false);
                    hiddenDoors.Add(doors[i]);
                }
            }

            var region = RegionViewCells(elevator.Min, elevator.Max);
            var (leftDoor, rightDoor) = ElevatorDoorRects(config, region);
            var offset = config.ElevatorHandleOffsetCells;
            var left = recipes.Door(stage, "Left door", leftDoor);
            var right = recipes.Door(stage, "Right door", rightDoor);
            var leftHandle = recipes.Handle(stage, "Left handle", new Vector2(region.center.x - offset, region.center.y));
            var rightHandle = recipes.Handle(stage, "Right handle", new Vector2(region.center.x + offset, region.center.y));

            // A handle sits this far in from its door's inner edge, and rides
            // with it while it is on the door.
            var handleIn = offset - config.ElevatorDoorGapCells;
            var halfWidth = leftDoor.width;

            // Each door keeps its outer side against the recess's side and
            // narrows toward it, so the doors slide under the rim unmasked.
            void SetDoors(float width)
            {
                PlaceDoor(left, new Rect(leftDoor.xMin, leftDoor.yMin, width, leftDoor.height));
                PlaceDoor(right, new Rect(rightDoor.xMax - width, rightDoor.yMin, width, rightDoor.height));
                leftHandle.transform.localPosition = new Vector2(CellsToWorld(leftDoor.xMin + width - handleIn), CellsToWorld(region.center.y));
                rightHandle.transform.localPosition = new Vector2(CellsToWorld(rightDoor.xMax - width + handleIn), CellsToWorld(region.center.y));
                leftHandle.enabled = width > handleIn;
                rightHandle.enabled = width > handleIn;
            }

            SetDoors(halfWidth);

            var targets = new Vector2[wave.Count];
            for (var i = 0; i < wave.Count; i++)
            {
                targets[i] = wave[i].Root.localPosition;
                wave[i].Root.gameObject.SetActive(false);
            }

            var drop = CellsToWorld(config.RiseDropCells);

            void Rise(float e)
            {
                for (var i = 0; i < wave.Count; i++)
                {
                    wave[i].Root.localPosition = targets[i] + Vector2.down * (drop * (1f - e));
                    SetBodyScale(wave[i], Mathf.LerpUnclamped(config.RiseStartScale, 1f, e));
                }
            }

            var open = config.DoorsOpenSeconds;
            var rise = config.RiseSeconds;
            arrive.Insert(0f, DOVirtual.Float(0f, 1f, open, t => SetDoors(halfWidth * (1f - t))).SetEase(config.DoorsEase));
            arrive.InsertCallback(open, () =>
            {
                for (var i = 0; i < wave.Count; i++)
                {
                    wave[i].Root.gameObject.SetActive(true);
                }

                Rise(0f);
            });
            arrive.Insert(open, DOVirtual.Float(0f, 1f, rise, Rise).SetEase(config.RiseEase));
            arrive.Insert(
                open + rise,
                DOVirtual.Float(0f, 1f, config.DoorsCloseSeconds, t => SetDoors(halfWidth * t)).SetEase(config.DoorsEase));
        }

        /// <summary>
        /// Lays a sliced door, drawn by <see cref="BoardRecipes{TGroup, TPiece}.Door"/>,
        /// over <paramref name="door"/>, in cells in the view's frame: its
        /// sprite reaches past it for its shadow, at the scale it was drawn at.
        /// </summary>
        private void PlaceDoor(SpriteRenderer renderer, Rect door)
        {
            // Null only when the door's sprite has no slice border, which
            // Generate Art never paints; nothing is drawn to place then.
            if (renderer == null)
            {
                return;
            }

            var scale = renderer.transform.localScale.x;
            var reach = 2f * config.ElevatorDoorShadowMarginCells;
            renderer.transform.localPosition = door.center * layout.CellSize;
            renderer.size = new Vector2(CellsToWorld(door.width + reach) / scale, CellsToWorld(door.height + reach) / scale);
        }
    }
}
