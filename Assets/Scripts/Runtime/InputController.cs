using System;
using System.Collections.Generic;
using GateRush.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GateRush.Runtime
{
    /// <summary>
    /// Wires the Input System to the drag model: pointer presses, moves and
    /// releases go to <see cref="DragController"/>, the block's continuous
    /// position and its settle on release go to <see cref="BoardView"/>, and
    /// the move the release produces goes to <see cref="LevelSession"/>.
    /// <b>R</b> asks for a restart. Decides nothing itself.
    /// </summary>
    /// <remarks>
    /// <para>Mouse and touch share one path through <see cref="Pointer.current"/>:
    /// a touchscreen's primary touch is a pointer like a mouse is. A move the
    /// session rejects is a bug — every drag produces a legal move by
    /// construction — so it is logged as an error, never swallowed.</para>
    /// <para>No drag starts while the view is busy — a block settling, or a
    /// move being presented — or once the level has ended. While the level is
    /// held for an introduction card (Module 19) or the confirmation (Module
    /// 32) no input is read at all, <b>R</b> included — except, in the editor
    /// and development builds, the level keys of <c>DevKeys</c> (Module
    /// 21).</para>
    /// <para><b>UI first.</b> A press on the HUD or the result panel belongs to
    /// the UI and never also starts a drag. On the frame of a press the
    /// pointer's position is raycast against the UI directly, rather than asked
    /// of the input module, whose state on the first frame of a touch may still
    /// be the previous frame's, depending on script order. With no
    /// EventSystem, nothing is UI.</para>
    /// <para><b>Jokers (Module 34, D67).</b> While a Rocket or a Broom is
    /// selected, a press on the board raises <see cref="BoardTapped"/> with
    /// its cell instead of starting a drag; which block that is, and whether
    /// the tap is a valid use, is the listener's question.</para>
    /// <para><b>A drag cut short (Module 52).</b> What a frame's pointer does
    /// to the drag is <see cref="DragInput"/>'s decision: only a release that
    /// was seen makes a move; a touch the system took away, a pointer found up
    /// or gone, and a new press all cancel the open drag. The drag follows the
    /// device that began it. Lost focus and a pause cancel it through
    /// <see cref="CancelDrag"/>, called by the bootstrap. A drag the view
    /// cannot show is given up once, with one logged error.</para>
    /// <para>The drag advances on <see cref="Time.unscaledDeltaTime"/>, the
    /// clock the countdown runs on.</para>
    /// </remarks>
    public sealed class InputController : MonoBehaviour
    {
        // The Input System's id of no touch. Not a tunable.
        private const int NoTouchId = 0;

        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        // The device whose press began the open drag. Read until the drag
        // ends, whatever Pointer.current becomes meanwhile.
        private Pointer dragPointer;

        private PointerEventData uiPointer;
        private EventSystem uiPointerSystem;

        private LevelRun run;
        private DragController drag;
        private BoardLayout layout;
        private BoardView view;
        private Camera boardCamera;
        private Func<bool> isHeld;
        private Func<bool> isAiming;

        /// <summary>
        /// Raised after a move from a drag has been applied, with the state it
        /// was applied to, the move, and the push direction when the move was a
        /// push in place (null for a move that arrived). The session's state is
        /// already the new one.
        /// </summary>
        public event Action<BoardState, Move, Direction?> MoveApplied;

        /// <summary>Raised when the player presses <b>R</b>. Any drag in progress has been cancelled.</summary>
        public event Action RestartRequested;

        /// <summary>Raised when a block is grabbed: a drag has begun and the view lifts it (Module 25).</summary>
        public event Action DragStarted;

        /// <summary>
        /// Raised when a drag ends with no move applied, the block back where
        /// it started: a release that makes no move, a move the session
        /// rejected, and <see cref="CancelDrag"/>. A drag that ends in a move
        /// raises <see cref="MoveApplied"/> instead; whether that block
        /// stayed on the board is for the listener to read from the move's
        /// changes.
        /// </summary>
        public event Action DragDropped;

        /// <summary>
        /// Raised, with the grid cell under the pointer, when the board is
        /// pressed while a joker is selected (D67) — in place of starting a
        /// drag. The cell may lie outside the grid. Raised under the same
        /// conditions a drag would start: the view not busy, the press not on
        /// the UI, the level being played and not held.
        /// </summary>
        public event Action<Coord> BoardTapped;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// Raised when a development level key (<see cref="DevKeys"/>) goes
        /// down, with <see cref="DevKeys.NextStep"/> or
        /// <see cref="DevKeys.PreviousStep"/> — at any moment a level is
        /// bound, a card or a result included. Editor and development builds
        /// only (Module 21).
        /// </summary>
        public event Action<int> DevLevelStepRequested;
#endif

        /// <summary>
        /// Binds the controller to one level, replacing any earlier binding.
        /// Until this is called, and after <see cref="Unbind"/>, it ignores
        /// input.
        /// </summary>
        /// <param name="isHeld">
        /// Asked every frame: while it answers true — an introduction card or
        /// the confirmation is open (Modules 19, 32) — neither <b>R</b> nor the
        /// pointer is read. The caller must not start holding during a drag;
        /// it cancels any drag first.
        /// </param>
        /// <param name="isAiming">
        /// Asked on every press of the board: while it answers true — a Rocket
        /// or a Broom is selected (D67) — the press raises
        /// <see cref="BoardTapped"/> and never starts a drag. A drag already in
        /// progress is not affected.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="isHeld"/> or <paramref name="isAiming"/> is null.</exception>
        public void Initialize(
            LevelRun run, DragController drag, BoardLayout layout, BoardView view, Camera boardCamera, Func<bool> isHeld,
            Func<bool> isAiming)
        {
            this.isHeld = isHeld ?? throw new ArgumentNullException(nameof(isHeld));
            this.isAiming = isAiming ?? throw new ArgumentNullException(nameof(isAiming));
            this.run = run;
            this.drag = drag;
            this.layout = layout;
            this.view = view;
            this.boardCamera = boardCamera;
        }

        /// <summary>
        /// Lets go of the level this controller was bound to, cancelling any
        /// drag in progress first: from here until the next
        /// <see cref="Initialize"/> no input is read at all — no pointer, no
        /// <b>R</b>, no development key — because there is no board to act on
        /// (the menu, Module 23). Does nothing when nothing is bound, so it is
        /// safe to call more than once.
        /// </summary>
        public void Unbind()
        {
            CancelDrag();
            run = null;
            drag = null;
            layout = null;
            view = null;
            boardCamera = null;
            isHeld = null;
            isAiming = null;
        }

        /// <summary>
        /// Abandons any drag in progress and shows its block back at its origin.
        /// Does nothing when no drag is in progress. A view that has already
        /// been destroyed is left alone: <see cref="OnDisable"/> runs this
        /// while the scene is torn down, when the view's objects may be gone
        /// before this component is disabled.
        /// </summary>
        public void CancelDrag()
        {
            if (drag == null || !drag.IsDragging)
            {
                return;
            }

            var blockIndex = drag.BlockIndex;
            drag.Cancel();
            if (view != null)
            {
                view.Snap(blockIndex, run.Session.State.Origins[blockIndex]);
            }

            DragDropped?.Invoke();
        }

        private void OnDisable()
        {
            CancelDrag();
        }

        private void Update()
        {
            if (run == null)
            {
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Before the hold and the outcome checks below: the level keys
            // work during a card and after a result too.
            if (DevKeys.TryReadLevelStep(Keyboard.current, out var levelStep))
            {
                DevLevelStepRequested?.Invoke(levelStep);
                return;
            }
#endif

            if (isHeld())
            {
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                CancelDrag();
                RestartRequested?.Invoke();
                return;
            }

            if (run.Outcome != LevelOutcome.None)
            {
                return;
            }

            var pointer = drag.IsDragging ? dragPointer : Pointer.current;
            var steps = DragInput.Decide(Read(pointer), drag.IsDragging);
            if ((steps & DragSteps.Cancel) != 0)
            {
                CancelDrag();
            }

            if ((steps & ~DragSteps.Cancel) == 0)
            {
                return;
            }

            var screen = pointer.position.ReadValue();
            var grid = ScreenToGrid(screen);

            if ((steps & DragSteps.Begin) != 0 && !view.IsBusy && !IsOverUi(screen))
            {
                if (isAiming())
                {
                    // A selected joker takes the press (D67): no drag starts.
                    BoardTapped?.Invoke(BoardLayout.CellOf(grid));
                }
                else
                {
                    // Read only while a drag is open, so it may be set before
                    // one begins.
                    dragPointer = pointer;
                    Begin(grid);
                }
            }

            if (!drag.IsDragging)
            {
                return;
            }

            if ((steps & DragSteps.Release) != 0)
            {
                Release(grid);
            }
            else
            {
                Follow(grid, Time.unscaledDeltaTime);
            }
        }

        /// <summary>
        /// Starts a drag of the block under <paramref name="grid"/>, if there
        /// is one that can move, and lifts it. When the view throws, no drag
        /// is open afterwards and <see cref="DragStarted"/> is not raised.
        /// </summary>
        internal void Begin(Vector2 grid)
        {
            if (!drag.TryBegin(run.Session.Context, run.Session.State, grid))
            {
                return;
            }

            try
            {
                view.BeginDrag(drag.BlockIndex);
            }
            catch (Exception exception)
            {
                AbandonDrag(exception);
                return;
            }

            DragStarted?.Invoke();
        }

        /// <summary>
        /// Moves the open drag on by one frame toward <paramref name="grid"/>
        /// and shows it. When that throws, the drag ends with no move, once,
        /// instead of throwing again on every frame the pointer stays down.
        /// </summary>
        internal void Follow(Vector2 grid, float deltaSeconds)
        {
            try
            {
                view.ShowDragged(drag.Update(grid, deltaSeconds), drag.Pull);
            }
            catch (Exception exception)
            {
                AbandonDrag(exception);
                DragDropped?.Invoke();
            }
        }

        /// <summary>
        /// Ends a drag that could not be shown. The board is drawn afresh
        /// rather than the block snapped back (<see cref="CancelDrag"/>),
        /// because the exception may have left the block half changed. No
        /// move was applied, so the state the view draws is still the
        /// session's.
        /// </summary>
        private void AbandonDrag(Exception exception)
        {
            var blockIndex = drag.BlockIndex;
            drag.Cancel();
            Debug.LogError(
                $"Level {run.Session.Context.LevelId}: the drag of block {blockIndex} could not be shown. " +
                $"The drag is cancelled and the board drawn afresh. {exception}",
                this);
            view.DrawAfresh();
        }

        /// <summary>What <paramref name="pointer"/> did this frame; missing when it is null or no longer connected.</summary>
        private static PointerReading Read(Pointer pointer)
        {
            if (pointer == null || !pointer.added)
            {
                return PointerReading.Missing;
            }

            var press = pointer.press;
            return new PointerReading(
                press.wasPressedThisFrame, press.wasReleasedThisFrame, press.isPressed, IsTouchCancelled(pointer));
        }

        /// <summary>
        /// Whether the system took <paramref name="pointer"/>'s touch away. It
        /// arrives as a release, so only the touch's phase tells the two
        /// apart. With a second finger down the primary touch does not carry
        /// the cancel; the first finger's own record does.
        /// </summary>
        private static bool IsTouchCancelled(Pointer pointer)
        {
            if (!(pointer is Touchscreen touchscreen))
            {
                return false;
            }

            var primary = touchscreen.primaryTouch;
            if (primary.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                return true;
            }

            var touchId = primary.touchId.ReadValue();
            var touches = touchscreen.touches;
            for (var i = 0; touchId != NoTouchId && i < touches.Count; i++)
            {
                if (touches[i].touchId.ReadValue() == touchId
                    && touches[i].phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    return true;
                }
            }

            return false;
        }

        private void Release(Vector2 grid)
        {
            var session = run.Session;
            var before = session.State;
            var blockIndex = drag.BlockIndex;
            var move = drag.End(grid, out var push);

            // Settle before applying: the presentation the move starts waits
            // for the settle to finish. No move settles the block back at its
            // start.
            view.Settle(move.HasValue ? move.Value.TargetOrigin : before.Origins[blockIndex]);

            if (!move.HasValue)
            {
                DragDropped?.Invoke();
                return;
            }

            if (session.TryApply(move.Value))
            {
                MoveApplied?.Invoke(before, move.Value, push);
                return;
            }

            Debug.LogError(
                $"Level {session.Context.LevelId}: the resolver rejected {move.Value}, which the drag produced as legal. " +
                "The block is shown back at its origin.",
                this);
            view.Snap(blockIndex, session.State.Origins[blockIndex]);
            DragDropped?.Invoke();
        }

        /// <summary>
        /// True when a raycast target of the UI — a HUD element, the result
        /// panel's backdrop or buttons — lies under <paramref name="screen"/>.
        /// </summary>
        private bool IsOverUi(Vector2 screen)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            if (uiPointerSystem != eventSystem)
            {
                uiPointer = new PointerEventData(eventSystem);
                uiPointerSystem = eventSystem;
            }

            uiPointer.position = screen;
            uiHits.Clear();
            eventSystem.RaycastAll(uiPointer, uiHits);
            var isOverUi = uiHits.Count > 0;
            uiHits.Clear();
            return isOverUi;
        }

        /// <summary>
        /// The fractional grid position under a screen point. The board is
        /// centred on the view's transform, so the world point is taken
        /// relative to it.
        /// </summary>
        private Vector2 ScreenToGrid(Vector2 screen)
        {
            var world = boardCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
            var local = (Vector2)(world - view.transform.position);
            return layout.WorldToGrid(local);
        }
    }
}
