using System;
using GateRush.Capture.Editor;
using GateRush.Core;
using NUnit.Framework;
using static GateRush.Tests.Fixture;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="MovePlanner"/>: the moves Measure
    /// Performance plays are legal, do what they are wanted for, and come
    /// with the way the pointer has to go.
    /// </summary>
    public class MovePlannerTests
    {
        private const int EnoughSetupMoves = 5;

        [Test]
        public void Find_MoveThatClears_IsAPushTowardItsGate()
        {
            var ctx = Open();

            var plan = MovePlanner.Find(ctx, true, 0);

            var start = BoardState.CreateInitial(ctx);
            CollectionAssert.IsEmpty(plan.Setup);
            Assert.AreEqual(1, MovePlanner.After(ctx, start, plan.Move).TotalClearCount);
            Assert.AreEqual(new Coord(-1, 0), MovePlanner.Toward(ctx, start, plan.Move));
        }

        [Test]
        public void Find_MoveThatClearsNothing_IsOneCellLong()
        {
            var ctx = Open();

            var plan = MovePlanner.Find(ctx, false, 0);

            var start = BoardState.CreateInitial(ctx);
            var way = MovePlanner.Toward(ctx, start, plan.Move);
            Assert.AreEqual(0, MovePlanner.After(ctx, start, plan.Move).TotalClearCount);
            Assert.AreEqual(1, Math.Abs(way.X) + Math.Abs(way.Y));
            Assert.AreEqual(start.Origins[plan.Move.BlockIndex] + way, plan.Move.TargetOrigin);
        }

        [Test]
        public void Find_PackedBoard_PlaysClearingMovesFirst()
        {
            var ctx = Packed();

            var plan = MovePlanner.Find(ctx, false, EnoughSetupMoves);

            Assert.AreEqual(1, plan.Setup.Count);
            var state = MovePlanner.After(ctx, BoardState.CreateInitial(ctx), plan.Setup[0]);
            var before = state.TotalClearCount;
            Assert.AreEqual(before, MovePlanner.After(ctx, state, plan.Move).TotalClearCount);
        }

        [Test]
        public void Find_NoSuchMoveWithinTheAllowedFirstMoves_IsNull()
        {
            Assert.IsNull(MovePlanner.Find(Packed(), false, 0));
        }

        [Test]
        public void After_IllegalMove_Throws()
        {
            var ctx = Packed();

            Assert.Throws<ArgumentException>(
                () => MovePlanner.After(ctx, BoardState.CreateInitial(ctx), new Move(1, new Coord(0, 0))));
        }

        // A red block at its gate with room on its right.
        private static LevelContext Open() =>
            Ctx(3, 1, new[] { Block(1, new Coord(0, 0)) }, new[] { Gate(1, BoardEdge.Left, 0, 1, BlockColor.Red) });

        // The same with a blue block in the only other cell.
        private static LevelContext Packed() =>
            Ctx(2, 1,
                new[] { Block(1, new Coord(0, 0)), Block(2, new Coord(1, 0), colors: new[] { BlockColor.Blue }) },
                new[] { Gate(1, BoardEdge.Left, 0, 1, BlockColor.Red), Gate(2, BoardEdge.Right, 0, 1, BlockColor.Blue, openAt: 2) });
    }
}
