using System;
using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// The Rocket's way from its button to the tapped cell (Module 51), as
    /// plain arithmetic: where it is, which way it flies and how large it is
    /// at a time, where its trail's puffs are born, and the board's shake at
    /// its impact. No tween and no renderer; <see cref="BoardView"/> asks it
    /// every frame.
    /// </summary>
    /// <remarks>
    /// <para><b>The curve</b> is quadratic, from the start to the target,
    /// bent to the side on which the Rocket leaves more upward than sideways.
    /// Its height, at the middle, is a share of the distance.</para>
    /// <para><b>No distance.</b> A start equal to the target, or a flight of
    /// no time, is safe: the Rocket is at the target at once, facing
    /// up.</para>
    /// </remarks>
    public sealed class JokerFlight
    {
        // The angle of a flight with no direction: up.
        private const float UpDegrees = 90f;

        // Halvings of the search for a puff's birth: past this the interval
        // is far below a frame.
        private const int BirthSearchSteps = 24;

        private readonly Vector2 start;
        private readonly Vector2 control;
        private readonly Vector2 target;
        private readonly Func<float, float> ease;
        private readonly float startScale;
        private readonly float growSeconds;
        private readonly float puffSeconds;
        private readonly float[] puffBirths;

        /// <summary>A flight from <paramref name="start"/> to <paramref name="target"/>, in one frame of reference of the caller's.</summary>
        /// <param name="start">Where it leaves.</param>
        /// <param name="target">Where it arrives.</param>
        /// <param name="curveHeight">The curve's height at its middle, as a share of the distance.</param>
        /// <param name="seconds">How long it flies; 0 puts it at the target at once.</param>
        /// <param name="ease">The path covered, from 0 to 1, for the time passed, from 0 to 1: 0 at 0 and 1 at 1.</param>
        /// <param name="startScale">Its scale as it leaves, growing to 1.</param>
        /// <param name="growSeconds">How long it grows; 0 for full size at once.</param>
        /// <param name="puffCount">How many puffs its trail has, evenly spaced along the path.</param>
        /// <param name="puffSeconds">How long one puff shows.</param>
        /// <exception cref="ArgumentNullException"><paramref name="ease"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> or <paramref name="puffCount"/> is negative.</exception>
        public JokerFlight(
            Vector2 start, Vector2 target, float curveHeight, float seconds, Func<float, float> ease, float startScale,
            float growSeconds, int puffCount, float puffSeconds)
        {
            if (!(seconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A flight cannot take negative time.");
            }

            if (puffCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(puffCount), puffCount, "A trail cannot have fewer than no puffs.");
            }

            this.start = start;
            this.target = target;
            this.ease = ease ?? throw new ArgumentNullException(nameof(ease));
            this.startScale = startScale;
            this.growSeconds = growSeconds;
            this.puffSeconds = puffSeconds;
            Seconds = seconds;

            // Of the two sides, the one that points up from the straight line.
            // A quadratic's middle lies half as far out as its control point.
            var way = target - start;
            var side = way.x >= 0f ? new Vector2(-way.y, way.x) : new Vector2(way.y, -way.x);
            control = (start + target) * 0.5f + side * (2f * curveHeight);

            puffBirths = new float[puffCount];
            for (var i = 0; i < puffCount; i++)
            {
                puffBirths[i] = TimeAt((i + 0.5f) / puffCount);
            }
        }

        /// <summary>How long the flight takes.</summary>
        public float Seconds { get; }

        /// <summary>How many puffs the trail has.</summary>
        public int PuffCount => puffBirths.Length;

        /// <summary>Where the Rocket is at <paramref name="time"/>; the start before the flight and the target after it.</summary>
        public Vector2 PositionAt(float time) => PointAt(ProgressAt(time));

        /// <summary>
        /// The direction it flies at <paramref name="time"/>, in degrees
        /// counted from the right, counter-clockwise. Up when it has no way
        /// to go.
        /// </summary>
        public float AngleAt(float time)
        {
            var t = ProgressAt(time);
            var direction = (control - start) * (1f - t) + (target - control) * t;
            return direction == Vector2.zero ? UpDegrees : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        /// <summary>Its scale at <paramref name="time"/>, from the start's to 1.</summary>
        public float ScaleAt(float time) =>
            growSeconds > 0f ? Mathf.Lerp(startScale, 1f, time / growSeconds) : 1f;

        /// <summary>Where puff <paramref name="index"/> is born and stays: the Rocket's place at that moment.</summary>
        public Vector2 PuffPosition(int index) => PositionAt(puffBirths[index]);

        /// <summary>
        /// Puff <paramref name="index"/>'s age at <paramref name="time"/>, as a
        /// share of its life from 0 to 1; negative before it is born, and 1
        /// once it has faded.
        /// </summary>
        public float PuffAge(int index, float time)
        {
            var age = time - puffBirths[index];
            if (age < 0f)
            {
                return -1f;
            }

            return puffSeconds > 0f ? Mathf.Min(1f, age / puffSeconds) : 1f;
        }

        /// <summary>
        /// How far the board's drawing is from rest <paramref name="time"/>
        /// after an impact: <paramref name="swings"/> swings along
        /// <paramref name="reach"/>, dying away over
        /// <paramref name="seconds"/>. Exactly zero before and after.
        /// </summary>
        public static Vector2 ShakeAt(float time, float seconds, int swings, Vector2 reach)
        {
            if (!(time > 0f && time < seconds))
            {
                return Vector2.zero;
            }

            var share = time / seconds;
            return reach * (Mathf.Sin(2f * Mathf.PI * swings * share) * (1f - share));
        }

        private float ProgressAt(float time)
        {
            if (!(Seconds > 0f) || time >= Seconds)
            {
                return 1f;
            }

            return time <= 0f ? 0f : Mathf.Clamp01(ease(time / Seconds));
        }

        private Vector2 PointAt(float t)
        {
            // The ends exactly, not to a rounding.
            if (t <= 0f)
            {
                return start;
            }

            if (t >= 1f)
            {
                return target;
            }

            var rest = 1f - t;
            return start * (rest * rest) + control * (2f * rest * t) + target * (t * t);
        }

        /// <summary>When the path covered reaches <paramref name="progress"/>, by halving the flight.</summary>
        private float TimeAt(float progress)
        {
            var low = 0f;
            var high = Seconds;
            for (var i = 0; i < BirthSearchSteps; i++)
            {
                var middle = (low + high) * 0.5f;
                if (ProgressAt(middle) < progress)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            return high;
        }
    }
}
