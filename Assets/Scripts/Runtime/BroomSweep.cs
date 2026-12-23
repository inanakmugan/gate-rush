using System;
using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// The Broom's one crossing of the board (Module 51), as plain
    /// arithmetic: where it is, how high its stroke has lifted it, how it
    /// leans and how much of it shows at a time, and when it passes a block.
    /// In cells, with 0 at the board's left side. No tween and no renderer.
    /// </summary>
    /// <remarks>
    /// The speed is constant and the time is the whole crossing's, margins
    /// included, so a narrow and a wide board are swept in the same time. The
    /// hit times follow from the same line, so two blocks whose centres share
    /// a column are hit at the same time exactly.
    /// </remarks>
    public sealed class BroomSweep
    {
        private readonly float marginCells;
        private readonly float lengthCells;
        private readonly int strokes;
        private readonly float strokeHeightCells;
        private readonly float tiltDegrees;

        /// <summary>A sweep over a board <paramref name="widthCells"/> wide.</summary>
        /// <param name="widthCells">The board's width.</param>
        /// <param name="marginCells">How far outside the board it starts and ends; it fades over the last of it.</param>
        /// <param name="seconds">How long the whole crossing takes.</param>
        /// <param name="strokes">Brushing strokes over the crossing.</param>
        /// <param name="strokeHeightCells">How high a stroke lifts it.</param>
        /// <param name="tiltDegrees">How far a stroke leans it, either way.</param>
        /// <exception cref="ArgumentOutOfRangeException">The width, the margin or the time is not positive.</exception>
        public BroomSweep(
            float widthCells, float marginCells, float seconds, int strokes, float strokeHeightCells, float tiltDegrees)
        {
            if (!(widthCells > 0f && marginCells > 0f && seconds > 0f))
            {
                throw new ArgumentOutOfRangeException(null, "A sweep needs a positive width, margin and time.");
            }

            this.marginCells = marginCells;
            this.strokes = strokes;
            this.strokeHeightCells = strokeHeightCells;
            this.tiltDegrees = tiltDegrees;
            lengthCells = widthCells + 2f * marginCells;
            Seconds = seconds;
        }

        /// <summary>How long the whole crossing takes.</summary>
        public float Seconds { get; }

        /// <summary>The line that hits, at <paramref name="time"/>: the Broom's and its light band's middle.</summary>
        public float XAt(float time) => lengthCells * ShareAt(time) - marginCells;

        /// <summary>How far a stroke has lifted it at <paramref name="time"/>: from 0 up to the stroke's height.</summary>
        public float LiftAt(float time) => strokeHeightCells * 0.5f * (1f - Mathf.Cos(2f * PhaseAt(time)));

        /// <summary>How far it leans at <paramref name="time"/>, in degrees counter-clockwise: most where a stroke is highest.</summary>
        public float TiltAt(float time) => tiltDegrees * Mathf.Sin(PhaseAt(time));

        /// <summary>How much of it shows at <paramref name="time"/>: all of it until the last margin, then fading to nothing.</summary>
        public float OpacityAt(float time) => Mathf.Clamp01((lengthCells - marginCells - XAt(time)) / marginCells);

        /// <summary>When the line passes <paramref name="centerXCells"/>, a footprint's centre.</summary>
        public float HitSeconds(float centerXCells) => (centerXCells + marginCells) / lengthCells * Seconds;

        private float ShareAt(float time) => Mathf.Clamp01(time / Seconds);

        private float PhaseAt(float time) => 2f * Mathf.PI * strokes * ShareAt(time);
    }
}
