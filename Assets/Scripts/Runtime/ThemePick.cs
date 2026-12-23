using System;
using System.Collections.Generic;

namespace GateRush.Runtime
{
    /// <summary>
    /// Which theme shows (Module 50): the last one whose start level has been
    /// reached. Plain arithmetic over the start levels, so the front end and
    /// a level choose by one rule, and the play mode never enters it: a level
    /// looks the same in the campaign and in free play.
    /// </summary>
    public static class ThemePick
    {
        /// <summary>
        /// The index of the last start in <paramref name="startLevels"/> at
        /// most <paramref name="level"/>; the first below every start.
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="startLevels"/> is empty.</exception>
        public static int IndexAt(IReadOnlyList<int> startLevels, int level)
        {
            if (startLevels == null || startLevels.Count == 0)
            {
                throw new ArgumentException("There is no theme to pick from.", nameof(startLevels));
            }

            var chosen = 0;
            for (var i = 1; i < startLevels.Count; i++)
            {
                if (startLevels[i] <= level)
                {
                    chosen = i;
                }
            }

            return chosen;
        }

        /// <summary>
        /// The front end's theme: the player's campaign level's, or the last
        /// one when <paramref name="campaignLevelNumber"/> is null, as the
        /// campaign is over.
        /// </summary>
        public static int ForCampaignPosition(IReadOnlyList<int> startLevels, int? campaignLevelNumber) =>
            campaignLevelNumber.HasValue ? IndexAt(startLevels, campaignLevelNumber.Value) : LastIndex(startLevels);

        /// <summary>
        /// A level's theme: its campaign number's, or the first one when
        /// <paramref name="levelNumber"/> is null, a level outside the
        /// campaign.
        /// </summary>
        public static int ForLevel(IReadOnlyList<int> startLevels, int? levelNumber) =>
            levelNumber.HasValue ? IndexAt(startLevels, levelNumber.Value) : FirstIndex(startLevels);

        private static int FirstIndex(IReadOnlyList<int> startLevels) => IndexAt(startLevels, int.MinValue);

        private static int LastIndex(IReadOnlyList<int> startLevels) => IndexAt(startLevels, int.MaxValue);
    }
}
