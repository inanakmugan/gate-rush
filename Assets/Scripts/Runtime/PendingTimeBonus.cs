using System;

namespace GateRush.Runtime
{
    /// <summary>
    /// The seconds a joker, or a winning move (Module 52), has earned that the
    /// player has not been shown (Module 51). The countdown takes them when
    /// they are earned; the timer goes on showing the time without them: for
    /// a joker until the block that carries them is hit, for a win for
    /// good.
    /// </summary>
    public sealed class PendingTimeBonus
    {
        private int seconds;
        private bool isSilenced;

        /// <summary>Holds back <paramref name="earned"/> more seconds.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="earned"/> is negative.</exception>
        public void Hold(int earned)
        {
            if (earned < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(earned), earned, "A bonus cannot be negative.");
            }

            seconds += earned;
        }

        /// <summary>
        /// Takes in a bonus just earned: true when it is to be shown at once,
        /// a move's; false when it is held back instead. A joker's waits for
        /// its block's hit. One earned by the clear that solves the board
        /// (Module 52) waits for the win, whose <see cref="Silence"/> follows
        /// in the same call, so it is neither shown nor added to the timer.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="earned"/> is negative.</exception>
        public bool ShowsAtOnce(int earned, bool isJoker, bool isSolved)
        {
            if (!isJoker && !isSolved)
            {
                return true;
            }

            Hold(earned);
            return false;
        }

        /// <summary>
        /// A hit block's <paramref name="blockSeconds"/> are to be shown now:
        /// they no longer wait. Answers how many to show — never more than
        /// waited, and none once the level has ended
        /// (<see cref="Silence"/>).
        /// </summary>
        public int Take(int blockSeconds)
        {
            if (isSilenced)
            {
                return 0;
            }

            var taken = Math.Max(0, Math.Min(blockSeconds, seconds));
            seconds -= taken;
            return taken;
        }

        /// <summary>What the timer shows for <paramref name="remainingSeconds"/> on the countdown: the time less what waits.</summary>
        public float Shown(float remainingSeconds) => Math.Max(0f, remainingSeconds - seconds);

        /// <summary>
        /// The level was won, lost or left: what still waits is never shown,
        /// and the timer keeps showing the time without it.
        /// </summary>
        public void Silence()
        {
            isSilenced = true;
        }

        /// <summary>
        /// The board shows the joker's result: nothing waits any more, whether
        /// its hit was played or skipped. A silenced bonus stays unseen.
        /// </summary>
        public void Release()
        {
            if (!isSilenced)
            {
                seconds = 0;
            }
        }

        /// <summary>Starts over with nothing waiting: a new attempt or another level.</summary>
        public void Clear()
        {
            seconds = 0;
            isSilenced = false;
        }
    }
}
