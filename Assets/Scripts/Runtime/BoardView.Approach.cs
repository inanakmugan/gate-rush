using System;
using System.Collections.Generic;
using DG.Tweening;
using GateRush.Core;
using GateRush.Meta;
using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// The approach (Module 51): the first stage of a joker's presentation,
    /// before the board shows its result. A Rocket flies from its button to
    /// the tapped cell and explodes there; a Broom sweeps once across the
    /// board. The joker's clears are played as they are hit, and the arrive
    /// stage follows the last of them.
    /// </summary>
    /// <remarks>
    /// <para><b>One clock.</b> Everything the approach draws, the flash, the
    /// ring and the shake included, is posed from one time
    /// (<see cref="StepApproach"/>), driven by one linear tween. A hit is
    /// played when that time reaches it, in order and once, however many
    /// frames were skipped; the tween's end plays whatever is left. The tween
    /// carries <see cref="debrisId"/>, so the redraw before the arrive stage
    /// leaves it running: a Broom goes on leaving over the new drawing.</para>
    /// <para><b>Two references.</b> <see cref="runningApproach"/> is what is
    /// being drawn; <see cref="presentingApproach"/> is the one whose
    /// presentation is not over. They part when the board is free again
    /// while a Broom still leaves.</para>
    /// <para><b>Never stuck.</b> Whatever ends a presentation goes through
    /// <see cref="ResetPresentation"/>, which drops the presenting approach
    /// and with it <see cref="IsHoldingTime"/>. An exception while the
    /// approach is set up, posed or hits a block is logged and the new state
    /// presented at once (<see cref="AbandonApproach"/>).</para>
    /// </remarks>
    public sealed partial class BoardView
    {
        private RunningApproach runningApproach;
        private RunningApproach presentingApproach;

        /// <summary>
        /// Raised when a joker's approach starts: the Rocket leaves its button
        /// or the Broom starts across the board.
        /// </summary>
        public event Action<JokerKind> ApproachStarted;

        /// <summary>Raised when a Rocket arrives, a moment before its clear.</summary>
        public event Action RocketImpacted;

        /// <summary>
        /// Raised when a joker hits a block, in the order they are hit, once
        /// its effect has started. Not raised for a hit that was never played:
        /// one a rebuild, a clear, a disable or an error skipped.
        /// </summary>
        public event Action<JokerKind, ClearedBlock> HitPlayed;

        /// <summary>
        /// True from <see cref="Present(BoardState, MoveChanges, int, JokerApproach, Action)"/>
        /// with an approach until its last hit: the level's countdown gets no
        /// time meanwhile. Read every frame rather than announced, so nothing
        /// that interrupts the effect can leave the countdown standing. Always
        /// false for a move.
        /// </summary>
        public bool IsHoldingTime => presentingApproach != null && !presentingApproach.HasHitsEnded;

        /// <summary>
        /// The point of this view's frame drawn at <paramref name="screenPoint"/>
        /// by <paramref name="boardCamera"/>: where a Rocket leaves from, given
        /// its button's centre. For an orthographic camera facing the board.
        /// </summary>
        public Vector2 ScreenToBoard(Camera boardCamera, Vector2 screenPoint) =>
            transform.InverseTransformPoint(boardCamera.ScreenToWorldPoint(screenPoint));

        /// <summary>The debris renderers, for tests to count what is lent.</summary>
        internal DebrisPool Pool => pool;

        /// <summary>
        /// Holds the joker effect being drawn at <paramref name="seconds"/>
        /// from its start: poses it there, plays every hit due by then, moves
        /// what those hits started on to the same moment, and pauses it all.
        /// For captures, where a wall clock would give another picture every
        /// time. Call it with rising times; what an earlier call's hits
        /// started stays where that call left it. Does nothing when no effect
        /// is drawn.
        /// </summary>
        public void HoldEffectAt(float seconds)
        {
            var approach = runningApproach;
            if (approach == null)
            {
                return;
            }

            approach.Tween?.Pause();
            var held = new HashSet<Tween>();
            HoldNewTweens(held, null);

            while (runningApproach == approach && approach.IsHitDue(seconds))
            {
                var hitAt = approach.Hits[approach.NextHit].Seconds;
                StepApproach(hitAt);
                HoldNewTweens(held, seconds - hitAt);
            }

            StepApproach(seconds);
            HoldNewTweens(held, 0f);
        }

        /// <summary>
        /// Pauses every tween of this view not yet in <paramref name="held"/>,
        /// moved on to <paramref name="elapsed"/> or, for null, left where it
        /// is. Moving one to its end may start others, which are held at
        /// their start.
        /// </summary>
        private void HoldNewTweens(HashSet<Tween> held, float? elapsed)
        {
            bool hasNew;
            do
            {
                hasNew = false;
                foreach (var id in new[] { this, debrisId })
                {
                    var tweens = DOTween.TweensById(id);
                    for (var i = 0; tweens != null && i < tweens.Count; i++)
                    {
                        if (!held.Add(tweens[i]))
                        {
                            continue;
                        }

                        hasNew = true;
                        tweens[i].Pause();
                        if (elapsed.HasValue)
                        {
                            tweens[i].Goto(elapsed.Value);
                        }
                    }
                }

                elapsed = elapsed.HasValue ? 0f : (float?)null;
            }
            while (hasNew);
        }

        /// <summary>
        /// Starts the presentation's stages, once the settle is over: a move's
        /// at its leave stage, a joker's at its approach.
        /// </summary>
        private void StartStages()
        {
            if (presentingApproach == null)
            {
                PlayStage(PlayLeave);
                return;
            }

            BeginApproach(presentingApproach);
        }

        /// <summary>
        /// Works out every hit's time and the shares of the joker's caps, once
        /// for the whole approach, borrows its pieces and starts its clock.
        /// </summary>
        private void BeginApproach(RunningApproach approach)
        {
            hasStagesStarted = true;
            runningApproach = approach;
            try
            {
                if (approach.Request.Kind == JokerKind.Rocket)
                {
                    PrepareRocket(approach);
                }
                else
                {
                    PrepareBroom(approach);
                }

                (approach.CubeShares, approach.SparkleShares) = BreakShares(presentedChanges.Clears, approach.CubeBurst);
                ApproachStarted?.Invoke(approach.Request.Kind);
                AdvanceApproach(approach, 0f);
                if (runningApproach != approach)
                {
                    return;
                }

                approach.Tween = DOVirtual.Float(0f, approach.Seconds, approach.Seconds, time => StepApproach(approach, time))
                    .SetEase(Ease.Linear)
                    .SetId(debrisId)
                    .OnComplete(() => CompleteApproach(approach));
            }
            catch (Exception exception)
            {
                AbandonApproach(approach, exception);
            }
        }

        private void PrepareRocket(RunningApproach approach)
        {
            var target = layout.CellCenter(approach.Request.TargetCell);
            var hasStart = approach.Request.Start.HasValue;
            var ease = config.RocketFlightEase;

            // With no button to leave from there is no flight and no trail:
            // the Rocket hits at once.
            approach.Flight = new JokerFlight(
                approach.Request.Start ?? target, target, config.RocketCurveHeight, hasStart ? config.RocketFlightSeconds : 0f,
                share => DOVirtual.EasedValue(0f, 1f, share, ease), config.RocketStartScale, config.RocketGrowSeconds,
                hasStart ? config.RocketPuffCount : 0, config.RocketPuffSeconds);
            approach.CubeBurst = rocketCubeBurst;
            approach.HoldSeconds = approach.Flight.Seconds + config.RocketClearLeadSeconds;
            approach.Seconds = approach.Flight.Seconds + Mathf.Max(
                config.RocketClearLeadSeconds, config.RocketFlashSeconds, config.RocketRingSeconds, config.RocketShakeSeconds,
                config.RocketPuffSeconds);

            var hits = new JokerHit[presentedChanges.Clears.Count];
            for (var i = 0; i < hits.Length; i++)
            {
                hits[i] = new JokerHit(i, approach.HoldSeconds);
            }

            approach.Hits = hits;

            // The Rocket first, so a crowded board cannot leave it out.
            var plain = config.SpriteMaterial;
            var added = MaterialOf(SpriteLook.Highlight);
            approach.Joker = BorrowHidden(config.JokerIcons.IconOf(JokerKind.Rocket), plain, Color.white, config.JokerOrder);
            approach.Flash = BorrowHidden(config.PuffSprite, added, config.RocketFlashColor, config.JokerOrder);
            approach.Ring = BorrowHidden(config.ImpactRingSprite, plain, config.RocketRingColor, config.JokerTrailOrder);
            approach.Flame = BorrowHidden(config.FlameSprite, plain, config.RocketFlameColor, config.JokerTrailOrder);
            approach.Puffs = new SpriteRenderer[approach.Flight.PuffCount];
            for (var i = 0; i < approach.Puffs.Length; i++)
            {
                approach.Puffs[i] = BorrowHidden(config.PuffSprite, plain, config.RocketPuffColor, config.JokerTrailOrder);
            }
        }

        private void PrepareBroom(RunningApproach approach)
        {
            approach.Sweep = new BroomSweep(
                ctx.Width, config.BroomMarginCells, config.BroomSweepSeconds, config.BroomStrokes, config.BroomStrokeHeightCells,
                config.BroomTiltDegrees);
            approach.CubeBurst = breakCubeBurst;
            approach.Seconds = approach.Sweep.Seconds;

            var clears = presentedChanges.Clears;
            var hits = new JokerHit[clears.Count];
            for (var i = 0; i < hits.Length; i++)
            {
                var blockIndex = clears[i].BlockIndex;
                var center = leftState.Origins[blockIndex].X + FootprintCenterCells(ctx.SpecAt(blockIndex).Cells).x;
                hits[i] = new JokerHit(i, approach.Sweep.HitSeconds(center));
            }

            // Same column, same time: then in the clears' own order, so every
            // run plays them alike.
            Array.Sort(hits, (a, b) => a.Seconds != b.Seconds ? a.Seconds.CompareTo(b.Seconds) : a.ClearIndex.CompareTo(b.ClearIndex));
            approach.Hits = hits;
            approach.HoldSeconds = hits.Length > 0 ? hits[hits.Length - 1].Seconds : approach.Seconds;

            approach.Joker = BorrowHidden(
                config.JokerIcons.IconOf(JokerKind.Broom), config.SpriteMaterial, Color.white, config.JokerOrder);
            approach.Band = BorrowHidden(
                config.SweepBandSprite, MaterialOf(SpriteLook.Highlight), config.BroomBandColor, config.JokerTrailOrder);
        }

        /// <summary>A pooled renderer kept out of sight until it is posed; null when the pool has none free, which leaves the piece out.</summary>
        private SpriteRenderer BorrowHidden(Sprite sprite, Material material, Color color, int order)
        {
            var renderer = pool?.Borrow(sprite, material, color, order);
            if (renderer != null)
            {
                renderer.enabled = false;
            }

            return renderer;
        }

        /// <summary>
        /// Shows the running approach at <paramref name="time"/> seconds from
        /// its start and plays the hits that have come due. Called by its
        /// tween; by tests and captures directly. Does nothing when none runs.
        /// </summary>
        internal void StepApproach(float time)
        {
            if (runningApproach != null)
            {
                StepApproach(runningApproach, time);
            }
        }

        private void StepApproach(RunningApproach approach, float time)
        {
            // A tween's late call: the approach it drove has been ended.
            if (runningApproach != approach)
            {
                return;
            }

            try
            {
                AdvanceApproach(approach, time);
            }
            catch (Exception exception)
            {
                AbandonApproach(approach, exception);
            }
        }

        private void CompleteApproach(RunningApproach approach)
        {
            StepApproach(approach, approach.Seconds);
            if (runningApproach == approach)
            {
                EndApproach();
            }
        }

        /// <summary>
        /// A listener of the events raised here may rebuild or clear the
        /// board, which ends this approach; each call out is followed by a
        /// check, so nothing of an ended one plays on.
        /// </summary>
        private void AdvanceApproach(RunningApproach approach, float time)
        {
            if (approach.Flight != null)
            {
                PoseRocket(approach, time);
                if (!approach.HasImpacted && time >= approach.Flight.Seconds)
                {
                    approach.HasImpacted = true;
                    RocketImpacted?.Invoke();
                }
            }
            else
            {
                PoseBroom(approach, time);
            }

            while (runningApproach == approach && approach.IsHitDue(time))
            {
                PlayHit(approach, approach.Hits[approach.NextHit++]);
            }

            if (runningApproach == approach && !approach.HasHitsEnded
                && approach.NextHit == approach.Hits.Length && time >= approach.HoldSeconds)
            {
                approach.HasHitsEnded = true;
                ArriveAfterHits(approach);
            }
        }

        /// <summary>One hit: the clear's own effect, as a move's leave stage plays it, then the event.</summary>
        private void PlayHit(RunningApproach approach, JokerHit hit)
        {
            var clear = presentedChanges.Clears[hit.ClearIndex];
            Sequence peel = null;
            PlayClear(clear, approach.CubeShares[hit.ClearIndex], approach.SparkleShares[hit.ClearIndex], approach.CubeBurst, ref peel);
            if (peel != null)
            {
                approach.RunningPeels++;
                peel.OnComplete(() => OnHitPeelEnded(approach));
            }

            HitPlayed?.Invoke(approach.Request.Kind, clear);
        }

        private void OnHitPeelEnded(RunningApproach approach)
        {
            approach.RunningPeels--;
            try
            {
                ArriveAfterHits(approach);
            }
            catch (Exception exception)
            {
                AbandonApproach(approach, exception);
            }
        }

        /// <summary>
        /// Starts the arrive stage, once: when the last hit has been played
        /// and the last peel has ended, whichever comes second.
        /// </summary>
        private void ArriveAfterHits(RunningApproach approach)
        {
            if (presentingApproach == approach && approach.HasHitsEnded && approach.RunningPeels == 0)
            {
                PlayArrive();
            }
        }

        /// <summary>
        /// Something threw during the approach. The joker is spent and the
        /// session has moved on, so the board may neither stay busy nor hold
        /// the countdown: the error is logged, the approach ended, and the new
        /// state presented at once. A Broom only leaving is just taken away.
        /// </summary>
        private void AbandonApproach(RunningApproach approach, Exception exception)
        {
            Debug.LogException(exception, this);
            if (presentingApproach == approach)
            {
                FinishPresentationAtOnce();
            }
            else if (runningApproach == approach)
            {
                EndApproach();
            }
        }

        /// <summary>
        /// Ends whatever approach is drawn: its clock is stopped, its hits
        /// left are forgotten, its pieces go back to the pool and the board's
        /// drawing is at rest. Safe when none runs, and more than once.
        /// </summary>
        private void EndApproach()
        {
            var approach = runningApproach;
            runningApproach = null;
            RestBoard();
            if (approach == null)
            {
                return;
            }

            approach.Tween?.Kill();
            approach.Tween = null;
            if (pool == null)
            {
                return;
            }

            pool.Return(approach.Joker);
            pool.Return(approach.Flame);
            pool.Return(approach.Flash);
            pool.Return(approach.Ring);
            pool.Return(approach.Band);
            for (var i = 0; approach.Puffs != null && i < approach.Puffs.Length; i++)
            {
                pool.Return(approach.Puffs[i]);
            }
        }

        private void RestBoard()
        {
            if (board != null)
            {
                board.localPosition = Vector3.zero;
            }
        }

        /// <summary>
        /// The Rocket, its flame and its puffs on the way, and after the
        /// arrival the flash, the ring and the shake. The shake moves the
        /// <c>Board</c> group alone, never this view, which input and the
        /// camera read; the last pose leaves it exactly at rest.
        /// </summary>
        private void PoseRocket(RunningApproach approach, float time)
        {
            var flight = approach.Flight;
            var isFlying = time < flight.Seconds;
            var angle = flight.AngleAt(time);
            var radians = angle * Mathf.Deg2Rad;
            var ahead = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            var position = flight.PositionAt(time);
            var scale = flight.ScaleAt(time);

            if (Show(approach.Joker, isFlying))
            {
                PosePiece(
                    approach.Joker.transform, position, angle - config.RocketIconAngleDegrees,
                    UniformScale(approach.Joker, config.RocketSizeCells * scale));
            }

            if (Show(approach.Flame, isFlying))
            {
                // Painted with its head up, toward the Rocket.
                PosePiece(
                    approach.Flame.transform, position - ahead * CellsToWorld(config.RocketFlameOffsetCells * scale),
                    angle - PaintedUpDegrees, UniformScale(approach.Flame, config.RocketFlameCells * scale));
            }

            for (var i = 0; i < approach.Puffs.Length; i++)
            {
                var age = flight.PuffAge(i, time);
                if (Show(approach.Puffs[i], age >= 0f && age < 1f))
                {
                    var cells = Mathf.Lerp(config.RocketPuffCells.x, config.RocketPuffCells.y, age);
                    PosePiece(approach.Puffs[i].transform, flight.PuffPosition(i), 0f, UniformScale(approach.Puffs[i], cells));
                    approach.Puffs[i].color = WithOpacity(config.RocketPuffColor, 1f - age);
                }
            }

            var since = time - flight.Seconds;
            var target = flight.PositionAt(flight.Seconds);
            if (Show(approach.Flash, since >= 0f && since < config.RocketFlashSeconds))
            {
                PosePiece(approach.Flash.transform, target, 0f, UniformScale(approach.Flash, config.RocketFlashCells));
                approach.Flash.color = WithOpacity(config.RocketFlashColor, 1f - since / config.RocketFlashSeconds);
            }

            if (Show(approach.Ring, since >= 0f && since < config.RocketRingSeconds))
            {
                var share = since / config.RocketRingSeconds;
                var opened = DOVirtual.EasedValue(config.RocketRingCells.x, config.RocketRingCells.y, share, config.RocketRingEase);
                PosePiece(approach.Ring.transform, target, 0f, UniformScale(approach.Ring, opened));
                approach.Ring.color = WithOpacity(config.RocketRingColor, 1f - share);
            }

            if (board != null && !approach.IsShakeStopped)
            {
                board.localPosition = JokerFlight.ShakeAt(
                    since, config.RocketShakeSeconds, config.RocketShakeSwings, ahead * CellsToWorld(config.RocketShakeCells));
            }
        }

        /// <summary>The Broom and its light band, both centred on the line that hits, the band as high as the board.</summary>
        private void PoseBroom(RunningApproach approach, float time)
        {
            var sweep = approach.Sweep;
            var x = sweep.XAt(time);
            var middle = ctx.Height * 0.5f;
            var opacity = sweep.OpacityAt(time);

            if (Show(approach.Joker, opacity > 0f))
            {
                PosePiece(
                    approach.Joker.transform, GridToLocal(new Vector2(x, middle + sweep.LiftAt(time))), sweep.TiltAt(time),
                    UniformScale(approach.Joker, config.BroomSizeCells));
                approach.Joker.color = WithOpacity(Color.white, opacity);
            }

            if (Show(approach.Band, opacity > 0f))
            {
                var bounds = approach.Band.sprite.bounds.size;
                PosePiece(
                    approach.Band.transform, GridToLocal(new Vector2(x, middle)), 0f,
                    new Vector3(CellsToWorld(config.BroomBandCells) / bounds.x, CellsToWorld(ctx.Height) / bounds.y, 1f));
                approach.Band.color = WithOpacity(config.BroomBandColor, opacity);
            }
        }

        // The angle of a sprite painted pointing up. Not a tunable.
        private const float PaintedUpDegrees = 90f;

        /// <summary>Shows or hides a piece; false for one not shown or never lent, which needs no pose.</summary>
        private static bool Show(SpriteRenderer piece, bool isShown)
        {
            if (piece == null)
            {
                return false;
            }

            piece.enabled = isShown;
            return isShown;
        }

        /// <summary>The scale at which <paramref name="piece"/>'s longer side is <paramref name="cells"/> cells.</summary>
        private Vector3 UniformScale(SpriteRenderer piece, float cells)
        {
            var bounds = piece.sprite.bounds.size;
            var scale = CellsToWorld(cells) / Mathf.Max(bounds.x, bounds.y);
            return new Vector3(scale, scale, 1f);
        }

        /// <summary>One clear of the joker's, by its index in the changes, and when it is hit.</summary>
        private readonly struct JokerHit
        {
            public JokerHit(int clearIndex, float seconds)
            {
                ClearIndex = clearIndex;
                Seconds = seconds;
            }

            public int ClearIndex { get; }

            public float Seconds { get; }
        }

        /// <summary>An approach from Present until its last piece is gone.</summary>
        private sealed class RunningApproach
        {
            public RunningApproach(JokerApproach request)
            {
                Request = request;
            }

            public JokerApproach Request { get; }

            /// <summary>The Rocket's way; null for a Broom.</summary>
            public JokerFlight Flight { get; set; }

            /// <summary>The Broom's way; null for a Rocket.</summary>
            public BroomSweep Sweep { get; set; }

            /// <summary>From the start until everything it draws is gone.</summary>
            public float Seconds { get; set; }

            /// <summary>When the hits are over: the last one's time, or with none to play the impact's or the sweep's end.</summary>
            public float HoldSeconds { get; set; }

            /// <summary>Every hit in the order it is played.</summary>
            public JokerHit[] Hits { get; set; }

            public int NextHit { get; set; }

            public bool HasImpacted { get; set; }

            public bool HasHitsEnded { get; set; }

            public int RunningPeels { get; set; }

            public bool IsShakeStopped { get; set; }

            public BurstSettings CubeBurst { get; set; }

            public int[] CubeShares { get; set; }

            public int[] SparkleShares { get; set; }

            public Tween Tween { get; set; }

            public SpriteRenderer Joker { get; set; }

            public SpriteRenderer Flame { get; set; }

            public SpriteRenderer Flash { get; set; }

            public SpriteRenderer Ring { get; set; }

            public SpriteRenderer Band { get; set; }

            public SpriteRenderer[] Puffs { get; set; }

            public bool IsHitDue(float time) => NextHit < Hits.Length && Hits[NextHit].Seconds <= time;
        }
    }
}
