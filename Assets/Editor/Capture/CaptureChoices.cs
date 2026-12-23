using System;
using System.Collections.Generic;
using System.Globalization;
using GateRush.Meta;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// What <see cref="CaptureSettings"/> holds, as plain values: the shot
    /// list, the seeds and the runner read these, and tests build them
    /// directly. Every field the settings name is here, so no call site holds
    /// a literal.
    /// </summary>
    public sealed class CaptureChoices
    {
        /// <summary>Choices as given; <see cref="Problems"/> checks them.</summary>
        public CaptureChoices(
            int width,
            int height,
            string gameViewEntryName,
            float timeoutSeconds,
            int settleFrames,
            string screensFolder,
            IReadOnlyList<int> boardLevels,
            int freePlayLevel,
            int midCampaignLevel,
            int midCampaignStreak,
            int jokerBarLevel,
            int heldJokers,
            int livesMissing,
            string refusedName,
            float timeBonusShotFraction,
            float rocketFlightShotFraction,
            float rocketImpactShotFraction,
            float broomShotFraction)
        {
            Width = width;
            Height = height;
            GameViewEntryName = gameViewEntryName ?? string.Empty;
            TimeoutSeconds = timeoutSeconds;
            SettleFrames = settleFrames;
            ScreensFolder = screensFolder ?? string.Empty;
            BoardLevels = boardLevels ?? Array.Empty<int>();
            FreePlayLevel = freePlayLevel;
            MidCampaignLevel = midCampaignLevel;
            MidCampaignStreak = midCampaignStreak;
            JokerBarLevel = jokerBarLevel;
            HeldJokers = heldJokers;
            LivesMissing = livesMissing;
            RefusedName = refusedName;
            TimeBonusShotFraction = timeBonusShotFraction;
            RocketFlightShotFraction = rocketFlightShotFraction;
            RocketImpactShotFraction = rocketImpactShotFraction;
            BroomShotFraction = broomShotFraction;
        }

        /// <summary>The Game view's width in pixels, and every image's.</summary>
        public int Width { get; }

        /// <summary>The Game view's height in pixels, and every image's.</summary>
        public int Height { get; }

        /// <summary>The name of the Game view's custom resolution entry the run sets.</summary>
        public string GameViewEntryName { get; }

        /// <summary>How long, in seconds of the Editor in front, the run waits for a state before skipping its scenario.</summary>
        public float TimeoutSeconds { get; }

        /// <summary>Frames waited after every motion, before a shot.</summary>
        public int SettleFrames { get; }

        /// <summary>The folder latest/ and previous/ are kept in, relative to the project folder.</summary>
        public string ScreensFolder { get; }

        /// <summary>The campaign levels whose board is shot at the start, cards closed.</summary>
        public IReadOnlyList<int> BoardLevels { get; }

        /// <summary>The level shot in free play, with the held block and the timer warning.</summary>
        public int FreePlayLevel { get; }

        /// <summary>The campaign level of Home mid-campaign and of the level's panels and confirmations.</summary>
        public int MidCampaignLevel { get; }

        /// <summary>The win streak of Home mid-campaign and of the panels with a streak at risk.</summary>
        public int MidCampaignStreak { get; }

        /// <summary>A campaign level at which every joker is unlocked: the joker bar's shots.</summary>
        public int JokerBarLevel { get; }

        /// <summary>How many of each joker the joker bar's "with counts" save holds.</summary>
        public int HeldJokers { get; }

        /// <summary>How many lives below the cap the "not full" saves hold.</summary>
        public int LivesMissing { get; }

        /// <summary>A name the name rule refuses, typed into Profile.</summary>
        public string RefusedName { get; }

        /// <summary>How far into the Clock's rising "+N", as a fraction of its duration, its shot is taken.</summary>
        public float TimeBonusShotFraction { get; }

        /// <summary>How far into a Rocket's flight, as a fraction of its duration, its shot is taken.</summary>
        public float RocketFlightShotFraction { get; }

        /// <summary>How far into the ring a Rocket's impact opens, as a fraction of its duration, the impact's shot is taken.</summary>
        public float RocketImpactShotFraction { get; }

        /// <summary>How far into a Broom's sweep, as a fraction of its duration, its shot is taken.</summary>
        public float BroomShotFraction { get; }

        /// <summary>
        /// What makes these choices unusable for <paramref name="data"/> and
        /// <paramref name="rules"/>, each naming the field at fault; empty
        /// when there is nothing.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> or <paramref name="rules"/> is null.</exception>
        public IReadOnlyList<string> Problems(CaptureGameData data, MetaRules rules)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var problems = new List<string>();
            RequirePositive(problems, Width, "Width");
            RequirePositive(problems, Height, "Height");
            RequirePositive(problems, SettleFrames, "Settle Frames");
            RequirePositive(problems, HeldJokers, "Held Jokers");
            if (!(TimeoutSeconds > 0f))
            {
                problems.Add($"Timeout Seconds is {Text(TimeoutSeconds)}; it must be above 0.");
            }

            RequireFraction(problems, TimeBonusShotFraction, "Time Bonus Shot Fraction");
            RequireFraction(problems, RocketFlightShotFraction, "Rocket Flight Shot Fraction");
            RequireFraction(problems, RocketImpactShotFraction, "Rocket Impact Shot Fraction");
            RequireFraction(problems, BroomShotFraction, "Broom Shot Fraction");

            if (string.IsNullOrWhiteSpace(GameViewEntryName))
            {
                problems.Add("Game View Entry Name is empty.");
            }

            if (string.IsNullOrWhiteSpace(ScreensFolder))
            {
                problems.Add("Screens Folder is empty.");
            }

            if (MidCampaignStreak < 0)
            {
                problems.Add($"Mid Campaign Streak is {MidCampaignStreak}; it may not be negative.");
            }

            if (BoardLevels.Count == 0)
            {
                problems.Add("Board Levels is empty.");
            }

            for (var i = 0; i < BoardLevels.Count; i++)
            {
                RequireLevel(problems, data, BoardLevels[i], $"Board Levels entry {i}");
            }

            RequireLevel(problems, data, FreePlayLevel, "Free Play Level");
            RequireLevel(problems, data, MidCampaignLevel, "Mid Campaign Level");
            RequireLevel(problems, data, JokerBarLevel, "Joker Bar Level");

            foreach (var kind in CaptureGameData.JokerKinds)
            {
                if (!rules.IsJokerUnlocked(kind, JokerBarLevel - 1))
                {
                    problems.Add($"Joker Bar Level is {JokerBarLevel}, but the {kind} unlocks at level {rules.JokerUnlockLevel(kind)}; it must be a level at which every joker is unlocked.");
                }
            }

            if (FirstJokerUnlockedAt(rules, MidCampaignLevel) == null)
            {
                problems.Add($"Mid Campaign Level is {MidCampaignLevel}, at which no joker is unlocked; the level's Not Enough Gold panel needs one.");
            }

            if (LivesMissing < 1 || LivesMissing > rules.LifeCap)
            {
                problems.Add($"Lives Missing is {LivesMissing}; it must be from 1 to the life cap, {rules.LifeCap}.");
            }

            if (PlayerProfile.TryNormalizeName(RefusedName, out _))
            {
                problems.Add($"Refused Name '{RefusedName}' is accepted by the name rule; it must be a name the rule refuses.");
            }

            return problems;
        }

        /// <summary>The first joker, in kind order, unlocked at campaign level <paramref name="level"/>; null when none is.</summary>
        public static JokerKind? FirstJokerUnlockedAt(MetaRules rules, int level)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            foreach (var kind in CaptureGameData.JokerKinds)
            {
                if (level >= 1 && rules.IsJokerUnlocked(kind, level - 1))
                {
                    return kind;
                }
            }

            return null;
        }

        private static void RequirePositive(List<string> problems, int value, string field)
        {
            if (value <= 0)
            {
                problems.Add($"{field} is {value}; it must be above 0.");
            }
        }

        private static void RequireFraction(List<string> problems, float value, string field)
        {
            if (!(value >= 0f && value < 1f))
            {
                problems.Add($"{field} is {Text(value)}; it must be from 0 up to, not including, 1.");
            }
        }

        private static void RequireLevel(List<string> problems, CaptureGameData data, int level, string field)
        {
            if (level < 1 || level > data.LevelCount)
            {
                problems.Add($"{field} is {level}; the campaign has levels 1 to {data.LevelCount}.");
            }
        }

        private static string Text(float value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
