using System;

namespace GateRush.Runtime
{
    /// <summary>
    /// How much of a frame's real length the countdown takes (Module 52). A
    /// browser that stops drawing a hidden tab without reporting it gives one
    /// very long frame when the player is back; the cap keeps that frame from
    /// ending the level.
    /// </summary>
    public static class CountdownFrame
    {
        /// <summary>
        /// The seconds the countdown takes for a frame of
        /// <paramref name="frameSeconds"/>: all of it, but never more than
        /// <paramref name="maxSeconds"/>.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSeconds"/> is not above 0.</exception>
        public static float Take(float frameSeconds, float maxSeconds)
        {
            if (!(maxSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(maxSeconds), maxSeconds, "The most a frame takes must be above 0.");
            }

            return Math.Min(frameSeconds, maxSeconds);
        }
    }
}
