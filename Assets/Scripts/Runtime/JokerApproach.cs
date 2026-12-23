using GateRush.Core;
using GateRush.Meta;
using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// What <see cref="BoardView.Present(BoardState, MoveChanges, int, JokerApproach, System.Action)"/>
    /// needs to know of the joker whose result it shows (Module 51): which it
    /// is, and for a Rocket where it leaves from and which cell it flies to.
    /// Data only, immutable; the rules have already run.
    /// </summary>
    public sealed class JokerApproach
    {
        private JokerApproach(JokerKind kind, Coord targetCell, Vector2? start)
        {
            Kind = kind;
            TargetCell = targetCell;
            Start = start;
        }

        /// <summary>The Rocket or the Broom.</summary>
        public JokerKind Kind { get; }

        /// <summary>The cell a Rocket flies to: the one the player tapped. Unused by a Broom.</summary>
        public Coord TargetCell { get; }

        /// <summary>
        /// Where a Rocket leaves from, in the board view's own frame; null when
        /// its button could not be found, and the Rocket then hits at once.
        /// Unused by a Broom.
        /// </summary>
        public Vector2? Start { get; }

        /// <summary>A Rocket from <paramref name="start"/> to <paramref name="targetCell"/>.</summary>
        public static JokerApproach Rocket(Coord targetCell, Vector2? start) =>
            new JokerApproach(JokerKind.Rocket, targetCell, start);

        /// <summary>A Broom across the whole board.</summary>
        public static JokerApproach Broom() => new JokerApproach(JokerKind.Broom, default, null);
    }
}
