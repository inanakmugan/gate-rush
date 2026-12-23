using System;

namespace GateRush.Runtime
{
    /// <summary>
    /// What one frame's pointer does to the drag (Module 52). Several can hold
    /// at once; they are carried out in the order they are listed here.
    /// </summary>
    [Flags]
    public enum DragSteps
    {
        /// <summary>Nothing.</summary>
        None = 0,

        /// <summary>The open drag ends with no move, its block back at its origin.</summary>
        Cancel = 1,

        /// <summary>A press: a drag begins on the block under it, or a selected joker takes it.</summary>
        Begin = 2,

        /// <summary>The open drag follows the pointer.</summary>
        Follow = 4,

        /// <summary>The open drag is released, which may make a move.</summary>
        Release = 8
    }

    /// <summary>What was read from the pointer in one frame.</summary>
    public readonly struct PointerReading
    {
        /// <summary>A reading of a pointer that is there.</summary>
        public PointerReading(bool wasPressed, bool wasReleased, bool isDown, bool wasCancelled)
        {
            IsThere = true;
            WasPressed = wasPressed;
            WasReleased = wasReleased;
            IsDown = isDown;
            WasCancelled = wasCancelled;
        }

        /// <summary>No pointer: there is no device, or the one that began the drag is gone. The default value.</summary>
        public static PointerReading Missing => default;

        /// <summary>Whether there is a pointer at all.</summary>
        public bool IsThere { get; }

        /// <summary>The pointer went down this frame.</summary>
        public bool WasPressed { get; }

        /// <summary>The pointer went up this frame.</summary>
        public bool WasReleased { get; }

        /// <summary>The pointer is down at the end of the frame.</summary>
        public bool IsDown { get; }

        /// <summary>The system took the touch away: it ended without the player lifting the finger.</summary>
        public bool WasCancelled { get; }
    }

    /// <summary>
    /// Decides what a frame's pointer does to the drag (Module 52), apart from
    /// any device so every ending can be tested. Only a release that was seen,
    /// of a touch the system did not take away, can make a move.
    /// </summary>
    public static class DragInput
    {
        /// <summary>
        /// The steps for <paramref name="reading"/>.
        /// <see cref="DragSteps.Follow"/> and <see cref="DragSteps.Release"/>
        /// beside a <see cref="DragSteps.Begin"/> are for the drag that begins;
        /// when none does, because the press was on nothing that can be
        /// dragged, they do nothing.
        /// </summary>
        /// <param name="reading">What was read from the pointer.</param>
        /// <param name="isDragging">Whether a drag is open.</param>
        public static DragSteps Decide(PointerReading reading, bool isDragging)
        {
            if (!reading.IsThere || reading.WasCancelled)
            {
                return isDragging ? DragSteps.Cancel : DragSteps.None;
            }

            if (reading.WasPressed)
            {
                // A drag still open belongs to an earlier press, whose end was
                // never seen. A pointer that is down again after going up this
                // frame holds the new drag.
                var ending = reading.WasReleased && !reading.IsDown ? DragSteps.Release : DragSteps.Follow;
                return (isDragging ? DragSteps.Cancel : DragSteps.None) | DragSteps.Begin | ending;
            }

            if (!isDragging)
            {
                return DragSteps.None;
            }

            if (reading.WasReleased)
            {
                return DragSteps.Release;
            }

            return reading.IsDown ? DragSteps.Follow : DragSteps.Cancel;
        }
    }
}
