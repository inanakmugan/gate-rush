using System;
using System.Collections.Generic;
using GateRush.Meta;

namespace GateRush.UI
{
    /// <summary>
    /// What the win streak's bar shows for a streak and a reward table
    /// (Module 37, D61; Module 50): the next reward, the wins still needed for
    /// it, each reward's state, where the markers stand on a track, and how
    /// far the fill runs along it. Plain code with no scene; the screens draw
    /// it and decide nothing.
    /// </summary>
    /// <remarks>
    /// <para>The markers stand at places worked out from the track's length
    /// and their number (<see cref="Places"/>), not from their wins, so they
    /// never touch while the track has room. The fill runs evenly between
    /// neighbouring stops — the track's start at 0 wins, then each marker at
    /// its reward's wins — so it reaches a marker exactly when the streak
    /// reaches its wins, the moment its reward turns
    /// <see cref="StreakRewardState.Collected"/>.</para>
    /// <para>The table must be valid, as <see cref="MetaRules"/> ensures:
    /// wins at least 1 and strictly ascending. Past the last reward the
    /// streak keeps counting while the fill stays at the last marker.</para>
    /// </remarks>
    public sealed class StreakProgress
    {
        private readonly IReadOnlyList<int> wins;

        private StreakProgress(int streak, StreakReward? nextReward, int winsToNext, IReadOnlyList<StreakRewardState> states, IReadOnlyList<int> wins)
        {
            Streak = streak;
            NextReward = nextReward;
            WinsToNext = winsToNext;
            States = states;
            this.wins = wins;
        }

        /// <summary>The streak this progress is read for.</summary>
        public int Streak { get; }

        /// <summary>The first reward whose wins are above the streak; null past the last reward and for an empty table.</summary>
        public StreakReward? NextReward { get; }

        /// <summary>The wins still needed for <see cref="NextReward"/>; 0 when there is none.</summary>
        public int WinsToNext { get; }

        /// <summary>Each reward's state, in the table's order.</summary>
        public IReadOnlyList<StreakRewardState> States { get; }

        /// <summary>The progress of <paramref name="streak"/> through <paramref name="rewards"/>, a valid reward table.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="streak"/> is negative.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="rewards"/> is null.</exception>
        public static StreakProgress Of(int streak, IReadOnlyList<StreakReward> rewards)
        {
            if (streak < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(streak), streak, "A win streak may not be negative.");
            }

            if (rewards == null)
            {
                throw new ArgumentNullException(nameof(rewards));
            }

            var count = rewards.Count;
            var states = new StreakRewardState[count];
            var wins = new int[count];
            StreakReward? next = null;
            for (var i = 0; i < count; i++)
            {
                var reward = rewards[i];
                wins[i] = reward.Wins;
                if (reward.Wins <= streak)
                {
                    states[i] = StreakRewardState.Collected;
                }
                else if (!next.HasValue)
                {
                    next = reward;
                    states[i] = StreakRewardState.Next;
                }
                else
                {
                    states[i] = StreakRewardState.Ahead;
                }
            }

            var winsToNext = next.HasValue ? next.Value.Wins - streak : 0;
            return new StreakProgress(streak, next, winsToNext, Array.AsReadOnly(states), Array.AsReadOnly(wins));
        }

        /// <summary>
        /// Where <paramref name="count"/> markers stand along a track
        /// <paramref name="length"/> long, from its start: the last at its
        /// end, the others from <paramref name="firstPlace"/>
        /// <paramref name="pitch"/> apart, or evenly closer when that would
        /// pass the last. Where even that would bring two closer than
        /// <paramref name="clearance"/>, the first moves back towards the
        /// track's start, at most to it, so they stay apart while the track
        /// has room.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
        public static IReadOnlyList<float> Places(int count, float length, float firstPlace, float pitch, float clearance)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "A track holds no negative number of markers.");
            }

            var places = new float[count];
            if (count == 0)
            {
                return places;
            }

            places[count - 1] = length;
            if (count == 1)
            {
                return places;
            }

            var gaps = count - 1;
            var first = firstPlace;
            var step = Math.Min(pitch, (length - first) / gaps);
            if (step < clearance)
            {
                first = Math.Max(0f, length - gaps * clearance);
                step = (length - first) / gaps;
            }

            for (var i = 0; i < gaps; i++)
            {
                places[i] = first + i * step;
            }

            return places;
        }

        /// <summary>
        /// How far the fill runs from the track's start, its markers at
        /// <paramref name="places"/> in the table's order: evenly from 0 at
        /// the start to the first marker at its reward's wins, then from each
        /// marker to the next; at the last marker from its wins on, and 0 for
        /// an empty table.
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="places"/> does not hold one place per reward.</exception>
        public float FillLength(IReadOnlyList<float> places)
        {
            if (places == null || places.Count != wins.Count)
            {
                throw new ArgumentException($"The fill needs one place per reward, {wins.Count}.", nameof(places));
            }

            var fromWins = 0;
            var fromPlace = 0f;
            for (var i = 0; i < wins.Count; i++)
            {
                if (Streak < wins[i])
                {
                    var share = (float)(Streak - fromWins) / (wins[i] - fromWins);
                    return fromPlace + share * (places[i] - fromPlace);
                }

                fromWins = wins[i];
                fromPlace = places[i];
            }

            return fromPlace;
        }
    }
}
