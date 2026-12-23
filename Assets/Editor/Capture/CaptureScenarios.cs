using System;
using System.Collections;
using System.Collections.Generic;
using GateRush.Core;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FrontEndPaths = GateRush.Capture.Editor.CaptureParts.FrontEndPaths;
using LevelUiPaths = GateRush.Capture.Editor.CaptureParts.LevelUiPaths;
using Shots = GateRush.Capture.Editor.CaptureShotList;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The scenarios of Gate Rush > Dev > Capture All Screens: each starts from a
    /// save of its own and takes the images it names, through the game's own
    /// buttons where a path exists, and through <see cref="IFrontEnd"/> and
    /// <see cref="ILevelUi"/> with the real state types where none is quick:
    /// the result panels, a failed purchase and the streak reward.
    /// </summary>
    internal sealed partial class CaptureRunner
    {
        // The move number a joker effect's bursts are seeded with: the first
        // of a level. Not a tunable.
        private const int FirstMove = 1;

        private void BuildScenarios()
        {
            AddIfAny("Home and Settings for a new player", HomeAndSettings, Shots.HomeNewPlayer, Shots.Settings, Shots.Privacy, Shots.Levels);
            AddIfAny("Settings with a switch off", SettingsSwitchOff, Shots.SettingsSwitchOff);
            AddIfAny("Levels mid-campaign", LevelsMidCampaign, Shots.LevelsMidCampaign);
            AddIfAny("Lives, Win Streak and Profile", LivesStreakAndProfile, Shots.LivesFull, Shots.WinStreak, Shots.Profile, Shots.NameRefused);
            AddIfAny("the Store", Store, Shots.StoreTop, Shots.StoreEnd);
            AddIfAny("the Leaderboard", Leaderboard, Shots.LeaderboardTop, Shots.LeaderboardPlayer);
            AddIfAny("Home mid-campaign", () => HomeOnly(seeds.MidCampaign, Shots.HomeMidCampaign), Shots.HomeMidCampaign);
            AddIfAny(
                "Home with every streak marker collected",
                () => HomeOnly(seeds.StreakAllCollected, Shots.HomeStreakAllCollected),
                Shots.HomeStreakAllCollected);
            AddIfAny(
                "Home with the streak past the last marker",
                () => HomeOnly(seeds.StreakPastLast, Shots.HomeStreakPastLast),
                Shots.HomeStreakPastLast);
            foreach (var start in list.PaintingLevels)
            {
                var level = start;
                var name = list.HomePainting(level);
                AddIfAny($"the painting of level {level}", () => HomeOnly(seeds.CampaignAt(level), name), name);
            }

            AddIfAny("the campaign finished", Finished, Shots.HomeFinished, Shots.EndOfContent);
            AddIfAny("the Store unlocked, lives not full", StoreUnlocked, Shots.StoreUnlocked);
            AddIfAny("Lives not full", LivesNotFull, Shots.LivesNotFull);
            AddIfAny("Play with no life", NoLives, Shots.LivesNone);
            AddIfAny("the Store's purchases", StorePurchases, Shots.NotEnoughGold, Shots.TestPurchase, Shots.PurchaseFailed);
            AddIfAny("Streak Reward", StreakReward, Shots.StreakReward);

            foreach (var boardLevel in choices.BoardLevels)
            {
                var level = boardLevel;
                AddIfAny($"campaign level {level}", () => CampaignBoard(level), list.BoardCampaign(level));
            }

            AddIfAny("free play", FreePlay, list.BoardFreePlay(choices.FreePlayLevel), Shots.TimerWarning, Shots.BlockHeld);
            AddIfAny("free play panels", FreePlayPanels, Shots.WinFreePlay, Shots.LossFreePlay);
            AddIfAny("the joker bar locked", JokersLocked, Shots.JokersLocked);
            AddIfAny("jokers held", JokersHeld, Shots.JokersCounts, Shots.TimeBonus, Shots.RocketSelected);
            AddIfAny("a Rocket's flight and impact", RocketEffect, Shots.RocketInFlight, Shots.RocketImpact);
            AddIfAny("a Broom's sweep", BroomEffect, Shots.BroomHalfway);
            AddIfAny("joker prices", JokersPriced, Shots.JokersPrices);

            foreach (var cardLevel in list.CardLevels)
            {
                var card = cardLevel;
                var names = new List<string>(card.CardShots);
                if (card.IsMarkedJokerLevel)
                {
                    names.Add(Shots.JokerMarked);
                }

                if (card.BoardShot != null)
                {
                    names.Add(card.BoardShot);
                }

                AddIfAny($"the cards of level {card.Level}", () => CardLevel(card), names.ToArray());
            }

            AddIfAny(
                "the level's panels",
                Panels,
                Shots.ConfirmLeave,
                Shots.ConfirmRestart,
                Shots.WinCampaign,
                Shots.LossCampaign,
                Shots.LevelPurchaseFailed,
                Shots.LevelNotEnoughGold,
                Shots.LevelGoldPacks,
                Shots.LevelTestPurchase);
            AddIfAny("the confirmations with a streak", PanelsWithStreak, Shots.ConfirmLeaveStreak, Shots.ConfirmRestartStreak);
            AddIfAny("the last level's win", LastWin, Shots.WinLast);
        }

        // A scenario whose images the data can give; the others are already
        // listed as skipped with their reason.
        private void AddIfAny(string name, Func<IEnumerator> body, params string[] shots)
        {
            var kept = new List<string>();
            foreach (var shot in shots)
            {
                if (list.Find(shot) != null)
                {
                    kept.Add(shot);
                }
            }

            if (kept.Count > 0)
            {
                Add(name, body, kept.ToArray());
            }
        }

        // ---- front end -------------------------------------------------------

        private IEnumerator HomeAndSettings()
        {
            yield return LoadSeed(seeds.NewPlayer);
            yield return Shot(Shots.HomeNewPlayer);

            yield return Open(FrontEndButton(FrontEndPaths.SettingsButton), FrontEndPart(FrontEndPaths.Settings), "Settings");
            yield return Shot(Shots.Settings);

            var message = FrontEndPart(FrontEndPaths.Message);
            yield return Open(FrontEndButton(FrontEndPaths.PrivacyButton), message, "the privacy text");
            yield return Shot(Shots.Privacy);
            yield return Close(FrontEndButton(FrontEndPaths.MessageOk), message, "the privacy text");

            yield return Open(FrontEndButton(FrontEndPaths.LevelsButton), FrontEndPart(FrontEndPaths.Levels), "Levels");
            yield return Shot(Shots.Levels);
        }

        // The haptics switch pressed as the player would: the bootstrap's own
        // setting turns it off, and the sound stays on.
        private IEnumerator SettingsSwitchOff()
        {
            yield return LoadSeed(seeds.NewPlayer);
            yield return Open(FrontEndButton(FrontEndPaths.SettingsButton), FrontEndPart(FrontEndPaths.Settings), "Settings");
            Press(FrontEndButton(FrontEndPaths.HapticsButton));
            yield return Frames(choices.SettleFrames);
            yield return Shot(Shots.SettingsSwitchOff);
        }

        // The game never locks a level (D50), so the levels past the current
        // one are shown locked by the capture alone, and shown again as the
        // game shows them once the image is taken.
        private IEnumerator LevelsMidCampaign()
        {
            yield return LoadSeed(seeds.MidCampaign);
            yield return Open(FrontEndButton(FrontEndPaths.SettingsButton), FrontEndPart(FrontEndPaths.Settings), "Settings");
            var levels = parts.FrontEnd<LevelsOverlay>(FrontEndPaths.Levels);
            yield return Open(FrontEndButton(FrontEndPaths.LevelsButton), levels, "Levels");

            // Level n's button is at index n - 1: those after the current level's.
            var buttons = levels.Buttons;
            for (var i = choices.MidCampaignLevel; i < buttons.Count; i++)
            {
                buttons[i].ShowLocked(true);
            }

            yield return Frames(choices.SettleFrames);
            yield return Shot(Shots.LevelsMidCampaign);

            for (var i = choices.MidCampaignLevel; i < buttons.Count; i++)
            {
                buttons[i].ShowLocked(false);
            }
        }

        private IEnumerator LivesStreakAndProfile()
        {
            yield return LoadSeed(seeds.NewPlayer);

            var lives = FrontEndPart(FrontEndPaths.Lives);
            yield return Open(FrontEndButton(FrontEndPaths.LivesPlusButton), lives, "Lives");
            yield return Shot(Shots.LivesFull);
            yield return Close(FrontEndButton(FrontEndPaths.LivesClose), lives, "Lives");

            var winStreak = FrontEndPart(FrontEndPaths.WinStreak);
            yield return Open(FrontEndButton(FrontEndPaths.StreakBarButton), winStreak, "Win Streak");
            yield return Shot(Shots.WinStreak);
            yield return Close(FrontEndButton(FrontEndPaths.WinStreakClose), winStreak, "Win Streak");

            yield return Open(FrontEndButton(FrontEndPaths.AvatarButton), FrontEndPart(FrontEndPaths.Profile), "Profile");
            yield return Shot(Shots.Profile);

            // Typed and ended as the player would: the field's own end-of-edit
            // event, which the bootstrap's name rule answers.
            var field = parts.FrontEnd<TMP_InputField>(FrontEndPaths.NameField);
            field.text = choices.RefusedName;
            field.onEndEdit.Invoke(choices.RefusedName);
            yield return Frames(choices.SettleFrames);
            yield return Shot(Shots.NameRefused);
        }

        private IEnumerator Store()
        {
            yield return LoadSeed(seeds.NewPlayer);
            yield return SelectTab(FrontEndPaths.StoreTab, FrontEndPaths.Store, "the Store");
            yield return Shot(Shots.StoreTop);

            parts.FrontEnd<ScrollRect>(FrontEndPaths.StoreScroll).verticalNormalizedPosition = ScrollBottom;
            yield return Frames(choices.SettleFrames);
            yield return Shot(Shots.StoreEnd);
        }

        private IEnumerator Leaderboard()
        {
            yield return LoadSeed(seeds.NewPlayer);
            var rows = parts.FrontEnd<RectTransform>(FrontEndPaths.LeaderboardRows);
            yield return SelectTab(FrontEndPaths.LeaderboardTab, FrontEndPaths.Leaderboard, "the Leaderboard");
            yield return Until("the Leaderboard's rows", () => rows.childCount > 0);
            yield return Frames(choices.SettleFrames);

            // The list opens at its top; the player's own row is fixed under it.
            yield return Shot(Shots.LeaderboardTop);

            parts.FrontEnd<ScrollRect>(FrontEndPaths.LeaderboardScroll).verticalNormalizedPosition = ScrollBottom;
            yield return Frames(choices.SettleFrames);
            yield return Shot(Shots.LeaderboardPlayer);
        }

        private IEnumerator HomeOnly(CaptureSeed seed, string shot)
        {
            yield return LoadSeed(seed);
            yield return Shot(shot);
        }

        private IEnumerator Finished()
        {
            yield return LoadSeed(seeds.Finished);
            yield return Shot(Shots.HomeFinished);
            yield return Open(FrontEndButton(FrontEndPaths.PlayButton), FrontEndPart(FrontEndPaths.EndOfContent), "End of Content");
            yield return Shot(Shots.EndOfContent);
        }

        private IEnumerator StoreUnlocked()
        {
            yield return LoadSeed(seeds.LivesNotFull);
            yield return SelectTab(FrontEndPaths.StoreTab, FrontEndPaths.Store, "the Store");
            yield return Shot(Shots.StoreUnlocked);
        }

        private IEnumerator LivesNotFull()
        {
            yield return LoadSeed(seeds.LivesNotFull);
            yield return Open(FrontEndButton(FrontEndPaths.LivesPlusButton), FrontEndPart(FrontEndPaths.Lives), "Lives");
            yield return Shot(Shots.LivesNotFull);
        }

        private IEnumerator NoLives()
        {
            yield return LoadSeed(seeds.NoLives);
            yield return Open(FrontEndButton(FrontEndPaths.PlayButton), FrontEndPart(FrontEndPaths.Lives), "Lives, opened by Play");
            yield return Shot(Shots.LivesNone);
        }

        private IEnumerator StorePurchases()
        {
            yield return LoadSeed(seeds.NoGold);
            yield return SelectTab(FrontEndPaths.StoreTab, FrontEndPaths.Store, "the Store");

            // A joker bought with no gold: the bootstrap's own refusal opens Not Enough Gold.
            var notEnoughGold = FrontEndPart(FrontEndPaths.NotEnoughGold);
            yield return Open(FrontEndButton(FrontEndPaths.JokerBuyButton(CaptureGameData.JokerKinds[0])), notEnoughGold, "Not Enough Gold");
            yield return Shot(Shots.NotEnoughGold);
            yield return Close(FrontEndButton(FrontEndPaths.NotEnoughGoldClose), notEnoughGold, "Not Enough Gold");

            // A gold pack: the simulated store asks through the test purchase sheet; Cancel buys nothing.
            var testPurchase = FrontEndPart(FrontEndPaths.TestPurchase);
            yield return Open(FirstPackButton(parts.FrontEnd<RectTransform>(FrontEndPaths.StoreGoldPacks)), testPurchase, "the test purchase sheet");
            yield return Shot(Shots.TestPurchase);
            yield return Close(FrontEndButton(FrontEndPaths.TestPurchaseCancel), testPurchase, "the test purchase sheet");

            // The simulated store never fails, so the failure is shown directly.
            FrontEndView.ShowPurchaseFailed();
            yield return Opened(FrontEndPart(FrontEndPaths.Message), "the failed purchase");
            yield return Shot(Shots.PurchaseFailed);
        }

        private IEnumerator StreakReward()
        {
            if (rules.StreakRewards.Count == 0)
            {
                throw new CaptureSkipException("the Meta Config has no streak reward");
            }

            var reward = rules.StreakRewards[0];
            yield return LoadSeed(seeds.StreakReward);
            FrontEndView.ShowStreakReward(reward.Wins, new[] { reward });
            yield return Opened(FrontEndPart(FrontEndPaths.StreakReward), "Streak Reward");
            yield return Shot(Shots.StreakReward);
        }

        // ---- levels ----------------------------------------------------------

        private IEnumerator CampaignBoard(int level)
        {
            yield return LoadSeed(seeds.CampaignAt(level));
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Shot(list.BoardCampaign(level));
        }

        private IEnumerator FreePlay()
        {
            var level = choices.FreePlayLevel;
            yield return LoadSeed(seeds.NewPlayer);
            yield return EnterFreePlay(level);
            yield return Cards(null);
            yield return Shot(list.BoardFreePlay(level));

            // The countdown runs from the whole budget; the bootstrap is held
            // for this one shot so its per-frame update does not redraw the
            // real time over the warning.
            var bootstrap = parts.Bootstrap;
            bootstrap.enabled = false;
            try
            {
                LevelUiView.ShowTime(ui.TimerWarningSeconds);
                yield return Frames(choices.SettleFrames);
                yield return Shot(Shots.TimerWarning);
            }
            finally
            {
                if (bootstrap != null)
                {
                    bootstrap.enabled = true;
                }
            }

            yield return Frames(choices.SettleFrames);

            // The first block the player could grab on the board as it starts.
            var ctx = Context(level);
            var state = BoardState.CreateInitial(ctx);
            var block = -1;
            for (var i = 0; i < ctx.TotalBlockCapacity && block < 0; i++)
            {
                if (state.Alive[i] && state.CanMove(ctx, i))
                {
                    block = i;
                }
            }

            if (block < 0)
            {
                throw new CaptureSkipException($"level {level} has no block the player can grab at its start");
            }

            parts.Find<BoardView>(CaptureParts.BoardViewField).BeginDrag(block);
            yield return Motion(runtime.LiftSeconds);
            yield return Shot(Shots.BlockHeld);
        }

        private IEnumerator FreePlayPanels()
        {
            yield return LoadSeed(seeds.NewPlayer);
            yield return EnterFreePlay(choices.FreePlayLevel);
            yield return Cards(null);
            yield return Result(true, LevelResult.FreePlayWin(true), Shots.WinFreePlay);
            yield return Result(false, LevelResult.FreePlayLoss(), Shots.LossFreePlay);
        }

        private IEnumerator JokersLocked()
        {
            yield return LoadSeed(seeds.NewPlayer);
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Shot(Shots.JokersLocked);
        }

        private IEnumerator JokersHeld()
        {
            yield return LoadSeed(seeds.JokersHeld);
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Shot(Shots.JokersCounts);

            // The Clock is used at once: its seconds rise beside the timer.
            Press(LevelUiButton(LevelUiPaths.JokerButton(JokerKind.Clock)));
            yield return Seconds(ui.TimeBonusSeconds * choices.TimeBonusShotFraction);
            yield return Shot(Shots.TimeBonus);
            yield return Seconds(ui.TimeBonusSeconds);

            Press(LevelUiButton(LevelUiPaths.JokerButton(JokerKind.Rocket)));
            yield return Frames(choices.SettleFrames);
            yield return Shot(Shots.RocketSelected);
        }

        private IEnumerator RocketEffect() =>
            JokerEffect(
                JokerKind.Rocket,
                (runtime.RocketFlightSeconds * choices.RocketFlightShotFraction, Shots.RocketInFlight),
                (runtime.RocketFlightSeconds + runtime.RocketRingSeconds * choices.RocketImpactShotFraction, Shots.RocketImpact));

        private IEnumerator BroomEffect() =>
            JokerEffect(JokerKind.Broom, (runtime.BroomSweepSeconds * choices.BroomShotFraction, Shots.BroomHalfway));

        /// <summary>
        /// The effect of <paramref name="kind"/>, used on the first block of
        /// the level it can be, held at each moment for its shot: the moments
        /// are the effect's own, so every run takes the same picture. It is
        /// played on the board alone, from a session of the capture's own; the
        /// game's session, its countdown and its save are left as they are,
        /// and the bootstrap is held so none of them runs on meanwhile.
        /// </summary>
        private IEnumerator JokerEffect(JokerKind kind, params (float seconds, string shot)[] moments)
        {
            var level = choices.JokerBarLevel;
            yield return LoadSeed(seeds.JokersHeld);
            yield return PlayCampaign();
            yield return Cards(null);

            var bootstrap = parts.Bootstrap;
            bootstrap.enabled = false;
            try
            {
                var board = parts.Find<BoardView>(CaptureParts.BoardViewField);
                var session = new LevelSession(Context(level));
                var before = session.State;
                var approach = UseJoker(session, kind, board);

                // A set time, not whatever the countdown had reached.
                LevelUiView.ShowTime(session.Context.SuggestedTimeBudgetSeconds);
                board.Present(
                    session.State, MoveChanges.ForJoker(session.Context, before, session.State), FirstMove, approach, null);
                foreach (var (seconds, shot) in moments)
                {
                    board.HoldEffectAt(seconds);
                    yield return Shot(shot);
                }
            }
            finally
            {
                if (bootstrap != null)
                {
                    bootstrap.enabled = true;
                }
            }
        }

        /// <summary>
        /// Applies <paramref name="kind"/> to <paramref name="session"/> as a
        /// tap on the first block, in slot order, that it can be used on, and
        /// answers what the board is told of it.
        /// </summary>
        private JokerApproach UseJoker(LevelSession session, JokerKind kind, BoardView board)
        {
            var ctx = session.Context;
            var before = session.State;
            var visibility = new VisibilityLayer(ctx);
            for (var i = 0; i < ctx.TotalBlockCapacity; i++)
            {
                if (!before.Alive[i])
                {
                    continue;
                }

                if (kind == JokerKind.Rocket)
                {
                    if (session.CanRocket(i) && session.TryRocket(i))
                    {
                        return JokerApproach.Rocket(before.Origins[i] + ctx.SpecAt(i).Cells[0], RocketStart(board));
                    }

                    continue;
                }

                var color = visibility.Block(before, i).OuterColor;
                if (color.HasValue && session.CanSweep(color.Value) && session.TrySweep(color.Value))
                {
                    return JokerApproach.Broom();
                }
            }

            throw new CaptureSkipException($"level {choices.JokerBarLevel} has no block the {kind} can be used on at its start");
        }

        private Vector2 RocketStart(BoardView board)
        {
            if (!LevelUiView.TryGetJokerButtonCenter(JokerKind.Rocket, out var screenPoint))
            {
                throw new CaptureSkipException("the Rocket's button is not on screen");
            }

            return board.ScreenToBoard(parts.Find<Camera>(CaptureParts.BoardCameraField), screenPoint);
        }

        private IEnumerator JokersPriced()
        {
            yield return LoadSeed(seeds.JokersPriced);
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Shot(Shots.JokersPrices);
        }

        private IEnumerator CardLevel(CaptureCardLevel card)
        {
            yield return LoadSeed(seeds.CampaignAt(card.Level));
            yield return PlayCampaign();
            yield return Cards(card.CardShots);
            if (card.IsMarkedJokerLevel)
            {
                yield return Shot(Shots.JokerMarked);
            }

            if (card.BoardShot != null)
            {
                yield return Shot(card.BoardShot);
            }
        }

        private IEnumerator Panels()
        {
            var level = choices.MidCampaignLevel;
            yield return LoadSeed(seeds.PanelsNoStreak);
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Confirm(LevelUiPaths.MenuButton, Shots.ConfirmLeave);
            yield return Confirm(LevelUiPaths.RestartButton, Shots.ConfirmRestart);

            yield return Result(true, LevelResult.CampaignWin(Context(level).GoldReward, true), Shots.WinCampaign);
            yield return Result(false, LevelResult.CampaignLoss(), Shots.LossCampaign);

            // The simulated store never fails, so the failure is shown directly.
            var message = LevelUiPart(LevelUiPaths.Message);
            LevelUiView.ShowPurchaseFailed();
            yield return Opened(message, "the failed purchase");
            yield return Shot(Shots.LevelPurchaseFailed);
            yield return Close(LevelUiButton(LevelUiPaths.MessageOk), message, "the failed purchase");

            // A joker with none held and no gold: the bootstrap opens Not
            // Enough Gold; Get Gold leads to the packs, a pack to the sheet.
            var kind = CaptureChoices.FirstJokerUnlockedAt(rules, level)
                       ?? throw new CaptureSkipException($"no joker is unlocked at level {level}");
            yield return Open(LevelUiButton(LevelUiPaths.JokerButton(kind)), LevelUiPart(LevelUiPaths.NotEnoughGold), "Not Enough Gold");
            yield return Shot(Shots.LevelNotEnoughGold);
            yield return Open(LevelUiButton(LevelUiPaths.GetGoldButton), LevelUiPart(LevelUiPaths.GoldPacks), "the gold packs");
            yield return Shot(Shots.LevelGoldPacks);

            var testPurchase = LevelUiPart(LevelUiPaths.TestPurchase);
            yield return Open(FirstPackButton(parts.LevelUi<RectTransform>(LevelUiPaths.GoldPackCards)), testPurchase, "the test purchase sheet");
            yield return Shot(Shots.LevelTestPurchase);
            yield return Close(LevelUiButton(LevelUiPaths.TestPurchaseCancel), testPurchase, "the test purchase sheet");
        }

        private IEnumerator PanelsWithStreak()
        {
            yield return LoadSeed(seeds.PanelsStreak);
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Confirm(LevelUiPaths.MenuButton, Shots.ConfirmLeaveStreak);
            yield return Confirm(LevelUiPaths.RestartButton, Shots.ConfirmRestartStreak);
        }

        private IEnumerator LastWin()
        {
            var level = data.LevelCount;
            yield return LoadSeed(seeds.CampaignAt(level));
            yield return PlayCampaign();
            yield return Cards(null);
            yield return Result(true, LevelResult.CampaignWin(Context(level).GoldReward, false), Shots.WinLast);
        }

        /// <summary>The HUD's real button opens the confirmation; Keep Playing closes it.</summary>
        private IEnumerator Confirm(string hudButton, string shot)
        {
            var confirm = LevelUiPart(LevelUiPaths.Confirm);
            yield return Open(LevelUiButton(hudButton), confirm, "the confirmation");
            yield return Shot(shot);
            yield return Close(LevelUiButton(LevelUiPaths.KeepPlayingButton), confirm, "the confirmation");
        }

        /// <summary>A result panel shown through the level's interface, then hidden again.</summary>
        private IEnumerator Result(bool isWin, LevelResult result, string shot)
        {
            var view = LevelUiView;
            var panel = LevelUiPart(LevelUiPaths.Result);
            if (isWin)
            {
                view.ShowWin(result);
            }
            else
            {
                view.ShowLoss(result);
            }

            yield return Until("the result panel", () => IsOpen(panel));

            // A win's title pop and coin spin start only once the panel's own
            // pop has played (ResultOverlay.PlayWinPops delays both by it).
            yield return Motion(
                isWin
                    ? ui.OverlayPopSeconds + Math.Max(ui.ResultTitlePopSeconds, ui.ResultCoinSpinSeconds)
                    : Math.Max(ui.OverlayPopSeconds, ui.ResultTitlePopSeconds));
            yield return Shot(shot);
            view.HideResult();
            yield return Until("the result panel to close", () => !panel.gameObject.activeSelf);
            yield return Frames(choices.SettleFrames);
        }

        private static Button FirstPackButton(RectTransform packs)
        {
            var cards = packs.GetComponentsInChildren<GoldPackCard>();
            if (cards.Length == 0)
            {
                throw new CaptureSkipException($"'{packs.name}' shows no gold pack");
            }

            return Part<Button>(cards[0], CaptureParts.GoldPackBuyButton);
        }

        private Button FrontEndButton(string path) => parts.FrontEnd<Button>(path);

        private Component FrontEndPart(string path) => parts.FrontEnd<Component>(path);

        private Button LevelUiButton(string path) => parts.LevelUi<Button>(path);

        private Component LevelUiPart(string path) => parts.LevelUi<Component>(path);
    }
}
