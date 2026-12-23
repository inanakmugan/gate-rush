using System.Collections.Generic;
using System.Linq;
using GateRush.Core;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="BoardView"/>'s layout rules shared with its recipes
    /// and effects (Module 46, pass 2): a machine's screen splits along its
    /// longer side into the next block's area and the count's, and an
    /// elevator's two doors stand side by side in the recess inside its rim.
    /// Pass 3: a move's redraw keeps the floor and the frame as the same
    /// objects and redraws the blocks, their marks and the gates, leaving
    /// Board's children in a fresh drawing's order; a restart and another
    /// level draw the floor and the frame afresh. Module 50: the tray reaches
    /// the margin past the grid with its pad and lip, in the theme's own
    /// sprite; one slot per gate, larger by the outset, in the theme's deep;
    /// floor tiles the cell less the gap; tray, slots and floor sort in
    /// drawing order; no ring is drawn, and a wall takes the theme's body.
    /// These draw a real board with the project's Runtime Config, so they
    /// need Generate Art and Rebuild All UI to have run.
    /// </summary>
    public class BoardViewTests
    {
        private const float Tolerance = 1e-5f;

        [Test]
        public void SplitScreen_Wide_PutsTheCountAtTheRightAndShrinksTheBlocksPartAboutItsCentre()
        {
            var screen = new Rect(0f, 0f, 2f, 0.5f);

            var (block, count) = BoardView.SplitScreen(screen, 0.25f, 0.5f);

            Assert.AreEqual(1.5f, count.xMin, Tolerance, "the count's quarter at the right");
            Assert.AreEqual(2f, count.xMax, Tolerance);
            Assert.AreEqual(0.5f, count.height, Tolerance, "the count is the screen's height");
            Assert.AreEqual(0.25f, block.height, Tolerance, "the block's area half its part's height");
            Assert.AreEqual(0.75f, block.center.x, Tolerance, "the block's area centred on its part");
            Assert.AreEqual(0.75f, block.width, Tolerance, "half its part's width");
        }

        [Test]
        public void SplitScreen_Upright_PutsTheCountAtTheBottom()
        {
            var screen = new Rect(0f, 0f, 0.5f, 2f);

            var (block, count) = BoardView.SplitScreen(screen, 0.25f, 1f);

            Assert.AreEqual(0f, count.yMin, Tolerance, "the count at the bottom");
            Assert.AreEqual(0.5f, count.yMax, Tolerance);
            Assert.AreEqual(0.5f, block.yMin, Tolerance, "the block above it");
            Assert.AreEqual(2f, block.yMax, Tolerance);
        }

        [Test]
        public void ElevatorDoorRects_TwoByTwo_StandInTheRecessEitherSideOfTheSeamWithTheGapRoundEach()
        {
            var config = ScriptableObject.CreateInstance<RuntimeConfig>();
            try
            {
                var region = new Rect(0f, 0f, 2f, 2f);
                var inset = config.ElevatorInnerInsetCells;
                var gap = config.ElevatorDoorGapCells;

                var (left, right) = BoardView.ElevatorDoorRects(config, region);

                Assert.AreEqual(inset.x + gap, left.xMin, Tolerance, "the left door inside the recess's left side");
                Assert.AreEqual(1f - gap, left.xMax, Tolerance, "short of the seam by the gap");
                Assert.AreEqual(1f + gap, right.xMin, Tolerance, "the right door past the seam by the gap");
                Assert.AreEqual(2f - inset.x - gap, right.xMax, Tolerance, "inside the recess's right side");
                Assert.AreEqual(inset.y + gap, left.yMin, Tolerance, "above the recess's bottom");
                Assert.AreEqual(2f - inset.y - gap, left.yMax, Tolerance, "below its top");
                Assert.AreEqual(left.size, right.size, "the same size");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        // ----- Pass 3: the floor and the frame are drawn once per drawing -----

        // The groups a redraw keeps, by name under Board, in drawing order.
        private static readonly string[] FloorAndFrameNames =
        {
            "Tray", "Gate slots", "Floor underlay", "Floor", "Frame contour", "Frame", "Frame shine"
        };

        // The floor's group, among them.
        private const int FloorIndex = 3;

        private const int KeyBlock = 0;
        private const int LockedBlock = 1;
        private const int SlidingBlock = 2;
        private const int FrozenGateId = 2;

        private GameObject viewObject;

        [TearDown]
        public void TearDown()
        {
            if (viewObject != null)
            {
                Object.DestroyImmediate(viewObject);
            }
        }

        [Test]
        public void Redraw_AMove_KeepsTheFloorAndTheFrameAsTheSameObjects()
        {
            var (view, ctx, start) = DrawnView();
            var before = FloorAndFrame(view);

            view.Redraw(ClearTheKeyBlock(ctx, start));

            var after = FloorAndFrame(view);
            for (var i = 0; i < FloorAndFrameNames.Length; i++)
            {
                Assert.IsNotNull(after[i], FloorAndFrameNames[i]);
                Assert.AreSame(before[i], after[i], $"{FloorAndFrameNames[i]} is the same object");
            }

            Assert.AreEqual(ctx.Width * ctx.Height, after[FloorIndex].childCount, "one floor tile per cell, none added");
        }

        [Test]
        public void Redraw_AMove_RedrawsTheBlocksTheirMarksAndTheGates()
        {
            var (view, ctx, start) = DrawnView();
            var board = Board(view);
            var lockedBefore = board.Find($"Block {LockedBlock}");
            var gateBefore = board.Find($"Gate {FrozenGateId}");
            Assert.IsNotNull(board.Find($"Block {KeyBlock}"), "the key block is drawn");
            Assert.IsNotNull(Descendant(lockedBefore, "Padlock"), "the locked block's padlock");
            Assert.IsNull(Descendant(gateBefore, "Arrow"), "the frozen gate has no arrow");

            view.Redraw(ClearTheKeyBlock(ctx, start));

            var lockedAfter = board.Find($"Block {LockedBlock}");
            var gateAfter = board.Find($"Gate {FrozenGateId}");
            Assert.IsNull(board.Find($"Block {KeyBlock}"), "the cleared block and its key are gone");
            Assert.IsNotNull(lockedAfter, "the opened block is drawn");
            Assert.AreNotSame(lockedBefore, lockedAfter, "drawn afresh");
            Assert.IsNull(Descendant(lockedAfter, "Padlock"), "its lock opened with the key (M8)");
            Assert.AreNotSame(gateBefore, gateAfter, "the gate is drawn afresh");
            Assert.IsNotNull(Descendant(gateAfter, "Arrow"), "the gate opened at one clear (M2)");
        }

        [Test]
        public void Redraw_ASlide_DrawsTheBlockAtItsNewOrigin()
        {
            var (view, ctx, start) = DrawnView();
            var board = Board(view);
            var before = board.Find($"Block {SlidingBlock}").localPosition;
            Assert.IsTrue(new MoveResolver().TryApplyMove(
                ctx, start, new Move(SlidingBlock, new Coord(2, 0)), out var slid, out _), "the slide is legal");

            view.Redraw(slid);

            var after = board.Find($"Block {SlidingBlock}").localPosition;
            Assert.AreNotEqual(before, after, "moved");
            Assert.AreEqual(before.y, after.y, Tolerance, "along its row");
            Assert.Less(after.x, before.x, "one cell left");
        }

        [Test]
        public void Redraw_AMove_LeavesBoardsChildrenInTheOrderAFreshDrawingHas()
        {
            var (view, ctx, start) = DrawnView();
            var cleared = ClearTheKeyBlock(ctx, start);

            view.Redraw(cleared);
            var redrawn = ChildNames(Board(view));
            view.Rebuild(cleared);
            var fresh = ChildNames(Board(view));

            CollectionAssert.AreEqual(fresh, redrawn);
        }

        [Test]
        public void Rebuild_ARestart_DrawsTheFloorAndTheFrameAfresh()
        {
            var (view, _, start) = DrawnView();
            var before = FloorAndFrame(view);

            view.Rebuild(start);

            var after = FloorAndFrame(view);
            for (var i = 0; i < FloorAndFrameNames.Length; i++)
            {
                Assert.IsNotNull(after[i], FloorAndFrameNames[i]);
                Assert.AreNotSame(before[i], after[i], $"{FloorAndFrameNames[i]} drawn afresh");
            }
        }

        [Test]
        public void Redraw_AfterInitializeForAnotherLevel_DrawsThatLevelsFloorAndFrame()
        {
            var (view, _, _) = DrawnView();
            var before = FloorAndFrame(view);
            var other = Fixture.Ctx(5, 3, blocks: new[] { Fixture.Block(1, new Coord(0, 0)) });
            Initialize(view, other);

            view.Redraw(BoardState.CreateInitial(other));

            var after = FloorAndFrame(view);
            Assert.AreNotSame(before[FloorIndex], after[FloorIndex], "a new floor");
            Assert.AreEqual(other.Width * other.Height, after[FloorIndex].childCount, "the other level's cells");
            CollectionAssert.AreEqual(
                FloorAndFrameNames, ChildNames(Board(view)).Take(FloorAndFrameNames.Length).ToList(),
                "drawn once, first and in order, with no elevator in this level");
        }

        // ----- Module 50: the tray, the gate slots, the floor and the walls -----

        [Test]
        public void Draw_Tray_ReachesTheMarginPastTheGridOnEverySideWithItsPadAndLip()
        {
            var (view, ctx, _) = DrawnView();
            var config = ProjectConfig();
            var tray = Board(view).Find("Tray").GetComponent<SpriteRenderer>();
            var cell = config.CellSize;
            var unit = cell / TrayArt.ReferenceCellPixels;
            var margin = config.TrayMarginCells * cell;

            var drawn = tray.size * tray.transform.localScale.x;

            Assert.AreEqual(ctx.Width * cell + 2f * margin + 2f * TrayArt.ShadowPadPixels * unit, drawn.x, Tolerance, "the grid, the margin and the pad, across");
            Assert.AreEqual(
                ctx.Height * cell + 2f * margin + TrayArt.LipPixels * unit + 2f * TrayArt.ShadowPadPixels * unit, drawn.y, Tolerance,
                "the grid, the margin, the lip and the pad, up");
            Assert.AreEqual(0f, tray.transform.localPosition.x, Tolerance, "centred across the grid");
            Assert.AreEqual(-TrayArt.LipPixels * unit * 0.5f, tray.transform.localPosition.y, Tolerance, "lowered by half its lip");
            Assert.AreEqual(SpriteDrawMode.Sliced, tray.drawMode);
        }

        [Test]
        public void Draw_Tray_IsTheThemesSpriteInItsOwnColours()
        {
            var (view, _, _) = DrawnView();
            var theme = ProjectConfig().ThemeConfig.ForLevel(null);

            var tray = Board(view).Find("Tray").GetComponent<SpriteRenderer>();

            Assert.AreSame(theme.Tray, tray.sprite);
            Assert.AreEqual(Color.white, tray.color);
        }

        [Test]
        public void Draw_GateSlots_OnePerGateLargerByTheOutsetOnEverySideInTheThemesDeep()
        {
            var (view, ctx, _) = DrawnView();
            var config = ProjectConfig();
            var theme = config.ThemeConfig.ForLevel(null);
            var slots = Board(view).Find("Gate slots");
            var cell = config.CellSize;
            var outset = config.GateSlotOutsetCells;

            var slot = slots.Find("Slot 1").GetComponent<SpriteRenderer>();
            var drawn = slot.size * slot.transform.localScale.x;

            Assert.AreEqual(ctx.Gates.Count, slots.childCount, "one slot per gate");
            Assert.AreEqual((config.FrameThicknessCells + 2f * outset) * cell, drawn.x, Tolerance, "the left gate's depth and the outset either side");
            Assert.AreEqual((ctx.Gates[0].Width + 2f * outset) * cell, drawn.y, Tolerance, "its width and the outset either side");
            Assert.AreEqual(theme.Deep, slot.color);
        }

        [Test]
        public void Draw_FloorTile_IsTheCellLessTheGapInTheThemesCellColour()
        {
            var (view, _, _) = DrawnView();
            var config = ProjectConfig();
            var theme = config.ThemeConfig.ForLevel(null);

            var tile = Board(view).Find("Floor").GetChild(0).GetComponent<SpriteRenderer>();
            var drawn = tile.size * tile.transform.localScale.x;

            Assert.AreEqual((1f - config.CellTileGapCells) * config.CellSize, drawn.x, Tolerance);
            Assert.AreEqual(drawn.x, drawn.y, Tolerance, "square");
            Assert.AreEqual(theme.Cell, tile.color);
        }

        [Test]
        public void Draw_TraySlotsAndFloor_SortUnderEachOtherInDrawingOrder()
        {
            var (view, _, _) = DrawnView();
            var board = Board(view);

            var tray = board.Find("Tray").GetComponent<SpriteRenderer>().sortingOrder;
            var slot = board.Find("Gate slots").GetChild(0).GetComponent<SpriteRenderer>().sortingOrder;
            var underlay = board.Find("Floor underlay").GetComponent<SpriteRenderer>().sortingOrder;
            var tile = board.Find("Floor").GetChild(0).GetComponent<SpriteRenderer>().sortingOrder;

            Assert.Less(tray, slot, "the slots over the tray");
            Assert.Less(slot, underlay, "the floor over the slots");
            Assert.Less(underlay, tile, "the tiles over the floor");
        }

        [Test]
        public void Draw_NoWall_DrawsNoFramePiece()
        {
            var (view, _, _) = DrawnView();

            var face = Board(view).Find("Frame");

            Assert.AreEqual(0, face.childCount, "the ring is gone: only walls are drawn as frame");
        }

        [Test]
        public void Draw_Wall_IsDrawnInTheThemesBodyColour()
        {
            var ctx = Fixture.Ctx(3, 3, blocks: new[] { Fixture.Block(1, new Coord(0, 0)) }, staticWalls: new[] { new Coord(1, 1) });
            viewObject = new GameObject("Board view under test");
            var view = viewObject.AddComponent<BoardView>();
            Initialize(view, ctx);
            var theme = ProjectConfig().ThemeConfig.ForLevel(null);

            view.Rebuild(BoardState.CreateInitial(ctx));

            var face = Board(view).Find("Frame");
            Assert.Greater(face.childCount, 0, "the wall's pieces");
            Assert.AreEqual(theme.Body, face.GetChild(0).GetComponent<SpriteRenderer>().color);
        }

        /// <summary>
        /// A 4×4 level drawn from its start: a red block carrying the key to a
        /// blue locked block, a red gate it is flush against, a blue gate that
        /// opens at one clear, and a yellow block free to slide left.
        /// </summary>
        private (BoardView view, LevelContext ctx, BoardState start) DrawnView()
        {
            var ctx = Fixture.Ctx(
                4, 4,
                blocks: new[]
                {
                    Fixture.Block(1, new Coord(0, 1), keyTarget: 1),
                    Fixture.Block(2, new Coord(2, 2), colors: new[] { BlockColor.Blue }, lockId: 1, requiredKeys: 1),
                    Fixture.Block(3, new Coord(3, 0), colors: new[] { BlockColor.Yellow }),
                },
                gates: new[]
                {
                    Fixture.Gate(1, BoardEdge.Left, 1, 1, BlockColor.Red),
                    Fixture.Gate(FrozenGateId, BoardEdge.Right, 3, 1, BlockColor.Blue, openAt: 1),
                });

            viewObject = new GameObject("Board view under test");
            var view = viewObject.AddComponent<BoardView>();
            Initialize(view, ctx);
            var start = BoardState.CreateInitial(ctx);
            view.Rebuild(start);
            return (view, ctx, start);
        }

        /// <summary>
        /// Binds <paramref name="view"/> to <paramref name="ctx"/> as the
        /// bootstrap does, with the project's Runtime Config and the theme of
        /// a level outside the order, the first.
        /// </summary>
        private static void Initialize(BoardView view, LevelContext ctx)
        {
            var config = ProjectConfig();
            var machine = config.CreateGeneratorMachine();
            var layout = new BoardLayout(ctx.Width, ctx.Height, config.CellSize, config.FrameThicknessCells, machine.Reach(ctx));
            view.Initialize(config, ctx, layout, new VisibilityLayer(ctx), machine, config.ThemeConfig.ForLevel(null));
        }

        /// <summary>The project's one Runtime Config, linked to its Theme Config by Rebuild All UI.</summary>
        private static RuntimeConfig ProjectConfig()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(RuntimeConfig)}");
            Assert.AreEqual(1, guids.Length, "the project has one Runtime Config");
            var config = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            Assert.IsNotNull(config.ThemeConfig, "the Runtime Config has a Theme Config: run Gate Rush → UI → Rebuild All UI");
            return config;
        }

        /// <summary>The key block pushed in place into its gate: cleared, its key consumed, the lock and the frozen gate open.</summary>
        private static BoardState ClearTheKeyBlock(LevelContext ctx, BoardState start)
        {
            Assert.IsTrue(new MoveResolver().TryApplyMove(
                ctx, start, new Move(KeyBlock, start.Origins[KeyBlock]), out var cleared, out _), "the push clears it");
            Assert.IsFalse(cleared.Alive[KeyBlock], "the key block is gone");
            return cleared;
        }

        private static Transform Board(BoardView view) => view.transform.Find("Board");

        private static Transform[] FloorAndFrame(BoardView view)
        {
            var board = Board(view);
            return FloorAndFrameNames.Select(name => board.Find(name)).ToArray();
        }

        private static List<string> ChildNames(Transform parent)
        {
            var names = new List<string>(parent.childCount);
            for (var i = 0; i < parent.childCount; i++)
            {
                names.Add(parent.GetChild(i).name);
            }

            return names;
        }

        /// <summary>The first object named <paramref name="name"/> under <paramref name="root"/>, at any depth; null when none is.</summary>
        private static Transform Descendant(Transform root, string name)
        {
            for (var i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                if (child.name == name)
                {
                    return child;
                }

                var found = Descendant(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
