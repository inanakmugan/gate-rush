using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Serialization;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// One save a capture scenario starts from: a campaign position and what
    /// differs from a new player there. Immutable; each <c>With</c> gives a
    /// new seed. <see cref="ToSaveData"/> builds real <see cref="SaveData"/>
    /// from the game's rules, never hand-written JSON.
    /// </summary>
    public sealed class CaptureSeed
    {
        private CaptureSeed(string name, int position, int? gold, int streak, int livesMissing, int heldJokers)
        {
            Name = name;
            Position = position;
            Gold = gold;
            Streak = streak;
            LivesMissing = livesMissing;
            HeldJokers = heldJokers;
        }

        /// <summary>What the seed is for, in messages.</summary>
        public string Name { get; }

        /// <summary>The 0-based campaign position; the levels before it are completed.</summary>
        public int Position { get; }

        /// <summary>The gold balance; null for the rules' starting gold.</summary>
        public int? Gold { get; }

        /// <summary>The win streak, and the best one.</summary>
        public int Streak { get; }

        /// <summary>Lives below the cap; 0 for full lives.</summary>
        public int LivesMissing { get; }

        /// <summary>How many of each joker are held.</summary>
        public int HeldJokers { get; }

        /// <summary>A new player moved on to <paramref name="position"/>.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="position"/> is negative.</exception>
        public static CaptureSeed At(string name, int position)
        {
            if (position < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "A campaign position may not be negative.");
            }

            return new CaptureSeed(name, position, null, 0, 0, 0);
        }

        /// <summary>This seed with <paramref name="gold"/> gold.</summary>
        public CaptureSeed WithGold(int gold) => new CaptureSeed(Name, Position, gold, Streak, LivesMissing, HeldJokers);

        /// <summary>This seed with a win streak of <paramref name="streak"/>.</summary>
        public CaptureSeed WithStreak(int streak) => new CaptureSeed(Name, Position, Gold, streak, LivesMissing, HeldJokers);

        /// <summary>This seed with <paramref name="missing"/> lives below the cap.</summary>
        public CaptureSeed WithLivesMissing(int missing) => new CaptureSeed(Name, Position, Gold, Streak, missing, HeldJokers);

        /// <summary>This seed holding <paramref name="count"/> of each joker.</summary>
        public CaptureSeed WithJokers(int count) => new CaptureSeed(Name, Position, Gold, Streak, LivesMissing, count);

        /// <summary>
        /// The save: the levels before <see cref="Position"/> completed (of
        /// <paramref name="levelIds"/>), sound and haptics on, the default
        /// profile, and, when lives are missing, the wait for the next one
        /// started at <paramref name="nowUtc"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="rules"/> or <paramref name="levelIds"/> is null.</exception>
        public SaveData ToSaveData(MetaRules rules, IReadOnlyList<int> levelIds, DateTime nowUtc)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (levelIds == null)
            {
                throw new ArgumentNullException(nameof(levelIds));
            }

            var completed = new List<int>();
            for (var i = 0; i < Math.Min(Position, levelIds.Count); i++)
            {
                completed.Add(levelIds[i]);
            }

            var lives = LivesMissing <= 0
                ? Lives.Full(rules)
                : new Lives(rules, Math.Max(0, rules.LifeCap - LivesMissing), DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc));
            return new SaveData(
                CompletedLevels.Of(completed),
                new SoundSetting(),
                new Wallet(Gold ?? rules.StartingGold, 0),
                lives,
                new JokerInventory(HeldJokers, HeldJokers, HeldJokers),
                new WinStreak(Streak, Streak),
                new CampaignProgress(Position),
                PlayerProfile.Starting(rules),
                new HapticsSetting());
        }
    }

    /// <summary>
    /// Every save the capture run starts a scenario from, built from the
    /// settings, the game's data and its rules, and encoded with the game's
    /// own <see cref="JsonSaveCodec"/>.
    /// </summary>
    public sealed class CaptureSeedBook
    {
        private readonly CaptureChoices choices;
        private readonly CaptureGameData data;
        private readonly MetaRules rules;
        private readonly JsonSaveCodec codec = new JsonSaveCodec();

        /// <summary>The seeds for <paramref name="choices"/>, <paramref name="data"/> and <paramref name="rules"/>.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public CaptureSeedBook(CaptureChoices choices, CaptureGameData data, MetaRules rules)
        {
            this.choices = choices ?? throw new ArgumentNullException(nameof(choices));
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        /// <summary>A player who has never played.</summary>
        public CaptureSeed NewPlayer => CaptureSeed.At("a new player", 0);

        /// <summary>At Mid Campaign Level, with the mid-campaign streak.</summary>
        public CaptureSeed MidCampaign => CampaignAt(choices.MidCampaignLevel).WithStreak(choices.MidCampaignStreak);

        /// <summary>At Mid Campaign Level with no streak, no gold and no joker: the panels and Not Enough Gold.</summary>
        public CaptureSeed PanelsNoStreak => CampaignAt(choices.MidCampaignLevel).WithGold(0);

        /// <summary>At Mid Campaign Level with the mid-campaign streak: the confirmations with a streak at risk.</summary>
        public CaptureSeed PanelsStreak => CampaignAt(choices.MidCampaignLevel).WithStreak(choices.MidCampaignStreak);

        /// <summary>Past the last level: the campaign finished.</summary>
        public CaptureSeed Finished => CaptureSeed.At("the campaign finished", data.LevelCount);

        /// <summary>At Joker Bar Level with lives missing: the Store unlocked and Lives not full.</summary>
        public CaptureSeed LivesNotFull => CampaignAt(choices.JokerBarLevel).WithLivesMissing(choices.LivesMissing);

        /// <summary>With no life left.</summary>
        public CaptureSeed NoLives => CampaignAt(choices.MidCampaignLevel).WithLivesMissing(rules.LifeCap);

        /// <summary>At Joker Bar Level holding Held Jokers of each.</summary>
        public CaptureSeed JokersHeld => CampaignAt(choices.JokerBarLevel).WithJokers(choices.HeldJokers);

        /// <summary>At Joker Bar Level with no joker and gold for the dearest one, so the prices show.</summary>
        public CaptureSeed JokersPriced => CampaignAt(choices.JokerBarLevel).WithGold(DearestJokerPrice());

        /// <summary>At Joker Bar Level with no gold: the Store's Not Enough Gold and the purchases.</summary>
        public CaptureSeed NoGold => CampaignAt(choices.JokerBarLevel).WithGold(0);

        /// <summary>With the streak of the first streak reward; a new player's when there is none.</summary>
        public CaptureSeed StreakReward =>
            rules.StreakRewards.Count > 0 ? NewPlayer.WithStreak(rules.StreakRewards[0].Wins) : NewPlayer;

        /// <summary>A new player with the streak of the last streak reward, every marker collected; a new player's when there is none.</summary>
        public CaptureSeed StreakAllCollected =>
            rules.StreakRewards.Count > 0 ? NewPlayer.WithStreak(LastRewardWins()) : NewPlayer;

        /// <summary>A new player with one win more than the last streak reward needs; a new player's when there is none.</summary>
        public CaptureSeed StreakPastLast =>
            rules.StreakRewards.Count > 0 ? NewPlayer.WithStreak(LastRewardWins() + 1) : NewPlayer;

        /// <summary>At campaign level <paramref name="level"/>: its Play starts it.</summary>
        public CaptureSeed CampaignAt(int level) => CaptureSeed.At($"campaign level {level}", Math.Max(0, level - 1));

        /// <summary>Every seed the run can use, each campaign level's included.</summary>
        public IReadOnlyList<CaptureSeed> All()
        {
            var all = new List<CaptureSeed>
            {
                NewPlayer, MidCampaign, PanelsNoStreak, PanelsStreak, Finished, LivesNotFull, NoLives, JokersHeld,
                JokersPriced, NoGold, StreakReward, StreakAllCollected, StreakPastLast
            };
            for (var level = 1; level <= data.LevelCount; level++)
            {
                all.Add(CampaignAt(level));
            }

            return all;
        }

        /// <summary>The save of <paramref name="seed"/> at <paramref name="nowUtc"/>.</summary>
        public SaveData ToSaveData(CaptureSeed seed, DateTime nowUtc) =>
            (seed ?? throw new ArgumentNullException(nameof(seed))).ToSaveData(rules, data.LevelIds, nowUtc);

        /// <summary>The save text of <paramref name="seed"/> at <paramref name="nowUtc"/>, as the game writes it.</summary>
        public string Encode(CaptureSeed seed, DateTime nowUtc) => codec.Encode(ToSaveData(seed, nowUtc));

        // The wins of the reward that needs the most: the last marker's.
        private int LastRewardWins()
        {
            var most = 0;
            foreach (var reward in rules.StreakRewards)
            {
                most = Math.Max(most, reward.Wins);
            }

            return most;
        }

        private int DearestJokerPrice()
        {
            var dearest = 0;
            foreach (var kind in CaptureGameData.JokerKinds)
            {
                dearest = Math.Max(dearest, rules.JokerPrice(kind));
            }

            return dearest;
        }
    }
}
