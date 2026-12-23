using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GateRush.Core;
using GateRush.Meta;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 51's approach on a real board: the clears play as the
    /// joker hits them, in the Broom's case by column; the countdown is held
    /// until the last hit and the board until the arrive stage ends; and
    /// whatever interrupts it — an exception, a rebuild, a disable — frees
    /// both, shows the new state and gives every piece back.
    /// </summary>
    /// <remarks>
    /// Tweens do not run in Edit Mode, so the tests move the approach on by
    /// its own step. The board is drawn with the project's Runtime Config, so
    /// these need Generate Art to have run.
    /// </remarks>
    public class BoardViewApproachTests
    {
        private const int RightRed = 0;
        private const int LeftRed = 1;
        private const int UpperLeftRed = 2;
        private const int Blue = 3;
        private const int LayeredRed = 1;

        // Past the end of every effect, as a frame after a long pause is.
        private const float LongAfter = 100f;

        private static readonly Vector2 ButtonPoint = new Vector2(0f, -5f);

        private readonly List<string> played = new List<string>();
        private GameObject viewObject;
        private BoardView view;
        private RuntimeConfig config;
        private LevelContext ctx;
        private BoardState start;
        private int doneCalls;

        [TearDown]
        public void TearDown()
        {
            if (view != null)
            {
                view.Clear();
            }

            if (viewObject != null)
            {
                UnityEngine.Object.DestroyImmediate(viewObject);
            }
        }

        [Test]
        public void Present_Rocket_KeepsTheOldDrawingTheTimeAndTheBoardUntilItsClear()
        {
            Draw(RedBoard());
            var hit = config.RocketFlightSeconds + config.RocketClearLeadSeconds;

            PresentRocket(RightRed);
            Assert.IsTrue(view.IsBusy && view.IsHoldingTime, "held from the first moment");
            view.StepApproach(config.RocketFlightSeconds * 0.99f);
            Assert.IsNotNull(DrawnBlock(RightRed), "the block stands while the Rocket flies");
            CollectionAssert.AreEqual(new[] { "start Rocket" }, played);

            view.StepApproach(hit);

            CollectionAssert.AreEqual(new[] { "start Rocket", "impact", $"hit {RightRed}" }, played);
            Assert.IsNull(DrawnBlock(RightRed));
            Assert.IsNotNull(DrawnBlock(Blue));
            Assert.IsFalse(view.IsHoldingTime);
            Assert.IsFalse(view.IsBusy, "nothing arrives, so the board is free at once");
            Assert.AreEqual(0, doneCalls, "a win's panel still waits for the block to break apart");
        }

        [Test]
        public void Present_RocketWithoutAButton_ImpactsAtOnce()
        {
            Draw(RedBoard());
            var after = Rocket(RightRed);

            Present(after, JokerApproach.Rocket(start.Origins[RightRed], null));

            CollectionAssert.AreEqual(new[] { "start Rocket", "impact" }, played);
            view.StepApproach(LongAfter);
            Assert.IsFalse(view.IsBusy || view.IsHoldingTime);
        }

        [Test]
        public void Present_Broom_HitsByColumnAndInBlockOrderWithinOne()
        {
            Draw(RedBoard());

            Present(Sweep(BlockColor.Red), JokerApproach.Broom());
            view.StepApproach(config.BroomSweepSeconds * 0.5f);

            CollectionAssert.AreEqual(new[] { "start Broom", $"hit {LeftRed}", $"hit {UpperLeftRed}" }, played, "the left column by halfway");
            Assert.IsTrue(view.IsHoldingTime, "the right one is still to come");

            view.StepApproach(LongAfter);

            Assert.AreEqual($"hit {RightRed}", played.Last());
            Assert.IsFalse(view.IsHoldingTime);
        }

        [Test]
        public void StepApproach_OverEveryHitAtOnce_PlaysEachOnceInOrder()
        {
            Draw(RedBoard());
            Present(Sweep(BlockColor.Red), JokerApproach.Broom());

            view.StepApproach(LongAfter);
            view.StepApproach(LongAfter);

            CollectionAssert.AreEqual(
                new[] { "start Broom", $"hit {LeftRed}", $"hit {UpperLeftRed}", $"hit {RightRed}" }, played);
        }

        [Test]
        public void Present_BroomPastItsLastHit_FreesTheBoardWhileItStillLeaves()
        {
            Draw(RedBoard());
            Present(Sweep(BlockColor.Red), JokerApproach.Broom());
            var lastColumn = new BroomSweep(
                ctx.Width, config.BroomMarginCells, config.BroomSweepSeconds, config.BroomStrokes, config.BroomStrokeHeightCells,
                config.BroomTiltDegrees).HitSeconds(ctx.Width - 0.5f);

            view.StepApproach(lastColumn);

            Assert.IsFalse(view.IsBusy || view.IsHoldingTime);
            Assert.IsTrue(IsDrawn(JokerKind.Broom), "the Broom is still leaving");
        }

        [Test]
        public void Present_LayeredBlockHit_FreesTheTimeAtTheHitAndTheBoardAfterThePeel()
        {
            Draw(new[]
            {
                Fixture.Block(1, new Coord(3, 0), colors: new[] { BlockColor.Blue }),
                Fixture.Block(2, new Coord(0, 0), colors: new[] { BlockColor.Red, BlockColor.Green })
            });

            PresentRocket(LayeredRed);
            view.StepApproach(LongAfter);

            Assert.AreEqual($"hit {LayeredRed}", played.Last());
            Assert.IsFalse(view.IsHoldingTime);
            Assert.IsTrue(view.IsBusy, "its peel is still playing");
        }

        [Test]
        public void StepApproach_RocketsImpact_ShakesTheBoardGroupOnlyAndLeavesItAtRest()
        {
            Draw(RedBoard());
            PresentRocket(RightRed);
            var board = view.transform.Find("Board");
            var furthest = 0f;

            const int steps = 40;
            for (var i = 1; i < steps; i++)
            {
                view.StepApproach(config.RocketFlightSeconds + config.RocketShakeSeconds * i / steps);
                furthest = Mathf.Max(furthest, board.localPosition.magnitude);
                Assert.AreEqual(Vector3.zero, view.transform.position, "input and the camera read the view, which stays");
            }

            view.StepApproach(LongAfter);

            Assert.Greater(furthest, 0f, "it shook");
            Assert.AreEqual(Vector3.zero, board.localPosition);
        }

        [TestCase(JokerKind.Rocket, "start")]
        [TestCase(JokerKind.Rocket, "impact")]
        [TestCase(JokerKind.Rocket, "hit")]
        [TestCase(JokerKind.Broom, "start")]
        [TestCase(JokerKind.Broom, "hit")]
        public void Present_SomethingThrowsDuringTheApproach_LogsItAndShowsTheNewStateAtOnce(JokerKind kind, string moment)
        {
            // Note 1 of the module's approval: a used joker may never hold the
            // board or the countdown for good.
            Draw(RedBoard());
            const string message = "thrown by the test";
            void Throw() => throw new InvalidOperationException(message);
            switch (moment)
            {
                case "start":
                    view.ApproachStarted += _ => Throw();
                    break;
                case "impact":
                    view.RocketImpacted += Throw;
                    break;
                default:
                    view.HitPlayed += (_, __) => Throw();
                    break;
            }

            LogAssert.Expect(LogType.Exception, new Regex(message));

            Present(kind);
            view.StepApproach(LongAfter);

            AssertFreeWithTheRedOnesGone(kind);
        }

        [TestCase(JokerKind.Rocket)]
        [TestCase(JokerKind.Broom)]
        public void StepApproach_PosingThrows_LogsItAndShowsTheNewStateAtOnce(JokerKind kind)
        {
            Draw(RedBoard());
            Present(kind);

            // A piece that lost its sprite cannot be sized, so posing it throws.
            Piece(kind).sprite = null;
            LogAssert.Expect(LogType.Exception, new Regex(nameof(NullReferenceException)));

            view.StepApproach(config.RocketFlightSeconds * 0.1f);

            AssertFreeWithTheRedOnesGone(kind);
        }

        [TestCase(JokerKind.Rocket)]
        [TestCase(JokerKind.Broom)]
        public void Rebuild_MidApproach_FreesEverythingAndPlaysNoHitLater(JokerKind kind)
        {
            Draw(RedBoard());
            Present(kind);
            view.StepApproach(config.RocketFlightSeconds * 0.1f);
            var before = played.Count;

            view.Rebuild(start);
            view.StepApproach(LongAfter);

            Assert.IsFalse(view.IsBusy || view.IsHoldingTime);
            Assert.AreEqual(before, played.Count, "a restart hears nothing of the joker");
            Assert.AreEqual(0, view.Pool.InUse, "every piece is back");
            Assert.IsNotNull(DrawnBlock(RightRed), "the restarted board");
        }

        [Test]
        public void Disable_MidApproach_ReleasesTheTimeAndEnablingShowsTheNewState()
        {
            Draw(RedBoard());
            PresentRocket(RightRed);
            view.StepApproach(config.RocketFlightSeconds * 0.5f);

            // Edit Mode calls neither on its own.
            Invoke("OnDisable");
            Assert.IsFalse(view.IsHoldingTime);
            Assert.AreEqual(0, view.Pool.InUse);
            Invoke("OnEnable");

            AssertFreeWithTheRedOnesGone(JokerKind.Rocket);
        }

        [Test]
        public void Present_AMove_HoldsNoTimeAndPlaysNoApproach()
        {
            Draw(RedBoard());
            var after = Rocket(RightRed);

            view.Present(after, MoveChanges.ForJoker(ctx, start, after), 1, () => doneCalls++);

            Assert.IsFalse(view.IsHoldingTime);
            Assert.IsEmpty(played);
        }

        // ----- The board -----

        /// <summary>Three reds, one in the right column first in slot order and two in the left, and a blue.</summary>
        private static BlockDefinition[] RedBoard() => new[]
        {
            Fixture.Block(1, new Coord(5, 1)),
            Fixture.Block(2, new Coord(0, 0)),
            Fixture.Block(3, new Coord(0, 2)),
            Fixture.Block(4, new Coord(3, 1), colors: new[] { BlockColor.Blue })
        };

        private void Draw(BlockDefinition[] blocks)
        {
            played.Clear();
            doneCalls = 0;
            ctx = Fixture.Ctx(6, 3, blocks: blocks);
            start = BoardState.CreateInitial(ctx);
            config = ProjectConfig();
            viewObject = new GameObject("Board view under test");
            view = viewObject.AddComponent<BoardView>();
            var machine = config.CreateGeneratorMachine();
            var layout = new BoardLayout(ctx.Width, ctx.Height, config.CellSize, config.FrameThicknessCells, machine.Reach(ctx));
            view.Initialize(config, ctx, layout, new VisibilityLayer(ctx), machine, config.ThemeConfig.ForLevel(null));
            view.Rebuild(start);
            view.ApproachStarted += kind => played.Add($"start {kind}");
            view.RocketImpacted += () => played.Add("impact");
            view.HitPlayed += (_, clear) => played.Add($"hit {clear.BlockIndex}");
        }

        private BoardState Rocket(int blockIndex)
        {
            var session = new LevelSession(ctx);
            Assert.IsTrue(session.TryRocket(blockIndex), "the Rocket clears it");
            return session.State;
        }

        private BoardState Sweep(BlockColor color)
        {
            var session = new LevelSession(ctx);
            Assert.IsTrue(session.TrySweep(color), "the Broom sweeps it");
            return session.State;
        }

        private void PresentRocket(int blockIndex) =>
            Present(Rocket(blockIndex), JokerApproach.Rocket(start.Origins[blockIndex], ButtonPoint));

        private void Present(JokerKind kind)
        {
            if (kind == JokerKind.Rocket)
            {
                PresentRocket(RightRed);
            }
            else
            {
                Present(Sweep(BlockColor.Red), JokerApproach.Broom());
            }
        }

        private void Present(BoardState after, JokerApproach approach) =>
            view.Present(after, MoveChanges.ForJoker(ctx, start, after), 1, approach, () => doneCalls++);

        private void AssertFreeWithTheRedOnesGone(JokerKind kind)
        {
            Assert.IsFalse(view.IsBusy, "the board is free");
            Assert.IsFalse(view.IsHoldingTime, "the countdown runs");
            Assert.AreEqual(1, doneCalls, "reported done once");
            Assert.IsNull(DrawnBlock(RightRed), "the new state is drawn");
            Assert.AreEqual(kind == JokerKind.Broom, DrawnBlock(LeftRed) == null, "the Broom took the others too");
            Assert.IsNotNull(DrawnBlock(Blue));
            Assert.AreEqual(Vector3.zero, view.transform.Find("Board").localPosition);
            Assert.AreEqual(0, view.Pool.InUse, "every piece is back");
        }

        private Transform DrawnBlock(int blockIndex) => view.transform.Find("Board").Find($"Block {blockIndex}");

        /// <summary>The renderer that draws the joker itself, by its icon.</summary>
        private SpriteRenderer Piece(JokerKind kind)
        {
            var icon = config.JokerIcons.IconOf(kind);
            return view.Pool.Root.GetComponentsInChildren<SpriteRenderer>(true).Single(piece => piece.sprite == icon && view.Pool.IsLent(piece));
        }

        private bool IsDrawn(JokerKind kind) => Piece(kind).enabled;

        private void Invoke(string message) =>
            typeof(BoardView).GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);

        private static RuntimeConfig ProjectConfig()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(RuntimeConfig)}");
            Assert.AreEqual(1, guids.Length, "the project has one Runtime Config");
            var found = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            Assert.IsNotNull(found.ThemeConfig, "the Runtime Config has a Theme Config: run Gate Rush → UI → Rebuild All UI");
            Assert.IsNotNull(found.FlameSprite, "the joker effects' sprites are linked: run Gate Rush → Art → Generate Art");
            return found;
        }
    }
}
