using System;
using System.Text.RegularExpressions;
using GateRush.Core;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers what an exception while a block is dragged or a move is shown
    /// leaves behind (Module 53), in <see cref="InputController"/> and
    /// <see cref="BoardView"/> together: one logged error, no open drag, a
    /// board that is not busy and shows the session's state, and a next drag
    /// that works.
    /// </summary>
    /// <remarks>
    /// Tweens do not run in Edit Mode, so the presentation is started with no
    /// settle to wait for. The board is drawn with the project's Runtime
    /// Config, so these need Generate Art and Rebuild All UI to have run.
    /// </remarks>
    public class BoardRecoveryTests
    {
        private const int Dragged = 0;
        private const float BudgetSeconds = 60f;
        private const float FrameSeconds = 0.02f;
        private const string Thrown = "thrown by the test";

        private static readonly Vector2 OnTheBlock = new Vector2(1.5f, 1.5f);
        private static readonly Vector2 BesideIt = new Vector2(2.5f, 1.5f);

        private GameObject viewObject;
        private GameObject inputObject;
        private BoardView view;
        private InputController input;
        private DragController drag;
        private LevelContext ctx;
        private LevelRun run;
        private int started;
        private int dropped;

        [SetUp]
        public void SetUp()
        {
            started = 0;
            dropped = 0;
            ctx = Fixture.Ctx(
                4, 4,
                blocks: new[] { Fixture.Block(1, new Coord(1, 1)), Fixture.Block(2, new Coord(3, 3)) });
            run = new LevelRun(new LevelSession(ctx), new Countdown(BudgetSeconds));

            var config = ProjectConfig();
            var machine = config.CreateGeneratorMachine();
            var layout = new BoardLayout(ctx.Width, ctx.Height, config.CellSize, config.FrameThicknessCells, machine.Reach(ctx));
            viewObject = new GameObject("Board view under test");
            view = viewObject.AddComponent<BoardView>();
            view.Initialize(config, ctx, layout, new VisibilityLayer(ctx), machine, config.ThemeConfig.ForLevel(null));
            view.Rebuild(run.Session.State);

            drag = new DragController(config.CreateDragSettings());
            inputObject = new GameObject("Input under test");
            input = inputObject.AddComponent<InputController>();
            input.Initialize(run, drag, layout, view, null, () => false, () => false);
            input.DragStarted += () => started++;
            input.DragDropped += () => dropped++;
        }

        [TearDown]
        public void TearDown()
        {
            view.Clear();
            UnityEngine.Object.DestroyImmediate(inputObject);
            UnityEngine.Object.DestroyImmediate(viewObject);
        }

        [Test]
        public void Follow_ShowingThrows_CancelsTheDragOnceAndTheBlockCanBeGrabbedAgain()
        {
            input.Begin(OnTheBlock);
            Assert.IsTrue(drag.IsDragging, "the drag is open");
            BreakTheBlock();
            LogAssert.Expect(LogType.Error, new Regex($"block {Dragged} could not be shown"));

            input.Follow(BesideIt, FrameSeconds);

            Assert.IsFalse(drag.IsDragging, "no next frame throws again");
            Assert.AreEqual(1, dropped);
            AssertFreeAndDrawn();
            input.Begin(OnTheBlock);
            input.Follow(BesideIt, FrameSeconds);
            Assert.IsTrue(drag.IsDragging, "the next drag is shown");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Begin_LiftingThrows_LeavesNoDragOpenAndReportsNoneStarted()
        {
            BreakTheBlock();
            LogAssert.Expect(LogType.Error, new Regex($"block {Dragged} could not be shown"));

            input.Begin(OnTheBlock);

            Assert.IsFalse(drag.IsDragging);
            Assert.AreEqual(0, started);
            AssertFreeAndDrawn();
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Present_AStageThrows_ShowsTheNewStateReportsItDoneAndFreesTheBoard(bool isLeaveStage)
        {
            if (isLeaveStage)
            {
                view.LeaveStarted += _ => throw new InvalidOperationException(Thrown);
            }
            else
            {
                view.ArriveStarted += _ => throw new InvalidOperationException(Thrown);
            }

            var before = BlockDrawn().localPosition;
            Assert.IsTrue(run.Session.TryApply(new Move(Dragged, new Coord(2, 1))), "the slide is legal");
            var done = 0;
            LogAssert.Expect(LogType.Exception, new Regex(Thrown));

            view.Present(run.Session.State, MoveChanges.None, 1, () => done++);

            Assert.AreEqual(1, done, "a win's panel would still come");
            AssertFreeAndDrawn();
            Assert.Greater(BlockDrawn().localPosition.x, before.x, "drawn where the session has it");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Present_OnlyItsCallbackThrows_LogsItWithoutDrawingAgain()
        {
            LogAssert.Expect(LogType.Exception, new Regex(Thrown));
            Transform drawnBeforeTheCallback = null;

            view.Present(run.Session.State, MoveChanges.None, 1, () =>
            {
                drawnBeforeTheCallback = BlockDrawn();
                throw new InvalidOperationException(Thrown);
            });

            Assert.AreSame(drawnBeforeTheCallback, BlockDrawn());
            AssertFreeAndDrawn();
        }

        // A block whose object is gone cannot be lifted or moved, as one that
        // lost a part of its drawing could not.
        private void BreakTheBlock() => UnityEngine.Object.DestroyImmediate(BlockDrawn().gameObject);

        private Transform BlockDrawn() => view.transform.Find("Board").Find($"Block {Dragged}");

        private void AssertFreeAndDrawn()
        {
            Assert.IsFalse(view.IsBusy, "a grab is not refused");
            Assert.IsNotNull(BlockDrawn(), "the block is drawn");
        }

        private static RuntimeConfig ProjectConfig()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(RuntimeConfig)}");
            Assert.AreEqual(1, guids.Length, "the project has one Runtime Config");
            return AssetDatabase.LoadAssetAtPath<RuntimeConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
