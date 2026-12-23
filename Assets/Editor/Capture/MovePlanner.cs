using System;
using System.Collections.Generic;
using GateRush.Core;
using GateRush.Solver;

namespace GateRush.Capture.Editor
{
    /// <summary>The move Measure Performance plays, and the clearing moves that come before it.</summary>
    public sealed class MovePlan
    {
        /// <summary>A plan from the level's start.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="setup"/> is null.</exception>
        public MovePlan(IReadOnlyList<Move> setup, Move move)
        {
            Setup = setup ?? throw new ArgumentNullException(nameof(setup));
            Move = move;
        }

        /// <summary>Played before the measured move, none of them counted.</summary>
        public IReadOnlyList<Move> Setup { get; }

        /// <summary>The move to measure.</summary>
        public Move Move { get; }
    }

    /// <summary>
    /// Picks the moves Measure Performance plays (Module 52) from the game's
    /// own legal moves: <see cref="MoveGenerator"/> lists them and
    /// <see cref="MoveResolver"/> says what each one clears. Only a push in
    /// place or a step of one cell, which a straight pointer movement makes.
    /// </summary>
    public static class MovePlanner
    {
        private const int OneCell = 1;

        /// <summary>
        /// A plan for a move that clears nothing, or something
        /// (<paramref name="clears"/>), from the start of
        /// <paramref name="ctx"/>. When the board has none, the first clearing
        /// move is played and the next board asked, at most
        /// <paramref name="maxSetupMoves"/> times. Null when none turns up.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="ctx"/> is null.</exception>
        public static MovePlan Find(LevelContext ctx, bool clears, int maxSetupMoves)
        {
            var state = BoardState.CreateInitial(ctx);
            var setup = new List<Move>();
            while (true)
            {
                var wanted = First(ctx, state, clears);
                if (wanted.HasValue)
                {
                    return new MovePlan(setup, wanted.Value);
                }

                var clearing = First(ctx, state, true);
                if (setup.Count >= maxSetupMoves || !clearing.HasValue)
                {
                    return null;
                }

                setup.Add(clearing.Value);
                state = After(ctx, state, clearing.Value);
            }
        }

        /// <summary>The board <paramref name="move"/> leads to.</summary>
        /// <exception cref="ArgumentException">The resolver refuses the move.</exception>
        public static BoardState After(LevelContext ctx, BoardState state, Move move) =>
            new MoveResolver().TryApplyMove(ctx, state, move, out var after, out _)
                ? after
                : throw new ArgumentException($"{move} is not legal here.", nameof(move));

        /// <summary>
        /// Which way the pointer goes to make <paramref name="move"/>: toward
        /// the next cell, or, for a push in place, toward the gate it clears
        /// through.
        /// </summary>
        /// <exception cref="ArgumentException">The move is neither.</exception>
        public static Coord Toward(LevelContext ctx, BoardState state, Move move)
        {
            var step = move.TargetOrigin - state.Origins[move.BlockIndex];
            if (step != default)
            {
                return step;
            }

            if (BlockReachability.CanClearInPlace(ctx, state, move.BlockIndex, Direction.Up))
            {
                return new Coord(0, OneCell);
            }

            if (BlockReachability.CanClearInPlace(ctx, state, move.BlockIndex, Direction.Down))
            {
                return new Coord(0, -OneCell);
            }

            if (BlockReachability.CanClearInPlace(ctx, state, move.BlockIndex, Direction.Left))
            {
                return new Coord(-OneCell, 0);
            }

            if (BlockReachability.CanClearInPlace(ctx, state, move.BlockIndex, Direction.Right))
            {
                return new Coord(OneCell, 0);
            }

            throw new ArgumentException($"{move} moves nothing and clears nothing.", nameof(move));
        }

        // The first push or one-cell step, in the generator's order, that
        // clears something, or nothing.
        private static Move? First(LevelContext ctx, BoardState state, bool clears)
        {
            foreach (var move in new MoveGenerator().Generate(ctx, state, MoveGenMode.Exhaustive))
            {
                var step = move.TargetOrigin - state.Origins[move.BlockIndex];
                if (Math.Abs(step.X) + Math.Abs(step.Y) <= OneCell
                    && After(ctx, state, move).TotalClearCount > state.TotalClearCount == clears)
                {
                    return move;
                }
            }

            return null;
        }
    }
}
