using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GateRush.Meta;
using GateRush.Runtime;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Every image of Gate Rush > Dev > Capture All Screens, in index order, built
    /// from the game's data and the settings: the paintings from UiConfig's
    /// backgrounds, one card per mechanic from the first level that
    /// introduces it, one per joker from its unlock level, and the boards of
    /// those levels. Names are lower_snake_case with a two-digit group and
    /// order prefix; a derived list shares one prefix, and each image's suffix
    /// comes from the data (a level number padded to the campaign's width, or
    /// an enum name), so adding a painting, a mechanic or a joker adds an
    /// image and leaves every other name as it was. An image the data cannot
    /// give is in <see cref="Skipped"/> from the start, with the reason.
    /// </summary>
    public sealed class CaptureShotList
    {
        /// <summary>Home for a new player.</summary>
        public const string HomeNewPlayer = "01_01_home_new_player";

        /// <summary>Home mid-campaign, with a win streak.</summary>
        public const string HomeMidCampaign = "01_02_home_mid_campaign_streak";

        /// <summary>Home with the campaign finished.</summary>
        public const string HomeFinished = "01_04_home_campaign_finished";

        /// <summary>Home with the streak at the last reward's wins: every marker collected.</summary>
        public const string HomeStreakAllCollected = "01_05_home_streak_all_collected";

        /// <summary>Home with the streak past the last reward: the track full.</summary>
        public const string HomeStreakPastLast = "01_06_home_streak_past_last";

        /// <summary>The Store at its top.</summary>
        public const string StoreTop = "02_01_store_top";

        /// <summary>The Store scrolled to its end.</summary>
        public const string StoreEnd = "02_02_store_end";

        /// <summary>The Store with every joker unlocked and the lives not full.</summary>
        public const string StoreUnlocked = "02_03_store_jokers_unlocked_lives_not_full";

        /// <summary>The Leaderboard at its top.</summary>
        public const string LeaderboardTop = "03_01_leaderboard_top";

        /// <summary>The Ranks list scrolled to its end, the player's fixed row under it.</summary>
        public const string LeaderboardPlayer = "03_02_leaderboard_player_row";

        /// <summary>Settings.</summary>
        public const string Settings = "04_01_settings";

        /// <summary>The privacy text over Settings.</summary>
        public const string Privacy = "04_02_privacy";

        /// <summary>Levels over Settings.</summary>
        public const string Levels = "04_03_levels";

        /// <summary>Lives, not full.</summary>
        public const string LivesNotFull = "04_04_lives_not_full";

        /// <summary>Lives, full.</summary>
        public const string LivesFull = "04_05_lives_full";

        /// <summary>Lives, opened by Play with no life left.</summary>
        public const string LivesNone = "04_06_lives_none_after_play";

        /// <summary>Win Streak.</summary>
        public const string WinStreak = "04_07_win_streak";

        /// <summary>Profile.</summary>
        public const string Profile = "04_08_profile";

        /// <summary>Profile after a refused name.</summary>
        public const string NameRefused = "04_09_profile_name_refused";

        /// <summary>Streak Reward.</summary>
        public const string StreakReward = "04_10_streak_reward";

        /// <summary>Not Enough Gold over the Store.</summary>
        public const string NotEnoughGold = "04_11_not_enough_gold";

        /// <summary>The test purchase sheet over the Store.</summary>
        public const string TestPurchase = "04_12_test_purchase";

        /// <summary>A purchase that failed, over the Store.</summary>
        public const string PurchaseFailed = "04_13_purchase_failed";

        /// <summary>End of Content.</summary>
        public const string EndOfContent = "04_14_end_of_content";

        /// <summary>Settings with the sound on and the haptics switched off: both switch looks.</summary>
        public const string SettingsSwitchOff = "04_15_settings_haptics_off";

        /// <summary>
        /// Levels mid-campaign: played levels, the current one and, past it,
        /// levels the capture alone shows locked — the game never locks one.
        /// </summary>
        public const string LevelsMidCampaign = "04_16_levels_played_current_locked";

        /// <summary>The joker bar with every joker locked.</summary>
        public const string JokersLocked = "06_01_joker_bar_locked";

        /// <summary>The joker bar unlocked, with counts.</summary>
        public const string JokersCounts = "06_02_joker_bar_unlocked_counts";

        /// <summary>The joker bar with none left, showing the prices.</summary>
        public const string JokersPrices = "06_03_joker_bar_none_left_price";

        /// <summary>The joker bar with the Rocket selected.</summary>
        public const string RocketSelected = "06_04_joker_bar_rocket_selected";

        /// <summary>The joker bar with a joker marked as new.</summary>
        public const string JokerMarked = "06_05_joker_bar_marked_new";

        /// <summary>A Rocket on its way from its button to a block.</summary>
        public const string RocketInFlight = "06_06_rocket_in_flight";

        /// <summary>A Rocket's impact, its ring open.</summary>
        public const string RocketImpact = "06_07_rocket_impact";

        /// <summary>A Broom halfway across the board.</summary>
        public const string BroomHalfway = "06_08_broom_halfway";

        /// <summary>A block being held, lifted with its outline.</summary>
        public const string BlockHeld = "07_01_block_held";

        /// <summary>The timer below its warning threshold.</summary>
        public const string TimerWarning = "07_02_timer_warning";

        /// <summary>The seconds a Clock adds, rising beside the timer.</summary>
        public const string TimeBonus = "07_03_time_bonus_clock";

        /// <summary>A campaign win.</summary>
        public const string WinCampaign = "09_01_win_campaign";

        /// <summary>The last campaign level's win, with the closing message.</summary>
        public const string WinLast = "09_02_win_campaign_last";

        /// <summary>A free play win.</summary>
        public const string WinFreePlay = "09_03_win_free_play";

        /// <summary>A campaign loss, with the lost life.</summary>
        public const string LossCampaign = "09_04_loss_campaign";

        /// <summary>A free play loss.</summary>
        public const string LossFreePlay = "09_05_loss_free_play";

        /// <summary>The leave confirmation, no streak at risk.</summary>
        public const string ConfirmLeave = "09_06_confirm_leave";

        /// <summary>The leave confirmation with a streak at risk.</summary>
        public const string ConfirmLeaveStreak = "09_07_confirm_leave_streak";

        /// <summary>The restart confirmation, no streak at risk.</summary>
        public const string ConfirmRestart = "09_08_confirm_restart";

        /// <summary>The restart confirmation with a streak at risk.</summary>
        public const string ConfirmRestartStreak = "09_09_confirm_restart_streak";

        /// <summary>Not Enough Gold in a level.</summary>
        public const string LevelNotEnoughGold = "09_10_not_enough_gold";

        /// <summary>The gold packs in a level.</summary>
        public const string LevelGoldPacks = "09_11_gold_packs";

        /// <summary>The test purchase sheet in a level.</summary>
        public const string LevelTestPurchase = "09_12_test_purchase";

        /// <summary>A purchase that failed, in a level.</summary>
        public const string LevelPurchaseFailed = "09_13_purchase_failed";

        private const string PaintingPrefix = "01_03_home_painting_level_";
        private const string BoardCampaignPrefix = "05_01_board_campaign_level_";
        private const string BoardFreePlayPrefix = "05_02_board_free_play_level_";
        private const string BoardIntroductionPrefix = "05_03_board_introduction_level_";
        private const string MechanicCardPrefix = "08_01_card_mechanic_";
        private const string JokerCardPrefix = "08_02_card_joker_";

        private readonly List<CaptureShot> shots = new List<CaptureShot>();
        private readonly List<SkippedCapture> skipped = new List<SkippedCapture>();
        private readonly List<CaptureCardLevel> cardLevels = new List<CaptureCardLevel>();
        private readonly List<int> paintingLevels = new List<int>();
        private readonly Dictionary<string, CaptureShot> byName = new Dictionary<string, CaptureShot>(StringComparer.Ordinal);
        private readonly string levelFormat;

        private CaptureShotList(int levelCount)
        {
            levelFormat = "D" + levelCount.ToString(CultureInfo.InvariantCulture).Length.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Every image the run tries, in index order.</summary>
        public IReadOnlyList<CaptureShot> Shots => shots;

        /// <summary>Images the data cannot give, with the reason, known before the run.</summary>
        public IReadOnlyList<SkippedCapture> Skipped => skipped;

        /// <summary>The levels whose introduction cards are shot, in level order.</summary>
        public IReadOnlyList<CaptureCardLevel> CardLevels => cardLevels;

        /// <summary>The start levels of the paintings that are shot.</summary>
        public IReadOnlyList<int> PaintingLevels => paintingLevels;

        /// <summary>The image named <paramref name="name"/>; null when there is none.</summary>
        public CaptureShot Find(string name) => name != null && byName.TryGetValue(name, out var shot) ? shot : null;

        /// <summary>Home with the painting that starts at <paramref name="level"/>.</summary>
        public string HomePainting(int level) => PaintingPrefix + Pad(level);

        /// <summary>Campaign level <paramref name="level"/>'s board at its start.</summary>
        public string BoardCampaign(int level) => BoardCampaignPrefix + Pad(level);

        /// <summary>Level <paramref name="level"/>'s board in free play.</summary>
        public string BoardFreePlay(int level) => BoardFreePlayPrefix + Pad(level);

        /// <summary>The board of <paramref name="level"/>, which introduces a mechanic or a joker.</summary>
        public string BoardIntroduction(int level) => BoardIntroductionPrefix + Pad(level);

        /// <summary>The introduction card of <paramref name="mechanic"/>.</summary>
        public static string MechanicCard(LevelMechanic mechanic) => MechanicCardPrefix + SnakeCase(mechanic.ToString());

        /// <summary>The New Joker card of <paramref name="kind"/>.</summary>
        public static string JokerCard(JokerKind kind) => JokerCardPrefix + SnakeCase(kind.ToString());

        /// <summary>"HowToPlay" as "how_to_play".</summary>
        public static string SnakeCase(string name)
        {
            var built = new StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (char.IsUpper(c) && i > 0)
                {
                    built.Append('_');
                }

                built.Append(char.ToLowerInvariant(c));
            }

            return built.ToString();
        }

        /// <summary>The list for <paramref name="data"/> and <paramref name="choices"/>.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> or <paramref name="choices"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Two images would share a name.</exception>
        public static CaptureShotList Build(CaptureGameData data, CaptureChoices choices)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (choices == null)
            {
                throw new ArgumentNullException(nameof(choices));
            }

            var list = new CaptureShotList(data.LevelCount);
            list.AddFrontEnd(data, choices);
            list.AddLevels(data, choices);
            return list;
        }

        private void AddFrontEnd(CaptureGameData data, CaptureChoices choices)
        {
            Add(HomeNewPlayer, CaptureScene.FrontEnd, 0, "Home for a new player");
            Add(HomeMidCampaign, CaptureScene.FrontEnd, choices.MidCampaignLevel, "Home mid-campaign, with a win streak");
            foreach (var start in data.PaintingStartLevels)
            {
                var name = HomePainting(start);
                if (start < 1 || start > data.LevelCount)
                {
                    skipped.Add(new SkippedCapture(name, $"the painting starts at level {start}, outside the campaign's levels 1 to {data.LevelCount}"));
                }
                else if (byName.ContainsKey(name))
                {
                    skipped.Add(new SkippedCapture(name + "_again", $"a second painting also starts at level {start}"));
                }
                else
                {
                    Add(name, CaptureScene.FrontEnd, start, $"Home with the painting that starts at level {start}");
                    paintingLevels.Add(start);
                }
            }

            Add(HomeFinished, CaptureScene.FrontEnd, 0, "Home with the campaign finished");
            Add(HomeStreakAllCollected, CaptureScene.FrontEnd, 0, "Home with every streak marker collected");
            Add(HomeStreakPastLast, CaptureScene.FrontEnd, 0, "Home with the streak past the last marker");
            Add(StoreTop, CaptureScene.FrontEnd, 0, "The Store at its top");
            Add(StoreEnd, CaptureScene.FrontEnd, 0, "The Store scrolled to its end");
            Add(StoreUnlocked, CaptureScene.FrontEnd, 0, "The Store with every joker unlocked and the lives not full");
            Add(LeaderboardTop, CaptureScene.FrontEnd, 0, "The Leaderboard at its top");
            Add(LeaderboardPlayer, CaptureScene.FrontEnd, 0, "The Ranks list scrolled to its end, the player's row fixed under it");
            Add(Settings, CaptureScene.FrontEnd, 0, "Settings");
            Add(Privacy, CaptureScene.FrontEnd, 0, "The privacy text over Settings");
            Add(Levels, CaptureScene.FrontEnd, 0, "Levels over Settings");
            Add(SettingsSwitchOff, CaptureScene.FrontEnd, 0, "Settings with the sound on and the haptics off");
            Add(
                LevelsMidCampaign, CaptureScene.FrontEnd, choices.MidCampaignLevel,
                "Levels mid-campaign: played, current and, shown by the capture alone, locked");
            Add(LivesNotFull, CaptureScene.FrontEnd, 0, "Lives, not full");
            Add(LivesFull, CaptureScene.FrontEnd, 0, "Lives, full");
            Add(LivesNone, CaptureScene.FrontEnd, 0, "Lives, opened by Play with no life left");
            Add(WinStreak, CaptureScene.FrontEnd, 0, "Win Streak");
            Add(Profile, CaptureScene.FrontEnd, 0, "Profile");
            Add(NameRefused, CaptureScene.FrontEnd, 0, "Profile after a refused name");
            Add(StreakReward, CaptureScene.FrontEnd, 0, "Streak Reward");
            Add(NotEnoughGold, CaptureScene.FrontEnd, 0, "Not Enough Gold over the Store");
            Add(TestPurchase, CaptureScene.FrontEnd, 0, "The test purchase sheet over the Store");
            Add(PurchaseFailed, CaptureScene.FrontEnd, 0, "A purchase that failed, over the Store");
            Add(EndOfContent, CaptureScene.FrontEnd, 0, "End of Content, opened by Play with the campaign finished");
        }

        private void AddLevels(CaptureGameData data, CaptureChoices choices)
        {
            var isBoardLevel = new HashSet<int>(choices.BoardLevels);
            foreach (var level in choices.BoardLevels)
            {
                if (!byName.ContainsKey(BoardCampaign(level)))
                {
                    Add(BoardCampaign(level), CaptureScene.Level, level, $"Campaign level {level} at its start, cards closed");
                }
            }

            Add(BoardFreePlay(choices.FreePlayLevel), CaptureScene.Level, choices.FreePlayLevel, $"Level {choices.FreePlayLevel} in free play at its start, cards closed");

            BuildCardLevels(data, isBoardLevel);
            foreach (var card in cardLevels)
            {
                if (card.BoardShot != null)
                {
                    Add(card.BoardShot, CaptureScene.Level, card.Level, $"Campaign level {card.Level}, which introduces something, at its start, cards closed");
                }
            }

            AddJokerBar(data, choices);

            Add(BlockHeld, CaptureScene.Level, choices.FreePlayLevel, "A block held, lifted with its outline");
            Add(TimerWarning, CaptureScene.Level, choices.FreePlayLevel, "The timer below its warning threshold");
            Add(TimeBonus, CaptureScene.Level, choices.JokerBarLevel, "The seconds a Clock adds, rising beside the timer");

            foreach (var mechanic in CaptureGameData.Mechanics)
            {
                var level = LevelOfCard(mechanic);
                if (level == 0)
                {
                    skipped.Add(new SkippedCapture(MechanicCard(mechanic), "no campaign level contains this mechanic"));
                }
                else
                {
                    Add(MechanicCard(mechanic), CaptureScene.Level, level, $"The introduction card of {mechanic}");
                }
            }

            foreach (var kind in CaptureGameData.JokerKinds)
            {
                var level = data.JokerUnlockLevels[kind];
                if (level < 1 || level > data.LevelCount)
                {
                    skipped.Add(new SkippedCapture(JokerCard(kind), $"the {kind} unlocks at level {level}, outside the campaign's levels 1 to {data.LevelCount}"));
                }
                else
                {
                    Add(JokerCard(kind), CaptureScene.Level, level, $"The New Joker card of the {kind}");
                }
            }

            var mid = choices.MidCampaignLevel;
            Add(WinCampaign, CaptureScene.Level, mid, "A campaign win with its gold");
            Add(WinLast, CaptureScene.Level, data.LevelCount, "The last campaign level's win, with the closing message");
            Add(WinFreePlay, CaptureScene.Level, choices.FreePlayLevel, "A free play win");
            Add(LossCampaign, CaptureScene.Level, mid, "A campaign loss, with the lost life");
            Add(LossFreePlay, CaptureScene.Level, choices.FreePlayLevel, "A free play loss");
            Add(ConfirmLeave, CaptureScene.Level, mid, "The leave confirmation, no streak at risk");
            Add(ConfirmLeaveStreak, CaptureScene.Level, mid, "The leave confirmation with a streak at risk");
            Add(ConfirmRestart, CaptureScene.Level, mid, "The restart confirmation, no streak at risk");
            Add(ConfirmRestartStreak, CaptureScene.Level, mid, "The restart confirmation with a streak at risk");
            Add(LevelNotEnoughGold, CaptureScene.Level, mid, "Not Enough Gold over the level");
            Add(LevelGoldPacks, CaptureScene.Level, mid, "The gold packs over the level");
            Add(LevelTestPurchase, CaptureScene.Level, mid, "The test purchase sheet over the level");
            Add(LevelPurchaseFailed, CaptureScene.Level, mid, "A purchase that failed, over the level");

            shots.Sort(CompareByName);
        }

        private void AddJokerBar(CaptureGameData data, CaptureChoices choices)
        {
            var unlockedFromStart = new List<string>();
            foreach (var kind in CaptureGameData.JokerKinds)
            {
                if (data.JokerUnlockLevels[kind] <= 1)
                {
                    unlockedFromStart.Add(kind.ToString());
                }
            }

            if (unlockedFromStart.Count > 0)
            {
                skipped.Add(new SkippedCapture(JokersLocked, $"{string.Join(", ", unlockedFromStart)} unlocked from level 1, so no level shows every joker locked"));
            }
            else
            {
                Add(JokersLocked, CaptureScene.Level, 1, "The joker bar with every joker locked");
            }

            Add(JokersCounts, CaptureScene.Level, choices.JokerBarLevel, "The joker bar unlocked, with counts");
            Add(JokersPrices, CaptureScene.Level, choices.JokerBarLevel, "The joker bar with none left, showing the prices");
            Add(RocketSelected, CaptureScene.Level, choices.JokerBarLevel, "The joker bar with the Rocket selected");
            Add(RocketInFlight, CaptureScene.Level, choices.JokerBarLevel, "A Rocket on its way from its button to a block");
            Add(RocketImpact, CaptureScene.Level, choices.JokerBarLevel, "A Rocket's impact, its ring open");
            Add(BroomHalfway, CaptureScene.Level, choices.JokerBarLevel, "A Broom crossing the board");

            CaptureCardLevel marked = null;
            foreach (var card in cardLevels)
            {
                if (card.Jokers.Count > 0)
                {
                    marked = card;
                    break;
                }
            }

            if (marked == null)
            {
                skipped.Add(new SkippedCapture(JokerMarked, "no joker unlocks at a campaign level"));
            }
            else
            {
                marked.IsMarkedJokerLevel = true;
                Add(JokerMarked, CaptureScene.Level, marked.Level, "The joker bar with a joker marked as new");
            }
        }

        private void BuildCardLevels(CaptureGameData data, HashSet<int> isBoardLevel)
        {
            for (var position = 0; position < data.LevelCount; position++)
            {
                var level = position + 1;
                var mechanics = LevelMechanics.IntroducedBy(data.MechanicsInOrder, position);
                var jokers = new List<JokerKind>();
                foreach (var kind in CaptureGameData.JokerKinds)
                {
                    if (data.JokerUnlockLevels[kind] == level)
                    {
                        jokers.Add(kind);
                    }
                }

                if (mechanics.Count == 0 && jokers.Count == 0)
                {
                    continue;
                }

                var cards = new List<string>(mechanics.Count + jokers.Count);
                foreach (var mechanic in mechanics)
                {
                    cards.Add(MechanicCard(mechanic));
                }

                foreach (var kind in jokers)
                {
                    cards.Add(JokerCard(kind));
                }

                var board = isBoardLevel.Contains(level) ? null : BoardIntroduction(level);
                cardLevels.Add(new CaptureCardLevel(level, mechanics, jokers, cards, board));
            }
        }

        private int LevelOfCard(LevelMechanic mechanic)
        {
            foreach (var card in cardLevels)
            {
                foreach (var shown in card.Mechanics)
                {
                    if (shown == mechanic)
                    {
                        return card.Level;
                    }
                }
            }

            return 0;
        }

        private void Add(string name, CaptureScene scene, int level, string state)
        {
            if (byName.ContainsKey(name))
            {
                throw new InvalidOperationException($"Two capture images are named {name}.");
            }

            var shot = new CaptureShot(name, scene, Math.Max(0, level), state);
            shots.Add(shot);
            byName.Add(name, shot);
        }

        private string Pad(int level) => level.ToString(levelFormat, CultureInfo.InvariantCulture);

        private static int CompareByName(CaptureShot a, CaptureShot b) => string.CompareOrdinal(a.Name, b.Name);
    }

    /// <summary>A campaign level that shows introduction cards, and what the run shoots there.</summary>
    public sealed class CaptureCardLevel
    {
        /// <summary>A card level.</summary>
        public CaptureCardLevel(
            int level, IReadOnlyList<LevelMechanic> mechanics, IReadOnlyList<JokerKind> jokers, IReadOnlyList<string> cardShots, string boardShot)
        {
            Level = level;
            Mechanics = mechanics;
            Jokers = jokers;
            CardShots = cardShots;
            BoardShot = boardShot;
        }

        /// <summary>The campaign level, counted from 1.</summary>
        public int Level { get; }

        /// <summary>The mechanics it introduces, in card order.</summary>
        public IReadOnlyList<LevelMechanic> Mechanics { get; }

        /// <summary>The jokers it unlocks, in card order, after the mechanics.</summary>
        public IReadOnlyList<JokerKind> Jokers { get; }

        /// <summary>The image of each card, in the order the level shows them.</summary>
        public IReadOnlyList<string> CardShots { get; }

        /// <summary>The image of its board once the cards are closed; null when Board Levels already shoots it.</summary>
        public string BoardShot { get; }

        /// <summary>True for the first level that unlocks a joker: the joker bar's marked joker is shot there.</summary>
        public bool IsMarkedJokerLevel { get; internal set; }
    }
}
