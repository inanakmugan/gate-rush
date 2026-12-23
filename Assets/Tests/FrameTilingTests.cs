using System;
using System.Collections.Generic;
using System.Linq;
using GateRush.Core;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="FrameTiling"/>: since Module 50 only the walls are
    /// tiled, touching walls join and a wall at the edge stands alone; a
    /// gate's cells are its ring cells; and the ring is squeezed to the
    /// frame's thickness (Module 15), where gates and edge effects are drawn.
    /// </summary>
    public class FrameTilingTests
    {
        private const float Thickness = 0.4f;
        private const float Tolerance = 1e-5f;

        private static Coord C(int x, int y) => new Coord(x, y);

        private static QuarterPiece PieceAt(IReadOnlyList<QuarterTile> tiles, Coord cell, Quarter corner) =>
            tiles.Single(t => t.Cell == cell && t.Corner == corner).Piece;

        [Test]
        public void Compute_BoardWithoutWalls_IsEmpty()
        {
            var ctx = Fixture.Ctx(3, 2, gates: new[] { Fixture.Gate(0, BoardEdge.Bottom, 1, 1, BlockColor.Red) });

            var tiles = FrameTiling.Compute(ctx);

            CollectionAssert.IsEmpty(tiles, "the ring is not drawn (Module 50): the tray replaces it");
        }

        [Test]
        public void Compute_WallCellInsideTheBoard_IsFramedAsAPieceOfItsOwn()
        {
            var ctx = Fixture.Ctx(4, 4, staticWalls: new[] { C(1, 1) });

            var tiles = FrameTiling.Compute(ctx);

            var wall = tiles.Where(t => t.Cell == C(1, 1)).ToList();
            Assert.AreEqual(4, wall.Count);
            Assert.IsTrue(wall.All(t => t.Piece == QuarterPiece.OuterCorner));
        }

        [Test]
        public void Compute_WallCellTouchingTheEdge_IsAPieceOfItsOwnWithNoRing()
        {
            var ctx = Fixture.Ctx(4, 3, staticWalls: new[] { C(0, 1) });

            var tiles = FrameTiling.Compute(ctx);

            Assert.IsTrue(tiles.All(t => t.Cell == C(0, 1)), "only the wall's own cell");
            Assert.IsTrue(tiles.All(t => t.Piece == QuarterPiece.OuterCorner), "rounded on every side, the edge included");
        }

        [Test]
        public void Compute_TouchingWalls_JoinIntoOnePiece()
        {
            var ctx = Fixture.Ctx(4, 3, staticWalls: new[] { C(0, 1), C(1, 1) });

            var tiles = FrameTiling.Compute(ctx);

            Assert.AreEqual(QuarterPiece.EdgeAlongX, PieceAt(tiles, C(0, 1), Quarter.TopRight), "the left wall runs on into the right");
            Assert.AreEqual(QuarterPiece.EdgeAlongX, PieceAt(tiles, C(1, 1), Quarter.TopLeft), "and the right into the left");
            Assert.AreEqual(QuarterPiece.OuterCorner, PieceAt(tiles, C(0, 1), Quarter.TopLeft));
            Assert.AreEqual(QuarterPiece.OuterCorner, PieceAt(tiles, C(1, 1), Quarter.BottomRight));
        }

        [Test]
        public void GateCells_Gate_AreItsRingCells()
        {
            var ctx = Fixture.Ctx(3, 2, gates: new[] { Fixture.Gate(0, BoardEdge.Bottom, 1, 1, BlockColor.Red) });

            var cells = FrameTiling.GateCells(ctx, 0);

            CollectionAssert.AreEqual(new[] { C(1, -1) }, cells);
        }

        [Test]
        public void QuarterRect_RingQuarter_IsHalfTheThicknessAcrossTheEdgeAndHalfACellAlongIt()
        {
            var tile = new QuarterTile(C(-1, 0), Quarter.TopRight, QuarterPiece.EdgeAlongY);

            var rect = FrameTiling.QuarterRect(tile, 3, 2, Thickness);

            AssertRect(-Thickness * 0.5f, 0.5f, 0f, 1f, rect);
        }

        [Test]
        public void QuarterRect_RingCorner_IsSqueezedOnBothAxes()
        {
            var tile = new QuarterTile(C(3, 2), Quarter.TopRight, QuarterPiece.OuterCorner);

            var rect = FrameTiling.QuarterRect(tile, 3, 2, Thickness);

            AssertRect(3f + Thickness * 0.5f, 2f + Thickness * 0.5f, 3f + Thickness, 2f + Thickness, rect);
        }

        [Test]
        public void QuarterRect_CellInsideTheGrid_MatchesTheBlockQuarter()
        {
            var tile = new QuarterTile(C(1, 1), Quarter.BottomLeft, QuarterPiece.OuterCorner);

            var rect = FrameTiling.QuarterRect(tile, 3, 2, Thickness);

            Assert.AreEqual(BlockTiling.QuarterRect(tile), rect);
        }

        [Test]
        public void QuarterRect_CellBeyondTheRing_Throws()
        {
            var tile = new QuarterTile(C(-2, 0), Quarter.TopRight, QuarterPiece.OuterCorner);

            Assert.Throws<ArgumentOutOfRangeException>(() => FrameTiling.QuarterRect(tile, 3, 2, Thickness));
        }

        [TestCase(BoardEdge.Bottom)]
        [TestCase(BoardEdge.Top)]
        [TestCase(BoardEdge.Left)]
        [TestCase(BoardEdge.Right)]
        public void EdgeSpanRect_OfAGate_CoversExactlyItsQuarters(BoardEdge edge)
        {
            var ctx = Fixture.Ctx(4, 3, gates: new[] { Fixture.Gate(0, edge, 1, 2, BlockColor.Red) });
            var quarters = BlockTiling.Compute(FrameTiling.GateCells(ctx, 0))
                .Select(t => FrameTiling.QuarterRect(t, ctx.Width, ctx.Height, Thickness))
                .ToList();

            var span = FrameTiling.EdgeSpanRect(ctx.Width, ctx.Height, edge, 1, 2, Thickness);

            AssertRect(
                quarters.Min(r => r.xMin), quarters.Min(r => r.yMin), quarters.Max(r => r.xMax), quarters.Max(r => r.yMax),
                span);
            Assert.AreEqual(span.width * span.height, quarters.Sum(r => r.width * r.height), Tolerance, "the quarters tile the span");
        }

        private static void AssertRect(float xMin, float yMin, float xMax, float yMax, Rect actual)
        {
            Assert.AreEqual(xMin, actual.xMin, Tolerance, "xMin");
            Assert.AreEqual(yMin, actual.yMin, Tolerance, "yMin");
            Assert.AreEqual(xMax, actual.xMax, Tolerance, "xMax");
            Assert.AreEqual(yMax, actual.yMax, Tolerance, "yMax");
        }
    }
}
