using System;
using System.Collections.Generic;
using GateRush.Editor;
using GateRush.Meta;
using GateRush.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// <i>Gate Rush → UI → Build UI Prefabs</i>: builds the prefabs the owner does
    /// not lay out by hand — Module 35's Store Page, Leaderboard Page,
    /// Settings, Levels and Lives overlays and Front End, Module 36's Gold
    /// Pack Card and Not Enough Gold, Message and Test Purchase overlays, with
    /// the Store Page now holding the Store, and Module 37's Streak Marker,
    /// Streak Bar, Streak Ladder Row, Win Streak Overlay, Streak Prize and
    /// Streak Reward Overlay, and Module 38's Avatar Button and Profile
    /// Overlay, with the Settings overlay now holding the Haptics row, and
    /// Module 39's Leaderboard Row, with the Leaderboard Page now holding the
    /// leaderboard, Module 40's Gold Packs Overlay, Level HUD, Joker Bar and
    /// Level UI, and Module 41's Result Overlay and Confirm Overlay, nested in
    /// Level UI, with Module 42's square joker buttons and Module 43's locks
    /// and glow on the joker buttons and locks on the Store's cards — from
    /// code, with every serialized field wired. Module 45 draws them all with
    /// the generated interface art, the joker bar about 1.4 times larger and
    /// the front end's painting behind everything. Its follow-up lays the
    /// Level HUD out anew under a ribbon, tints every scrim from the UI
    /// Config, shows a loss's hourglass and lost life on the result panel,
    /// and redraws Profile's name field and chosen avatar, the Lives
    /// overlay's wait and the Win Streak panel. Module 49 adds the Privacy row
    /// to the Settings overlay, the Message overlay's tall size for the
    /// privacy text, and the End of Content Overlay, nested in Front End.
    /// Module 50 builds the Top Bar, the Tab Bar and the Home Page too, and
    /// draws the front end anew (UiPrefabBuilder.FrontEnd.cs).
    /// </summary>
    /// <remarks>
    /// <para><b>The hand-made prefabs are never written.</b> They are read
    /// from <see cref="HandMadeFolder"/> and placed as nested instances, so
    /// they stay linked; every change made to an instance is recorded as an
    /// override of that instance only.</para>
    /// <para><b>Nothing is written when an input is missing.</b> Every asset
    /// the build reads is loaded and checked before the first prefab is
    /// saved; a sprite must import as exactly one sprite, so a sliced sheet
    /// is refused instead of a slice being picked.</para>
    /// <para><b>The open scene is never touched.</b> Prefabs are assembled in
    /// a preview scene that is closed when the build ends.</para>
    /// <para><b>Tinted graphics carry their colour.</b> Before a prefab is
    /// saved, every <see cref="UiTint"/> in it, those of nested hand-made
    /// instances included, gives its graphic its <see cref="UiConfig"/>
    /// colour, so the Editor shows them as the game does; on a nested
    /// instance the colour is that instance's override. <see cref="UiTint"/>
    /// still applies the colour at runtime. A sprite drawn in its own colours
    /// (Module 45) carries no tint and is drawn white.</para>
    /// <para>Texts the game sets from the UI Config are written with the
    /// config's values, for the same reason; texts it sets from the state
    /// are written with placeholders.</para>
    /// <para>Overwriting keeps each prefab's GUID, but the objects inside get
    /// new file IDs, so a scene reference into Front End is checked again
    /// after a rebuild.</para>
    /// <para>The level's prefabs — the HUD, the joker bar and the level's
    /// interface — are built in UiPrefabBuilder.Level.cs, and the inputs are
    /// loaded in UiPrefabBuilder.Sources.cs.</para>
    /// </remarks>
    public static partial class UiPrefabBuilder
    {
        /// <summary>Where the hand-made prefabs are read from, whatever the output folder.</summary>
        public const string HandMadeFolder = "Assets/Prefabs/UI";

        /// <summary>Where the menu writes the built prefabs.</summary>
        public const string MenuOutputFolder = "Assets/Prefabs/UI";

        private const string PrefabExtension = ".prefab";
        private const string LogPrefix = "Build UI Prefabs";

        // The inputs' paths are in UiPrefabBuilder.Sources.cs.
        private const string UiLayerName = "UI";

        // Hand-made prefabs.
        private const string ButtonCloseName = "Button Close";
        private const string ButtonPrimaryName = "Button Primary";
        private const string ButtonRoundName = "Button Round";
        private const string ButtonSecondaryName = "Button Secondary";
        private const string LevelButtonName = "Level Button";

        // The child of Button Round that the sound looks replace.
        private const string ButtonRoundIconName = "Icon";

        // Built prefabs.
        private const string HomePageName = "Home Page";
        private const string TabBarName = "Tab Bar";
        private const string TopBarName = "Top Bar";
        private const string GoldPackCardName = "Gold Pack Card";
        private const string StorePageName = "Store Page";
        private const string LeaderboardRowName = "Leaderboard Row";
        private const string LeaderboardPageName = "Leaderboard Page";
        private const string SettingsOverlayName = "Settings Overlay";
        private const string LevelsOverlayName = "Levels Overlay";
        private const string LivesOverlayName = "Lives Overlay";
        private const string NotEnoughGoldOverlayName = "Not Enough Gold Overlay";
        private const string MessageOverlayName = "Message Overlay";
        private const string TestPurchaseOverlayName = "Test Purchase Overlay";
        private const string StreakMarkerName = "Streak Marker";
        private const string StreakBarName = "Streak Bar";
        private const string StreakLadderRowName = "Streak Ladder Row";
        private const string WinStreakOverlayName = "Win Streak Overlay";
        private const string StreakPrizeName = "Streak Prize";
        private const string StreakRewardOverlayName = "Streak Reward Overlay";
        private const string AvatarButtonName = "Avatar Button";
        private const string ProfileOverlayName = "Profile Overlay";
        private const string FrontEndName = "Front End";
        private const string GoldPacksOverlayName = "Gold Packs Overlay";
        private const string LevelHudName = "Level HUD";
        private const string JokerBarName = "Joker Bar";
        private const string LevelUiName = "Level UI";
        private const string ResultOverlayName = "Result Overlay";
        private const string ConfirmOverlayName = "Confirm Overlay";
        private const string EndOfContentOverlayName = "End of Content Overlay";

        // Child objects.
        private const string TitleName = "Title";
        private const string ScrimName = "Scrim";
        private const string PanelName = "Panel";
        private const string SoundRowName = "Sound Row";
        private const string SoundLabelName = "Label";
        private const string ScrollViewName = "Scroll View";
        private const string ViewportName = "Viewport";
        private const string ContentName = "Content";
        private const string HeartName = "Heart";
        private const string LivesLabelName = "Lives";
        private const string StatusLabelName = "Status";
        private const string BackgroundName = "Background";
        private const string PaintingName = "Painting";
        private const string SafeName = "Safe";
        private const string PagesName = "Pages";
        private const string OverlaysName = "Overlays";

        // Module 47: the layer gold flies to its counter in, last under Level
        // UI's and Front End's roots.
        private const string CoinFlightName = "Coin Flight";
        private const string IconName = "Icon";
        private const string CoinName = "Coin";
        private const string CoinStackName = "Coin Stack";
        private const string AmountName = "Amount";
        private const string RibbonName = "Ribbon";
        private const string RibbonLabelName = "Label";
        private const string CardNameLabelName = "Name";
        private const string GoldHeaderName = "Gold Header";
        private const string GoldPacksName = "Gold Packs";
        private const string JokersHeaderName = "Jokers Header";
        private const string ClockCardName = "Clock Card";
        private const string RocketCardName = "Rocket Card";
        private const string BroomCardName = "Broom Card";
        private const string LivesHeaderName = "Lives Header";
        private const string LivesCardName = "Lives Card";
        private const string TestStoreNoteName = "Test Store Note";
        private const string TextName = "Text";
        private const string ShortfallName = "Shortfall";
        private const string OfferName = "Offer";
        private const string NoteName = "Note";
        private const string DiscName = "Disc";
        private const string CountName = "Count";
        private const string CheckName = "Check";
        private const string FireName = "Fire";
        private const string TrackName = "Track";
        private const string FillName = "Fill";
        private const string MarkersName = "Markers";
        private const string LineName = "Line";
        private const string WinsName = "Wins";
        private const string RewardName = "Reward";
        private const string StateName = "State";
        private const string StreakName = "Streak";
        private const string BestName = "Best";
        private const string RuleName = "Rule";
        private const string PrizesName = "Prizes";
        private const string PrizeLabelName = "Label";
        private const string PrizeUnlockName = "Unlock";
        private const string HapticsRowName = "Haptics Row";
        private const string PrivacyRowName = "Privacy Row";
        private const string SelectedName = "Selected";
        private const string AvatarName = "Avatar";
        private const string NameFieldName = "Name Field";
        private const string TextAreaName = "Text Area";
        private const string HintName = "Hint";
        private const string RefusalName = "Refusal";
        private const string StatisticsName = "Statistics";
        private const string LevelsCompletedName = "Levels Completed";
        private const string CampaignLevelName = "Campaign Level";
        private const string BestStreakName = "Best Streak";
        private const string LifetimeGoldName = "Lifetime Gold";
        private const string StatisticLabelName = "Label";
        private const string StatisticValueName = "Value";
        private const string MedalName = "Medal";
        private const string RankName = "Rank";
        private const string ScoreName = "Score";
        private const string StatusName = "Status";
        private const string RetryName = "Retry";
        private const string RowName = "Row";
        private const string MenuName = "Menu";
        private const string RestartName = "Restart";
        private const string TimerName = "Timer";
        private const string HourglassName = "Hourglass";
        private const string DigitsName = "Digits";
        private const string TimeBonusName = "Time Bonus";
        private const string LevelLabelName = "Level";
        private const string GoldPillName = "Gold Pill";
        private const string GoldLabelName = "Gold";
        private const string LossArtName = "Loss Art";
        private const string LifeLostName = "Life Lost";
        private const string NextLifeName = "Next Life";
        private const string LiftName = "Lift";
        private const string PulseName = "Pulse";
        private const string GlowName = "Glow";
        private const string LockName = "Lock";
        private const string RingName = "Ring";
        private const string ButtonName = "Button";
        private const string CaptionName = "Caption";
        private const string CaptionLabelName = "Label";
        private const string BadgeName = "Badge";
        private const string PacksName = "Packs";
        private const string GoldRowName = "Gold";
        private const string MessageName = "Message";
        private const string ButtonsName = "Buttons";
        private const string NextName = "Next";
        private const string WinRestartName = "Win Restart";
        private const string LossRestartName = "Loss Restart";
        private const string KeepPlayingName = "Keep playing";

        // Texts. Labels the game overwrites from the state only show in the
        // Editor; those it sets from the UI Config are written from it.
        private const string StoreTitle = "Store";
        private const string SettingsTitle = "Settings";
        private const string LevelsTitle = "Levels";
        private const string LivesTitle = "Lives";
        private const string NotEnoughGoldTitle = "Not Enough Gold";
        private const string SoundText = "Sound";
        private const string LevelsButtonText = "Levels";
        private const string RefillText = "Refill";
        private const string LivesPlaceholder = "5/5";
        private const string StatusPlaceholder = "Full";
        private const string RefillLivesText = "Refill Lives";
        private const string GetGoldText = "Get Gold";
        private const string OkText = "OK";
        private const string BuyText = "Buy";
        private const string CancelText = "Cancel";
        private const string WinStreakTitle = "Win Streak";
        private const string CollectText = "Collect";

        // Placeholders for the Store's numbers, from the defaults of D72.
        private const int GoldPlaceholder = 1500;
        private const int CountPlaceholder = 1;
        private const int PricePlaceholder = 100;
        private const int ShortfallPlaceholder = 100;
        private const string PriceTextPlaceholder = "$2.49";
        private const string RibbonPlaceholder = "Popular";
        private const string ProductIdPlaceholder = "gold_medium";

        // Placeholders for the win streak's numbers: the reward table of D61,
        // a streak between its first two rewards, and a best above it.
        private const int PlaceholderClockWins = 3;
        private const int PlaceholderRocketWins = 5;
        private const int PlaceholderBroomWins = 10;
        private const int PlaceholderRewardCount = 1;
        private const int StreakPlaceholder = 4;
        private const int BestStreakPlaceholder = 7;

        // Placeholders for Profile: a name, and statistics of a player some
        // way into the campaign, with lifetime gold that shows a separator.
        private const string NamePlaceholder = "Player";
        private const int LevelsCompletedPlaceholder = 12;
        private const int CampaignLevelPlaceholder = 13;
        private const int LifetimeGoldPlaceholder = 1250;

        // The placeholder Ranks score, which shows a separator.
        private const int ScorePlaceholder = 1250;

        // Module 40's placeholders: the level's HUD and joker bar as the
        // Editor shows them.
        private const int LevelNumberPlaceholder = 1;
        private const float TimerPlaceholderSeconds = 75f;
        private const int TimeBonusPlaceholder = 20;

        // Module 41's placeholders: a campaign win's gold, as in the spec, and
        // a streak at risk, so the confirmation shows its longer line.
        private const int GoldEarnedPlaceholder = 50;
        private const int StreakAtRiskPlaceholder = 4;

        // Colours.
        private const string PageTitleColorHex = "#FFFFFF";
        private const string OverlayTextColorHex = "#3B2466";
        private const string LivesLabelColorHex = "#FFFFFF";
        private const string IconColorHex = "#FFFFFF";
        private const string ViewportColorHex = "#FFFFFF00";
        private const string PanelColorHex = "#FFFFFF";

        // In Profile's name field, on the theme's deep: the white name and
        // caret, and the selection in the theme's blue, under which the
        // white name still reads.
        private const string NameTextColorHex = "#FFFFFF";
        private const string NameCaretColorHex = "#FFFFFF";
        private const string NameSelectionColorHex = "#36A3F099";

        // White text straight on the painting — the Store's section headers
        // and test store line, the Leaderboard's subtitle — uses this material
        // preset: the interface font's own material with the theme's purple
        // outline and a soft dark underlay a little below the letters. The
        // build creates it in Assets/Art/Fonts, and Unity makes its .meta. The
        // values stay within the interface atlas's padding (see
        // WriteOutlinedTextMaterial).
        private const string OutlinedTextMaterialPath = "Assets/Art/Fonts/Baloo2-ExtraBold SDF - Outline Underlay.mat";
        private const string OutlineColorProperty = "_OutlineColor";
        private const string OutlineWidthProperty = "_OutlineWidth";
        private const string FaceDilateProperty = "_FaceDilate";
        private const string UnderlayColorProperty = "_UnderlayColor";
        private const string UnderlayOffsetXProperty = "_UnderlayOffsetX";
        private const string UnderlayOffsetYProperty = "_UnderlayOffsetY";
        private const string UnderlayDilateProperty = "_UnderlayDilate";
        private const string UnderlaySoftnessProperty = "_UnderlaySoftness";
        private const string UnderlayKeyword = "UNDERLAY_ON";
        private const string TextOutlineColorHex = "#2A1650";
        private const float TextOutlineWidth = 0.2f;
        private const float TextFaceDilate = 0.1f;
        private const string TextUnderlayColorHex = "#2A165099";
        private const float TextUnderlayOffsetX = 0f;
        private const float TextUnderlayOffsetY = -0.4f;
        private const float TextUnderlayDilate = 0.1f;
        private const float TextUnderlaySoftness = 0.4f;

        // Two material colours are the same within one step of an 8-bit channel.
        private const float ColourChannelTolerance = 1f / 255f;

        // The Leaderboard's subtitle on one line: its font shrinks from the
        // usual size only as far as the line needs, never below the floor.
        private const float LeaderboardNoteMinFontSize = 32f;

        // The HUD's white text, on the dark pills.
        private const string HudTextColorHex = "#FFFFFF";

        // A sliced sprite drawn in its own colours (Module 45): white, so the
        // image changes none of them.
        private const string OwnColorsHex = "#FFFFFF";

        // Anchor and pivot coordinates: a parent's low edge, middle and high edge.
        private const float AnchorLow = 0f;
        private const float AnchorMid = 0.5f;
        private const float AnchorHigh = 1f;

        // Every scroll view: Unity's default of 1 is far too slow for the
        // mouse wheel at the 1080x1920 reference resolution.
        private const float ScrollSensitivity = 20f;

        // A scroll view whose list moves under its edges fades it out over
        // this many units at the top and bottom (RectMask2D's softness), and
        // its list keeps at least as much padding there, so nothing is faded
        // at rest. The Win Streak ladder keeps a hard edge: it is sized to
        // the shipped table and does not scroll.
        private const int SoftScrollEdgeUnits = 40;
        private static readonly Vector2Int SoftScrollEdge = new Vector2Int(0, SoftScrollEdgeUnits);
        private static readonly Vector2Int HardScrollEdge = Vector2Int.zero;

        // The gap between the items of a column (AddColumn).
        private const float StoreSpacing = 24f;

        // The popups' measures are in UiPrefabBuilder.Popups.cs.

        // Avatar Button, one cell of Profile's grid. The grid sets its size;
        // this one is the prefab's own, the same, for the Editor.
        private const float AvatarCellSize = 140f;
        private const float AvatarIconInset = 6f;

        // The chosen avatar's ring over its disc (the Module 45 follow-up):
        // 160 across, so its hole, two thirds of it, covers the disc's rim
        // and the ring shows outside it, within the grid's 20-unit gaps.
        private const float AvatarSelectedOutset = 10f;

        // The Ranks page's status line and Retry, in the page's middle; the
        // rest of its measures, the Store's, the bars' and Home's are in
        // UiPrefabBuilder.FrontEnd.cs.
        private const float LeaderboardStatusWidth = 900f;
        private const float LeaderboardStatusHeight = 200f;
        private const float LeaderboardStatusFontSize = 52f;
        private const float LeaderboardRetryPosY = -180f;

        // The level HUD's and the joker bar's measures are in
        // UiPrefabBuilder.Level.cs.

        /// <summary>The lives count inside the Top Bar's heart.</summary>
        public const float LivesCountFontSize = 38f;

        // Serialized field names of the components wired here.
        private const string TintRoleField = "role";
        private const string TintTargetField = "target";
        private const string ThemeSurfaceField = "surface";
        private const string ThemeSpriteTargetField = "target";
        private const string ThemeSpriteHeightField = "height";
        private const string CloseButtonField = "closeButton";
        private const string SoundButtonField = "soundButton";
        private const string SoundOnLookField = "soundOnLook";
        private const string SoundOffLookField = "soundOffLook";
        private const string LevelsButtonField = "levelsButton";
        private const string GridField = "grid";
        private const string LevelButtonPrefabField = "levelButtonPrefab";
        private const string LivesLabelField = "livesLabel";
        private const string StatusLabelField = "statusLabel";
        private const string RefillButtonField = "refillButton";
        private const string RefillLabelField = "refillLabel";
        private const string ConfigField = "config";
        private const string StoreField = "store";
        private const string HomeField = "home";
        private const string LeaderboardField = "leaderboard";
        private const string TopBarField = "topBar";
        private const string TabBarField = "tabBar";
        private const string SettingsField = "settings";
        private const string LevelsField = "levels";
        private const string LivesField = "lives";
        private const string NotEnoughGoldField = "notEnoughGold";
        private const string MessageField = "message";
        private const string TestPurchaseField = "testPurchase";
        private const string AmountLabelField = "amountLabel";
        private const string RibbonField = "ribbon";
        private const string RibbonLabelField = "ribbonLabel";
        private const string BuyButtonField = "buyButton";
        private const string PriceLabelField = "priceLabel";
        private const string LockIconField = "lockIcon";
        private const string GlowField = "glow";
        private const string ScrollRectField = "scrollRect";
        private const string GoldHeaderField = "goldHeader";
        private const string JokersHeaderField = "jokersHeader";
        private const string LivesHeaderField = "livesHeader";
        private const string TestStoreNoteField = "testStoreNote";
        private const string GoldPacksField = "goldPacks";
        private const string GoldPackCardPrefabField = "goldPackCardPrefab";
        private const string ClockCardField = "clockCard";
        private const string RocketCardField = "rocketCard";
        private const string BroomCardField = "broomCard";
        private const string LivesCardField = "livesCard";
        private const string TitleLabelField = "titleLabel";
        private const string TextLabelField = "textLabel";
        private const string OkButtonField = "okButton";
        private const string ShortfallLabelField = "shortfallLabel";
        private const string GetGoldButtonField = "getGoldButton";
        private const string OfferLabelField = "offerLabel";
        private const string NoteLabelField = "noteLabel";
        private const string CancelButtonField = "cancelButton";
        private const string IconField = "icon";
        private const string CountLabelField = "countLabel";
        private const string ButtonField = "button";
        private const string StreakLabelField = "streakLabel";
        private const string FillField = "fill";
        private const string MarkersField = "markers";
        private const string MarkerPrefabField = "markerPrefab";
        private const string LineLabelField = "lineLabel";
        private const string WinsLabelField = "winsLabel";
        private const string RewardLabelField = "rewardLabel";
        private const string StateLabelField = "stateLabel";
        private const string BestLabelField = "bestLabel";
        private const string RowsField = "rows";
        private const string RowPrefabField = "rowPrefab";
        private const string RuleLabelField = "ruleLabel";
        private const string LabelField = "label";
        private const string UnlockLabelField = "unlockLabel";
        private const string HeadlineLabelField = "headlineLabel";
        private const string PrizesField = "prizes";
        private const string PrizePrefabField = "prizePrefab";
        private const string CollectButtonField = "collectButton";
        private const string WinStreakField = "winStreak";
        private const string StreakRewardField = "streakReward";
        private const string StreakBarField = "streakBar";
        private const string JokerIconsField = "jokerIcons";
        private const string HapticsLabelField = "hapticsLabel";
        private const string HapticsButtonField = "hapticsButton";
        private const string HapticsOnLookField = "hapticsOnLook";
        private const string HapticsOffLookField = "hapticsOffLook";
        private const string PrivacyLabelField = "privacyLabel";
        private const string PrivacyButtonField = "privacyButton";
        private const string EndOfContentField = "endOfContent";
        private const string RestartLabelField = "restartLabel";
        private const string ShortTextHeightField = "shortTextHeight";
        private const string LongTextHeightField = "longTextHeight";
        private const string TextWidthField = "textWidth";
        private const string SelectedMarkField = "selectedMark";
        private const string AvatarImageField = "avatarImage";
        private const string NameFieldField = "nameField";
        private const string HintLabelField = "hintLabel";
        private const string RefusalLabelField = "refusalLabel";
        private const string AvatarButtonPrefabField = "avatarButtonPrefab";
        private const string LevelsCompletedLabelField = "levelsCompletedLabel";
        private const string LevelsCompletedValueField = "levelsCompletedValue";
        private const string CampaignLevelLabelField = "campaignLevelLabel";
        private const string CampaignLevelValueField = "campaignLevelValue";
        private const string BestStreakLabelField = "bestStreakLabel";
        private const string BestStreakValueField = "bestStreakValue";
        private const string LifetimeGoldLabelField = "lifetimeGoldLabel";
        private const string LifetimeGoldValueField = "lifetimeGoldValue";
        private const string ProfileField = "profile";
        private const string AvatarCatalogField = "avatarCatalog";
        private const string BackgroundField = "background";
        private const string LadderRowColorField = "rowColor";
        private const string NextLadderRowColorField = "nextRowColor";
        private const string PaintingField = "painting";
        private const string PaintingFitField = "paintingFit";
        private const string CoinFlightField = "coinFlight";
        private const string CoinSpriteField = "coinSprite";
        private const string CoinLayerField = "layer";
        private const string GoldCoinField = "goldCoin";

        // A Canvas's serialized sorting fields, written directly where the
        // canvas is a root one while it is built (AddCoinFlight).
        private const string CanvasOverrideSortingProperty = "m_OverrideSorting";
        private const string CanvasSortingOrderProperty = "m_SortingOrder";
        private const string GoldMedalField = "goldMedal";
        private const string SilverMedalField = "silverMedal";
        private const string BronzeMedalField = "bronzeMedal";
        private const string RankLabelField = "rankLabel";
        private const string MedalField = "medal";
        private const string AvatarField = "avatar";
        private const string NameLabelField = "nameLabel";
        private const string ScoreLabelField = "scoreLabel";
        private const string RetryButtonField = "retryButton";
        private const string RetryLabelField = "retryLabel";
        private const string PacksField = "packs";
        private const string MenuButtonField = "menuButton";
        private const string RestartButtonField = "restartButton";
        private const string TimerField = "timer";
        private const string TimerLabelField = "timerLabel";
        private const string TimeBonusField = "timeBonus";
        private const string TimeBonusLabelField = "timeBonusLabel";
        private const string LevelLabelField = "levelLabel";
        private const string GoldLabelField = "goldLabel";
        private const string DesignSizeField = "designSize";
        private const string LiftField = "lift";
        private const string RingField = "ring";
        private const string CoinField = "coin";
        private const string CountBadgeField = "countBadge";
        private const string CaptionField = "caption";
        private const string CaptionLabelField = "captionLabel";
        private const string SelectedRaiseField = "selectedRaise";
        private const string ClockField = "clock";
        private const string RocketField = "rocket";
        private const string BroomField = "broom";
        private const string HudField = "hud";
        private const string JokerBarField = "jokerBar";
        private const string GroupField = "group";
        private const string PanelField = "panel";
        private const string MotionField = "motion";
        private const string PulseField = "pulse";
        private const string GoldRowField = "goldRow";
        private const string MessageLabelField = "messageLabel";
        private const string LossArtField = "lossArt";
        private const string LifeLostField = "lifeLost";
        private const string LifeLostLabelField = "lifeLostLabel";
        private const string NextLifeLabelField = "nextLifeLabel";
        private const string NextButtonField = "nextButton";
        private const string NextLabelField = "nextLabel";
        private const string WinRestartButtonField = "winRestartButton";
        private const string WinRestartLabelField = "winRestartLabel";
        private const string LossRestartButtonField = "lossRestartButton";
        private const string LossRestartLabelField = "lossRestartLabel";
        private const string LoseLifeButtonField = "loseLifeButton";
        private const string LoseLifeLabelField = "loseLifeLabel";
        private const string KeepPlayingButtonField = "keepPlayingButton";
        private const string KeepPlayingLabelField = "keepPlayingLabel";
        private const string ResultOverlayField = "resultOverlay";
        private const string ConfirmOverlayField = "confirmOverlay";

        /// <summary>This command's place in the menu.</summary>
        public const string MenuPath = "Gate Rush/UI/Build UI Prefabs";

        /// <summary>
        /// Builds into <see cref="MenuOutputFolder"/> as one step of
        /// <see cref="RebuildAllUi"/>, run alone: its inputs are checked first
        /// and a failure is reported in a dialog.
        /// </summary>
        [MenuItem(MenuPath)]
        public static void BuildFromMenu() => RebuildAllUi.RunAlone(new Step());

        /// <summary>
        /// Every asset the build reads, by path: the configs, the hand-made
        /// prefabs, the sprites and the art <i>Build UI Art</i> draws. The
        /// font and the theme's own sprites are read through these.
        /// </summary>
        public static IReadOnlyList<string> RequiredInputs()
        {
            var inputs = new List<string>
            {
                UiConfigPath, JokerIconsPath, AvatarCatalogPath, ThemeDefaults.ConfigPath,
                CoinSpritePath, CoinStackSpritePath, HeartSpritePath, FireSpritePath, HourglassSpritePath, LockSpritePath,
                GoldMedalSpritePath, SilverMedalSpritePath, BronzeMedalSpritePath, RingSelectSpritePath,
                RoundGlowSpritePath, RestartSpritePath, CheckSpritePath, HomeSpritePath, PlusSpritePath,
                StoreTabSpritePath, HomeTabSpritePath, RanksTabSpritePath,
            };

            foreach (var name in new[] { ButtonCloseName, ButtonPrimaryName, ButtonRoundName, ButtonSecondaryName, LevelButtonName })
            {
                inputs.Add(PrefabPath(HandMadeFolder, name));
            }

            inputs.AddRange(UiArtCommand.Paths(UiArtCommand.DefaultFolders).All);
            inputs.Add(LogoFont.AssetPath);
            inputs.Add(InterfaceFont.AssetPath);
            return inputs;
        }

        /// <summary>
        /// <i>Build UI Prefabs</i> as a step of <i>Rebuild All UI</i>: builds
        /// every prefab into <see cref="MenuOutputFolder"/>.
        /// </summary>
        public sealed class Step : IRebuildStep
        {
            /// <inheritdoc />
            public string Name => "Build UI Prefabs";

            /// <inheritdoc />
            public IReadOnlyList<string> Outputs { get; } = Array.ConvertAll(OutputNames(), name => PrefabPath(MenuOutputFolder, name));

            /// <inheritdoc />
            public IReadOnlyList<string> CheckInputs(Func<string, bool> willExist)
            {
                var missing = new List<string>();
                foreach (var path in RequiredInputs())
                {
                    if (AssetDatabase.LoadMainAssetAtPath(path) == null && !willExist(path))
                    {
                        missing.Add($"{path} is missing.");
                    }
                }

                return missing;
            }

            /// <inheritdoc />
            public void Run()
            {
                var saved = Build(MenuOutputFolder);
                if (saved.Count == 0)
                {
                    Debug.Log($"{LogPrefix}: every prefab in {MenuOutputFolder} already holds what the build makes; nothing was written.");
                    return;
                }

                var lines = new List<string>();
                foreach (var prefab in saved)
                {
                    lines.Add($"{prefab.Path} ({prefab.Reason})");
                }

                Debug.Log($"{LogPrefix}: saved {saved.Count} of {OutputNames().Length} prefabs into {MenuOutputFolder}:\n{string.Join("\n", lines)}");
            }
        }

        /// <summary>The paths of the prefabs <see cref="Build"/> writes that already exist in <paramref name="outputFolder"/>.</summary>
        public static IReadOnlyList<string> ExistingOutputs(string outputFolder)
        {
            var existing = new List<string>();
            foreach (var name in OutputNames())
            {
                var path = PrefabPath(outputFolder, name);
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                {
                    existing.Add(path);
                }
            }

            return existing;
        }

        /// <summary>
        /// Builds the twenty-nine prefabs into <paramref name="outputFolder"/>
        /// and saves each that differs from the one already there, without
        /// asking (<see cref="PrefabSaver"/>); a run with nothing changed
        /// saves nothing. The hand-made prefabs are read from
        /// <see cref="HandMadeFolder"/>. Returns what was saved: each path
        /// with the reason, in build order.
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="outputFolder"/> is not an existing asset folder.</exception>
        /// <exception cref="InvalidOperationException">An input is missing or unusable; nothing was written.</exception>
        public static IReadOnlyList<SavedPrefab> Build(string outputFolder)
        {
            if (!AssetDatabase.IsValidFolder(outputFolder))
            {
                throw new ArgumentException($"{outputFolder} is not an asset folder.", nameof(outputFolder));
            }

            var sources = Sources.Load();
            sources.WriteOutlinedText();
            var glyphs = new GlyphCheck(sources.Font);
            var saver = new PrefabSaver(sources, outputFolder, glyphs);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var goldPackCard = saver.Save(BuildGoldPackCard(scene, sources));
                var storePage = saver.Save(BuildStorePage(scene, sources, goldPackCard));
                var leaderboardRow = saver.Save(BuildLeaderboardRow(scene, sources));
                var leaderboardPage = saver.Save(BuildLeaderboardPage(scene, sources, leaderboardRow));
                var settings = saver.Save(BuildSettingsOverlay(scene, sources));
                var levels = saver.Save(BuildLevelsOverlay(scene, sources));
                var lives = saver.Save(BuildLivesOverlay(scene, sources));
                var notEnoughGold = saver.Save(BuildNotEnoughGoldOverlay(scene, sources));
                var message = saver.Save(BuildMessageOverlay(scene, sources));
                var testPurchase = saver.Save(BuildTestPurchaseOverlay(scene, sources));
                var streakMarker = saver.Save(BuildStreakMarker(scene, sources));
                var streakBar = saver.Save(BuildStreakBar(scene, sources, streakMarker));
                var topBar = saver.Save(BuildTopBar(scene, sources));
                var tabBar = saver.Save(BuildTabBar(scene, sources));
                var homePage = saver.Save(BuildHomePage(scene, sources, streakBar));
                var ladderRow = saver.Save(BuildStreakLadderRow(scene, sources));
                var winStreak = saver.Save(BuildWinStreakOverlay(scene, sources, ladderRow));
                var streakPrize = saver.Save(BuildStreakPrize(scene, sources));
                var streakReward = saver.Save(BuildStreakRewardOverlay(scene, sources, streakPrize));
                var avatarButton = saver.Save(BuildAvatarButton(scene, sources));
                var profile = saver.Save(BuildProfileOverlay(scene, sources, avatarButton));
                var endOfContent = saver.Save(BuildEndOfContentOverlay(scene, sources));
                var overlays = new OverlayAssets(
                    settings, levels, lives, notEnoughGold, message, testPurchase, winStreak, streakReward, profile, endOfContent);
                var parts = new FrontEndParts(topBar, tabBar, storePage, homePage, leaderboardPage);
                saver.Save(BuildFrontEnd(scene, sources, parts, overlays));

                var goldPacks = saver.Save(BuildGoldPacksOverlay(scene, sources, goldPackCard));
                var levelHud = saver.Save(BuildLevelHud(scene, sources));
                var jokerBar = saver.Save(BuildJokerBar(scene, sources));
                var result = saver.Save(BuildResultOverlay(scene, sources));
                var confirm = saver.Save(BuildConfirmOverlay(scene, sources));
                var levelOverlays = new LevelOverlayAssets(notEnoughGold, goldPacks, testPurchase, message, result, confirm);
                saver.Save(BuildLevelUi(scene, sources, levelHud, jokerBar, levelOverlays));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                glyphs.Dispose();
            }

            // Build UI Art collected the texts of the prefabs saved before
            // this build; the font is settled now on the ones just saved, so
            // the next Build UI Art finds the same characters and writes
            // nothing. A build into another folder leaves the project's font.
            if (string.Equals(outputFolder, MenuOutputFolder, StringComparison.Ordinal))
            {
                Debug.Log($"{LogPrefix}: the interface font: {InterfaceFont.Build(null)}");
            }

            return saver.Saved;
        }

        /// <summary>
        /// Checks every text a prefab holds in the interface font before the
        /// prefab is saved (Module 50), so one Rebuild All UI is enough even
        /// when the build writes a text with a character the font asset does
        /// not hold yet.
        /// </summary>
        /// <remarks>
        /// A character the asset holds, one TextMeshPro draws without a glyph,
        /// one Baloo 2 has — which the font settled at the end of the build
        /// adds, from the saved prefabs' texts (<see cref="InterfaceFont.Build"/>)
        /// — and one only the fallback has, which the fallback draws, all
        /// pass. One neither font has stops the build, naming the character,
        /// the prefab and the text.
        /// </remarks>
        private sealed class GlyphCheck : IDisposable
        {
            private readonly TMP_FontAsset font;
            private readonly InterfaceFont.Coverage coverage = new InterfaceFont.Coverage();

            public GlyphCheck(TMP_FontAsset font)
            {
                this.font = font;
            }

            /// <summary>Checks the texts under <paramref name="root"/>, which is saved to <paramref name="path"/>.</summary>
            /// <exception cref="InvalidOperationException">A text holds a character neither font has; the prefab is not saved.</exception>
            public void Require(GameObject root, string path)
            {
                var missing = new List<string>();
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label.font != font)
                    {
                        continue;
                    }

                    foreach (var character in label.text ?? string.Empty)
                    {
                        if (!InterfaceFont.NeedsGlyph(character) || font.HasCharacter(character))
                        {
                            continue;
                        }

                        if (!coverage.InterfaceHas(character) && !coverage.FallbackHas(character))
                        {
                            missing.Add($"'{character}' ({StaticFontAsset.Codes(character.ToString())}) in {path}, {HierarchyPath(label.transform, root.transform)}");
                        }
                    }
                }

                if (missing.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"Neither {InterfaceFont.SourceFontPath} nor {InterfaceFont.FallbackFontPath} has these characters: {string.Join("; ", new HashSet<string>(missing))}. " +
                        $"{path} was not saved.");
                }
            }

            public void Dispose() => coverage.Dispose();

            private static string HierarchyPath(Transform transform, Transform root)
            {
                var names = new List<string>();
                for (var current = transform; current != null; current = current.parent)
                {
                    names.Add(current.name);
                    if (current == root)
                    {
                        break;
                    }
                }

                names.Reverse();
                return string.Join("/", names);
            }
        }

        /// <summary>A prefab <see cref="Build"/> saved, and why.</summary>
        public readonly struct SavedPrefab
        {
            /// <summary>Records that <paramref name="path"/> was saved for <paramref name="reason"/>.</summary>
            public SavedPrefab(string path, string reason)
            {
                Path = path;
                Reason = reason;
            }

            /// <summary>The prefab's asset path.</summary>
            public string Path { get; }

            /// <summary>Why it was saved: new, a prefab it uses was saved, or the first line that differed.</summary>
            public string Reason { get; }
        }

        /// <summary>
        /// Saves the prefabs one build makes into its folder, each only when
        /// it differs from the saved one (Module 50): when there is none yet,
        /// when an asset it depends on — a prefab it nests or references —
        /// was saved earlier in the same build, or when its
        /// <see cref="PrefabSnapshot"/> differs from that of the saved
        /// prefab's contents. Otherwise the saved prefab is kept, its file
        /// untouched.
        /// </summary>
        private sealed class PrefabSaver
        {
            private readonly Sources sources;
            private readonly string outputFolder;
            private readonly GlyphCheck glyphs;
            private readonly List<SavedPrefab> saved = new List<SavedPrefab>();
            private readonly HashSet<string> savedPaths = new HashSet<string>(StringComparer.Ordinal);

            public PrefabSaver(Sources sources, string outputFolder, GlyphCheck glyphs)
            {
                this.sources = sources;
                this.outputFolder = outputFolder;
                this.glyphs = glyphs;
            }

            /// <summary>What this build saved, in order.</summary>
            public IReadOnlyList<SavedPrefab> Saved => saved;

            /// <summary>
            /// Gives every baked shape under <paramref name="root"/> the sprite
            /// for its height (<see cref="FitBakedFaces"/>) and every tinted
            /// graphic its colour, saves <paramref name="root"/> as a prefab named after
            /// it when it differs from the saved one, destroys it, and
            /// returns the asset.
            /// </summary>
            public GameObject Save(GameObject root)
            {
                var path = PrefabPath(outputFolder, root.name);
                try
                {
                    RequirePressFeedback(root, path);
                    glyphs.Require(root, path);
                    FitBakedFaces(root, sources);
                    ApplyTints(root, sources);
                    var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var reason = existing == null ? "new" : ReasonToSave(root, path);
                    if (reason == null)
                    {
                        return existing;
                    }

                    var asset = PrefabUtility.SaveAsPrefabAsset(root, path, out var isSaved);
                    if (!isSaved || asset == null)
                    {
                        throw new InvalidOperationException($"{path} could not be saved.");
                    }

                    saved.Add(new SavedPrefab(path, reason));
                    savedPaths.Add(path);
                    return asset;
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }

            /// <summary>Why the prefab at <paramref name="path"/> must be saved again from <paramref name="root"/>; null when it holds the same.</summary>
            private string ReasonToSave(GameObject root, string path)
            {
                foreach (var dependency in AssetDatabase.GetDependencies(path, true))
                {
                    if (dependency != path && savedPaths.Contains(dependency))
                    {
                        return $"it uses {dependency}, saved in this build";
                    }
                }

                var built = PrefabSnapshot.Of(root);
                var contents = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    return PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(contents), built);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
        }

        private static string[] OutputNames() => new[]
        {
            GoldPackCardName, StorePageName, LeaderboardRowName, LeaderboardPageName, SettingsOverlayName, LevelsOverlayName, LivesOverlayName,
            NotEnoughGoldOverlayName, MessageOverlayName, TestPurchaseOverlayName, StreakMarkerName, StreakBarName, TopBarName, TabBarName,
            HomePageName, StreakLadderRowName, WinStreakOverlayName, StreakPrizeName, StreakRewardOverlayName, AvatarButtonName,
            ProfileOverlayName, FrontEndName, GoldPacksOverlayName, LevelHudName, JokerBarName, LevelUiName,
            ResultOverlayName, ConfirmOverlayName, EndOfContentOverlayName
        };

        private static string PrefabPath(string folder, string name) => $"{folder}/{name}{PrefabExtension}";

        /// <summary>
        /// One cell of Profile's avatar grid, the prefab Profile instantiates
        /// per avatar: the avatar's disc, which takes the press for the button
        /// on the root, and over it the gold ring (shown on the chosen one; the
        /// Module 45 follow-up), drawn in its own colours and taking no press.
        /// </summary>
        private static GameObject BuildAvatarButton(Scene scene, Sources sources)
        {
            var root = CreateRoot(AvatarButtonName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(AvatarCellSize, AvatarCellSize));

            var icon = UiBuilder.CreateRect(IconName, rect);
            UiBuilder.Stretch(icon);
            icon.offsetMin = new Vector2(AvatarIconInset, AvatarIconInset);
            icon.offsetMax = new Vector2(-AvatarIconInset, -AvatarIconInset);
            var iconImage = UiBuilder.AddIcon(icon, sources.AvatarCatalog.SpriteAt(0), ParseColor(IconColorHex));
            iconImage.raycastTarget = true;
            var button = UiBuilder.AddButton(rect, iconImage);
            AddPressFeedback(root, sources);

            // After the icon, so it draws over the disc's rim.
            var selected = UiBuilder.CreateRect(SelectedName, rect);
            UiBuilder.Stretch(selected);
            selected.offsetMin = new Vector2(-AvatarSelectedOutset, -AvatarSelectedOutset);
            selected.offsetMax = new Vector2(AvatarSelectedOutset, AvatarSelectedOutset);
            UiBuilder.AddIcon(selected, sources.RingSelect, ParseColor(OwnColorsHex));
            selected.gameObject.SetActive(false);

            var cell = root.AddComponent<AvatarButton>();
            SetReferences(
                cell,
                (ButtonField, button),
                (IconField, iconImage),
                (SelectedMarkField, selected.gameObject));
            return root;
        }

        /// <summary>The reward table of D61, for the placeholders the streak's prefabs show in the Editor.</summary>
        private static StreakReward[] PlaceholderStreakRewards() => new[]
        {
            new StreakReward(PlaceholderClockWins, JokerKind.Clock, PlaceholderRewardCount),
            new StreakReward(PlaceholderRocketWins, JokerKind.Rocket, PlaceholderRewardCount),
            new StreakReward(PlaceholderBroomWins, JokerKind.Broom, PlaceholderRewardCount)
        };

        /// <summary>
        /// The front end, set as <see cref="FrontEnd.Show"/> leaves it: Home
        /// shown, the other pages and every overlay hidden. Its root is saved
        /// inactive, so only <see cref="FrontEnd.Show"/> opens it.
        /// </summary>
        private static GameObject BuildFrontEnd(Scene scene, Sources sources, FrontEndParts parts, OverlayAssets overlayAssets)
        {
            var root = CreateRoot(FrontEndName, scene, sources.Layer);

            var background = UiBuilder.CreateRect(BackgroundName, root.transform);
            UiBuilder.Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.raycastTarget = true;
            AddTint(background.gameObject, backgroundImage, UiColorRole.Background);

            // Module 45: the painting over the flat colour, enveloping the
            // screen at its own ratio — cropped and centred, never stretched.
            // FrontEnd shows the campaign level's theme's; the Editor shows the
            // first theme's, a new save's.
            var painting = UiBuilder.CreateRect(PaintingName, background);
            UiBuilder.Stretch(painting);
            var paintingSprite = sources.Theme.Painting;
            // The fitter keeps the ratio, so the image fills its rect.
            var paintingImage = UiBuilder.AddIcon(painting, paintingSprite, ParseColor(IconColorHex));
            paintingImage.preserveAspect = false;
            var paintingFit = painting.gameObject.AddComponent<AspectRatioFitter>();
            paintingFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            paintingFit.aspectRatio = paintingSprite.rect.width / paintingSprite.rect.height;

            var safe = UiBuilder.CreateRect(SafeName, root.transform);
            UiBuilder.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            var pages = UiBuilder.CreateRect(PagesName, safe);
            UiBuilder.Stretch(pages);
            pages.offsetMin = new Vector2(0f, TabBarHeight);
            pages.offsetMax = new Vector2(0f, -TopBarHeight);
            var store = NestStretched(parts.Store, pages, false);
            var home = NestStretched(parts.Home, pages, true);
            var leaderboard = NestStretched(parts.Leaderboard, pages, false);

            // Module 47: a new tab's page fades in over the old one through
            // its group, added to each instance.
            store.gameObject.AddComponent<CanvasGroup>();
            home.gameObject.AddComponent<CanvasGroup>();
            leaderboard.gameObject.AddComponent<CanvasGroup>();

            // Both full width, their parts in a centred column.
            var topBar = Nest(parts.TopBar, safe);
            TopStretch(topBar, 0f, 0f, TopBarHeight);
            Record(topBar);

            var tabBar = Nest(parts.TabBar, safe);
            BottomStretch(tabBar, 0f, 0f, TabBarHeight);
            Record(tabBar);

            // Outside Safe, so the scrims cover the safe-area insets too.
            var overlays = UiBuilder.CreateRect(OverlaysName, root.transform);
            UiBuilder.Stretch(overlays);
            var settings = NestStretched(overlayAssets.Settings, overlays, false);
            var levels = NestStretched(overlayAssets.Levels, overlays, false);
            var lives = NestStretched(overlayAssets.Lives, overlays, false);
            var notEnoughGold = NestStretched(overlayAssets.NotEnoughGold, overlays, false);
            var message = NestStretched(overlayAssets.Message, overlays, false);
            var testPurchase = NestStretched(overlayAssets.TestPurchase, overlays, false);
            var winStreak = NestStretched(overlayAssets.WinStreak, overlays, false);
            var streakReward = NestStretched(overlayAssets.StreakReward, overlays, false);
            var profile = NestStretched(overlayAssets.Profile, overlays, false);
            var endOfContent = NestStretched(overlayAssets.EndOfContent, overlays, false);
            var coinFlight = AddCoinFlight(root.transform, sources);

            var frontEnd = root.AddComponent<FrontEnd>();
            SetReferences(
                frontEnd,
                (ConfigField, sources.Config),
                (StoreField, Single<StoreScreen>(store.gameObject, StorePageName)),
                (HomeField, Single<HomeScreen>(home.gameObject, HomePageName)),
                (LeaderboardField, Single<LeaderboardScreen>(leaderboard.gameObject, LeaderboardPageName)),
                (TopBarField, Single<TopBar>(topBar.gameObject, TopBarName)),
                (TabBarField, Single<TabBar>(tabBar.gameObject, TabBarName)),
                (SettingsField, Single<SettingsOverlay>(settings.gameObject, SettingsOverlayName)),
                (LevelsField, Single<LevelsOverlay>(levels.gameObject, LevelsOverlayName)),
                (LivesField, Single<LivesOverlay>(lives.gameObject, LivesOverlayName)),
                (NotEnoughGoldField, Single<NotEnoughGoldOverlay>(notEnoughGold.gameObject, NotEnoughGoldOverlayName)),
                (MessageField, Single<MessageOverlay>(message.gameObject, MessageOverlayName)),
                (TestPurchaseField, Single<TestPurchaseOverlay>(testPurchase.gameObject, TestPurchaseOverlayName)),
                (WinStreakField, Single<WinStreakOverlay>(winStreak.gameObject, WinStreakOverlayName)),
                (StreakRewardField, Single<StreakRewardOverlay>(streakReward.gameObject, StreakRewardOverlayName)),
                (ProfileField, Single<ProfileOverlay>(profile.gameObject, ProfileOverlayName)),
                (EndOfContentField, Single<EndOfContentOverlay>(endOfContent.gameObject, EndOfContentOverlayName)),
                (StreakBarField, Single<StreakBar>(home.gameObject, StreakBarName)),
                (JokerIconsField, sources.JokerIcons),
                (AvatarCatalogField, sources.AvatarCatalog),
                (PaintingField, paintingImage),
                (PaintingFitField, paintingFit),
                (CoinFlightField, coinFlight));

            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// Gives a Button Round instance's own icon <paramref name="icon"/>, as
        /// an override of that instance only, so Button Round's file stays
        /// unwritten.
        /// </summary>
        private static void SetRoundIcon(RectTransform button, Sprite icon)
        {
            var ownIcon = button.Find(ButtonRoundIconName);
            var image = ownIcon == null ? null : ownIcon.GetComponent<Image>();
            if (image == null)
            {
                throw new InvalidOperationException($"{ButtonRoundName} has no child '{ButtonRoundIconName}' with an Image for the {button.name} icon.");
            }

            image.sprite = icon;
            Record(image);
        }

        /// <summary>
        /// Gives <paramref name="rect"/> a fixed <paramref name="size"/>,
        /// <paramref name="x"/> across from its parent's top edge at
        /// <paramref name="anchorX"/>, its top <paramref name="top"/> below
        /// that edge. Its pivot is its centre, so it scales about its middle.
        /// </summary>
        private static void PlaceBelowTop(RectTransform rect, float anchorX, float x, float top, Vector2 size)
        {
            rect.anchorMin = new Vector2(anchorX, AnchorHigh);
            rect.anchorMax = new Vector2(anchorX, AnchorHigh);
            rect.pivot = new Vector2(AnchorMid, AnchorMid);
            rect.anchoredPosition = new Vector2(x, -(top + size.y / 2f));
            rect.sizeDelta = size;
        }

        /// <summary>Assigns the serialized float <paramref name="field"/> by name; a missing field throws.</summary>
        private static void SetFloat(Object component, string field, float value)
        {
            using (var serialized = new SerializedObject(component))
            {
                Property(serialized, field).floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Writes <paramref name="value"/> into <paramref name="component"/>'s serialized colour <paramref name="field"/>.</summary>
        private static void SetColor(Object component, string field, Color value)
        {
            using (var serialized = new SerializedObject(component))
            {
                Property(serialized, field).colorValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreateRoot(string name, Scene scene, int layer)
        {
            var root = new GameObject(name, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, scene);
            root.layer = layer;
            UiBuilder.Stretch((RectTransform)root.transform);
            return root;
        }

        /// <summary>
        /// Tints every graphic of a <see cref="UiTint"/> under
        /// <paramref name="root"/> with its role's colour — the UI Config's,
        /// or the first theme's for a theme role (Module 50); on a nested
        /// instance the colour is kept as that instance's override, so the
        /// hand-made prefab stays unwritten.
        /// </summary>
        private static void ApplyTints(GameObject root, Sources sources)
        {
            var tints = root.GetComponentsInChildren<UiTint>(true);
            for (var i = 0; i < tints.Length; i++)
            {
                tints[i].Apply(sources.Config, sources.Theme);
                using (var serialized = new SerializedObject(tints[i]))
                {
                    var target = Property(serialized, TintTargetField).objectReferenceValue;
                    if (target != null && PrefabUtility.IsPartOfPrefabInstance(target))
                    {
                        Record(target);
                    }
                }
            }
        }

        /// <summary>
        /// The Hierarchy path, from <paramref name="root"/>, of every
        /// <see cref="Button"/> under it, inactive ones included, that has no
        /// <see cref="PressFeedback"/> on its own object or whose press has no
        /// configuration (Module 47). Empty when every button answers a press.
        /// </summary>
        public static IReadOnlyList<string> ButtonsWithoutPress(GameObject root)
        {
            var missing = new List<string>();
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                var press = button.GetComponent<PressFeedback>();
                if (press == null || press.Config == null)
                {
                    missing.Add(HierarchyPath(root.transform, button.transform));
                }
            }

            return missing;
        }

        /// <summary><paramref name="target"/>'s path from <paramref name="root"/>, the root's own name first.</summary>
        private static string HierarchyPath(Transform root, Transform target)
        {
            var path = target.name;
            var current = target;
            while (current != root && current.parent != null)
            {
                current = current.parent;
                path = $"{current.name}/{path}";
            }

            return path;
        }

        /// <summary>
        /// Refuses to save <paramref name="root"/> as <paramref name="path"/>
        /// while any of its buttons has no press (Module 47), naming the prefab
        /// and each button's path: a new button never slips through silently.
        /// </summary>
        private static void RequirePressFeedback(GameObject root, string path)
        {
            var missing = ButtonsWithoutPress(root);
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    $"{path} was not saved: these Buttons have no Press Feedback with a UI Config: {string.Join(", ", missing)}. " +
                    "Run Gate Rush → UI → Apply Hand-Made Prefab Settings for a hand-made button, or add the press where the builder makes the button.");
            }
        }

        /// <summary>A built button's press (Module 47), on <paramref name="owner"/>, the button's own object, reading the UI Config.</summary>
        private static void AddPressFeedback(GameObject owner, Sources sources)
        {
            var press = owner.AddComponent<PressFeedback>();
            SetReferences(press, (ConfigField, sources.Config));
        }

        private static RectTransform Nest(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return (RectTransform)instance.transform;
        }

        /// <summary>
        /// The layer gold flies to its counter in (Module 47), stretched over
        /// <paramref name="root"/> and last under it: its own canvas, sorting
        /// above every overlay — <see cref="CoinFlightView"/> sets the order
        /// from the screen's canvas at runtime — with no raycaster, so its
        /// coins take no input; and the view, with the interface's coin.
        /// </summary>
        private static CoinFlightView AddCoinFlight(Transform root, Sources sources)
        {
            var layer = UiBuilder.CreateRect(CoinFlightName, root);
            UiBuilder.Stretch(layer);
            layer.SetAsLastSibling();
            var canvas = layer.gameObject.AddComponent<Canvas>();

            // Built with no canvas above it, this canvas is a root one, whose
            // overrideSorting setter does nothing, so the flag is written to
            // its serialized property: it takes effect once the view sits
            // under the screen's canvas. CoinFlightView sets both again there.
            using (var serialized = new SerializedObject(canvas))
            {
                Property(serialized, CanvasOverrideSortingProperty).boolValue = true;
                Property(serialized, CanvasSortingOrderProperty).intValue = sources.Config.CoinFlightSortingOffset;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var view = layer.gameObject.AddComponent<CoinFlightView>();
            SetReferences(view, (ConfigField, sources.Config), (CoinSpriteField, sources.Coin), (CoinLayerField, canvas));
            return view;
        }

        /// <summary>
        /// A canvas of its own on a gold pill (Module 47), sorting with its
        /// parent until a coin flight lifts it over a scrim: its count and its
        /// pop rebuild only the pill. The level HUD's pill takes no input, so
        /// it needs no raycaster.
        /// </summary>
        private static void AddPillCanvas(RectTransform pill)
        {
            var canvas = pill.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = false;
        }

        private static RectTransform NestStretched(GameObject prefab, Transform parent, bool isActive)
        {
            var rect = Nest(prefab, parent);
            UiBuilder.Stretch(rect);
            Record(rect);
            rect.gameObject.SetActive(isActive);
            Record(rect.gameObject);
            return rect;
        }

        /// <summary>Keeps a change made to a nested instance as that instance's override.</summary>
        private static void Record(Object instanceObject)
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(instanceObject);
        }

        private static TMP_Text SetNestedLabel(RectTransform button, string text)
        {
            var label = Single<TMP_Text>(button.gameObject, button.name);
            label.text = text;
            Record(label);
            return label;
        }

        /// <summary>
        /// The lock (Module 43): a <paramref name="size"/> square centred on
        /// <paramref name="icon"/>, its own child so dimming the icon leaves it
        /// whole, drawn in its own colours and saved hidden.
        /// </summary>
        private static GameObject AddLock(RectTransform icon, Sources sources, float size)
        {
            var lockRect = UiBuilder.CreateRect(LockName, icon);
            UiBuilder.PlaceCentered(lockRect, new Vector2(size, size));
            UiBuilder.AddIcon(lockRect, sources.Lock, ParseColor(IconColorHex));
            lockRect.gameObject.SetActive(false);
            return lockRect.gameObject;
        }

        /// <summary>
        /// A scroll view's viewport, filling <paramref name="scroll"/>:
        /// RectMask2D clips, fading the list out over
        /// <paramref name="softness"/> at its edges, and the clear image
        /// catches drags that start between the items, so the whole viewport
        /// scrolls.
        /// </summary>
        private static RectTransform AddViewport(RectTransform scroll, Vector2Int softness)
        {
            var viewport = UiBuilder.CreateRect(ViewportName, scroll);
            UiBuilder.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>().softness = softness;
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = ParseColor(ViewportColorHex);
            viewportImage.raycastTarget = true;
            return viewport;
        }

        /// <summary>A vertical Scroll Rect on <paramref name="scroll"/> at the builder's scroll sensitivity.</summary>
        private static ScrollRect AddVerticalScroll(RectTransform scroll, RectTransform viewport, RectTransform content)
        {
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = ScrollSensitivity;
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            return scrollRect;
        }

        /// <summary>
        /// A 9-sliced <paramref name="sprite"/> on <paramref name="rect"/> in
        /// <paramref name="colorHex"/>, its borders drawn at
        /// <paramref name="pixelsPerUnitMultiplier"/>; not a raycast target.
        /// </summary>
        private static Image AddSliced(RectTransform rect, Sprite sprite, string colorHex, float pixelsPerUnitMultiplier)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            image.color = ParseColor(colorHex);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Spans <paramref name="rect"/> over its parent's full height, from <paramref name="left"/> to <paramref name="right"/> in from its sides.</summary>
        private static void HorizontalBand(RectTransform rect, float left, float right)
        {
            UiBuilder.Stretch(rect);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(-right, 0f);
        }

        /// <summary>Anchors <paramref name="rect"/> across its parent's bottom edge, <paramref name="inset"/> in from both sides.</summary>
        private static void BottomStretch(RectTransform rect, float inset, float posY, float height)
        {
            rect.anchorMin = new Vector2(AnchorLow, AnchorLow);
            rect.anchorMax = new Vector2(AnchorHigh, AnchorLow);
            rect.pivot = new Vector2(AnchorMid, AnchorLow);
            rect.anchoredPosition = new Vector2(0f, posY);
            rect.sizeDelta = new Vector2(-(inset + inset), height);
        }

        /// <summary>
        /// A grid of <paramref name="columns"/> cells of <paramref name="cell"/>
        /// size on <paramref name="content"/>, with one gap between the columns
        /// and at both sides, all equal, so the grid is centred in a viewport
        /// <paramref name="viewportWidth"/> wide with the cells at their own
        /// size; the content grows with its rows. Its top and bottom padding
        /// are at least <see cref="SoftScrollEdgeUnits"/>, so the viewport's
        /// soft edge fades no cell at rest. Returns the grid, whose padding
        /// says where its first cell stands.
        /// </summary>
        private static GridLayoutGroup AddCenteredGrid(RectTransform content, Vector2 cell, int columns, float viewportWidth, string cellName)
        {
            var gap = (viewportWidth - columns * cell.x) / (columns + 1);
            if (gap < 0f)
            {
                throw new InvalidOperationException(
                    $"{columns} {cellName}s of width {cell.x} do not fit the grid's {viewportWidth} units.");
            }

            var padding = Mathf.FloorToInt(gap);
            var edgePadding = Mathf.Max(padding, SoftScrollEdgeUnits);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.cellSize = cell;
            grid.spacing = new Vector2(gap, gap);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(padding, padding, edgePadding, edgePadding);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return grid;
        }

        /// <summary>A vertical layout that sizes its children to its width and to their preferred heights.</summary>
        private static VerticalLayoutGroup AddColumn(RectTransform rect)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = StoreSpacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        /// <summary>
        /// Gives <paramref name="label"/>, white text straight on the painting,
        /// the outlined material with its soft underlay, so it reads on any
        /// part of the picture.
        /// </summary>
        private static void UseOutlinedText(TMP_Text label, Sources sources)
        {
            label.fontSharedMaterial = sources.OutlinedText;
        }

        /// <summary>
        /// Creates or updates the outlined text material at
        /// <see cref="OutlinedTextMaterialPath"/>: a copy of
        /// <paramref name="font"/>'s own material, so it samples the same
        /// atlas, with the theme's purple outline and a soft dark underlay a
        /// little below the letters. Saved only when it differs.
        /// </summary>
        /// <remarks>
        /// The values stay within what the atlas's padding supports, so no
        /// glyph edge clips: the interface font is sampled at
        /// <see cref="InterfaceFont.SamplingPointSize"/> points with a padding
        /// of <see cref="InterfaceFont.Padding"/>, which TMP reads as a range
        /// of 1 — outline and face dilate with the bold weight come to 0.49,
        /// and the underlay's offset, dilate and softness to 0.9. At the
        /// font's scale that padding reaches about 6 percent farther on screen
        /// than Fredoka's did, so the values draw nearly as they did.
        /// </remarks>
        private static Material WriteOutlinedTextMaterial(TMP_FontAsset font)
        {
            var source = font.material;
            if (source == null)
            {
                throw new InvalidOperationException($"{font.name} has no material to outline. Nothing was written.");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(OutlinedTextMaterialPath);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, OutlinedTextMaterialPath);
            }

            var before = new Material(material);
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
            material.SetColor(OutlineColorProperty, ParseColor(TextOutlineColorHex));
            material.SetFloat(OutlineWidthProperty, TextOutlineWidth);
            material.SetFloat(FaceDilateProperty, TextFaceDilate);
            material.SetColor(UnderlayColorProperty, ParseColor(TextUnderlayColorHex));
            material.SetFloat(UnderlayOffsetXProperty, TextUnderlayOffsetX);
            material.SetFloat(UnderlayOffsetYProperty, TextUnderlayOffsetY);
            material.SetFloat(UnderlayDilateProperty, TextUnderlayDilate);
            material.SetFloat(UnderlaySoftnessProperty, TextUnderlaySoftness);
            material.EnableKeyword(UnderlayKeyword);

            if (!HasSameLook(before, material))
            {
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }

            Object.DestroyImmediate(before);
            return material;
        }

        /// <summary>
        /// True when every channel of <paramref name="a"/> and <paramref name="b"/>
        /// is within <see cref="ColourChannelTolerance"/>: a colour read back
        /// from a saved material may differ from its constant in the last
        /// float digits, which must not count as a change.
        /// </summary>
        private static bool IsSameColour(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) <= ColourChannelTolerance && Mathf.Abs(a.g - b.g) <= ColourChannelTolerance
            && Mathf.Abs(a.b - b.b) <= ColourChannelTolerance && Mathf.Abs(a.a - b.a) <= ColourChannelTolerance;

        /// <summary>True when <paramref name="a"/> and <paramref name="b"/> have the same shader, keywords and outline and underlay values.</summary>
        private static bool HasSameLook(Material a, Material b)
        {
            if (a.shader != b.shader || a.IsKeywordEnabled(UnderlayKeyword) != b.IsKeywordEnabled(UnderlayKeyword))
            {
                return false;
            }

            foreach (var color in new[] { OutlineColorProperty, UnderlayColorProperty })
            {
                if (!IsSameColour(a.GetColor(color), b.GetColor(color)))
                {
                    return false;
                }
            }

            foreach (var value in new[]
                     {
                         OutlineWidthProperty, FaceDilateProperty, UnderlayOffsetXProperty, UnderlayOffsetYProperty, UnderlayDilateProperty,
                         UnderlaySoftnessProperty
                     })
            {
                if (!Mathf.Approximately(a.GetFloat(value), b.GetFloat(value)))
                {
                    return false;
                }
            }

            return a.mainTexture == b.mainTexture;
        }

        /// <summary>A one-line, centred label in the Button Primary font; not a raycast target (<see cref="UiBuilder.AddLabel"/>).</summary>
        private static TextMeshProUGUI AddText(RectTransform rect, Sources sources, string text, float fontSize, string colorHex)
        {
            var label = UiBuilder.AddLabel(rect, sources.Font, fontSize, ParseColor(colorHex), false);
            label.text = text;
            return label;
        }

        /// <summary>A centred label that wraps within its rect, in the Button Primary font.</summary>
        private static TextMeshProUGUI AddWrappingText(RectTransform rect, Sources sources, string text, float fontSize, string colorHex)
        {
            var label = UiBuilder.AddLabel(rect, sources.Font, fontSize, ParseColor(colorHex), true);
            label.text = text;
            return label;
        }

        /// <summary>
        /// The Image a Button Primary instance draws its face with, whose
        /// sprite an instance replaces for <paramref name="purpose"/>; throws
        /// when the button's target graphic is not an Image.
        /// </summary>
        private static Image FaceOf(Button button, string purpose)
        {
            // Compared with ==, not ??, so Unity's destroyed-object null counts.
            var face = button.image;
            if (face == null)
            {
                throw new InvalidOperationException($"{ButtonPrimaryName}'s Button has no Image as its target graphic for {purpose}.");
            }

            return face;
        }

        private static void AddTint(GameObject owner, Graphic target, UiColorRole role)
        {
            var tint = owner.AddComponent<UiTint>();
            using (var serialized = new SerializedObject(tint))
            {
                Property(serialized, TintRoleField).intValue = (int)role;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            SetReferences(tint, (TintTargetField, target));
        }

        /// <summary>
        /// Assigns serialized object fields by name. A missing field, or a
        /// value the field's type does not take — which Unity would drop
        /// silently — throws.
        /// </summary>
        private static void SetReferences(Object component, params (string field, Object value)[] fields)
        {
            using (var serialized = new SerializedObject(component))
            {
                foreach (var (field, value) in fields)
                {
                    var property = Property(serialized, field);
                    property.objectReferenceValue = value;
                    if (property.objectReferenceValue == null)
                    {
                        throw new InvalidOperationException(
                            $"{component.GetType().Name}.{field} did not take {(value == null ? "null" : value.GetType().Name)}.");
                    }
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static SerializedProperty Property(SerializedObject serialized, string field)
        {
            return serialized.FindProperty(field)
                ?? throw new InvalidOperationException($"{serialized.targetObject.GetType().Name} has no serialized field '{field}'.");
        }

        private static T Single<T>(GameObject root, string what) where T : Component
        {
            var found = root.GetComponentsInChildren<T>(true);
            if (found.Length != 1)
            {
                throw new InvalidOperationException($"{what} must hold exactly one {typeof(T).Name}; it holds {found.Length}.");
            }

            return found[0];
        }

        /// <summary>Anchors <paramref name="rect"/> across its parent's top edge, <paramref name="inset"/> in from both sides.</summary>
        private static void TopStretch(RectTransform rect, float inset, float posY, float height)
        {
            rect.anchorMin = new Vector2(AnchorLow, AnchorHigh);
            rect.anchorMax = new Vector2(AnchorHigh, AnchorHigh);
            rect.pivot = new Vector2(AnchorMid, AnchorHigh);
            rect.anchoredPosition = new Vector2(0f, posY);
            rect.sizeDelta = new Vector2(-(inset + inset), height);
        }

        private static Color ParseColor(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var color))
            {
                throw new InvalidOperationException($"'{hex}' is not an HTML colour.");
            }

            return color;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprites = new List<Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    sprites.Add(sprite);
                }
            }

            if (sprites.Count != 1)
            {
                throw new InvalidOperationException(
                    $"{path} must import as exactly one sprite (Sprite Mode: Single); it has {sprites.Count}. Nothing was written.");
            }

            return sprites[0];
        }

        /// <summary><paramref name="sprite"/>, refused when it has no slice border, naming it as <paramref name="what"/>.</summary>
        private static Sprite RequireSliced(Sprite sprite, string what)
        {
            if (sprite == null || sprite.border == Vector4.zero)
            {
                throw new InvalidOperationException(
                    $"{what} is drawn 9-sliced, so it needs a border; run Gate Rush → UI → Build UI Art. Nothing was written.");
            }

            return sprite;
        }

        private static JokerIcons LoadJokerIcons()
        {
            var icons = AssetDatabase.LoadAssetAtPath<JokerIcons>(JokerIconsPath);
            if (icons == null)
            {
                throw new InvalidOperationException(
                    $"{JokerIconsPath} is missing (Create > Gate Rush > Joker Icons). Nothing was written.");
            }

            var problems = icons.Problems();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException($"{JokerIconsPath} has problems: {string.Join(" ", problems)} Nothing was written.");
            }

            return icons;
        }

        /// <summary>
        /// The Avatar Catalog, which must report no problem and whose every
        /// sprite must import as exactly one sprite, as every sprite the build
        /// reads must.
        /// </summary>
        private static AvatarCatalog LoadAvatarCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AvatarCatalog>(AvatarCatalogPath);
            if (catalog == null)
            {
                throw new InvalidOperationException(
                    $"{AvatarCatalogPath} is missing (Gate Rush > UI > Fill Avatar Catalog). Nothing was written.");
            }

            var problems = catalog.Problems();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException($"{AvatarCatalogPath} has problems: {string.Join(" ", problems)} Nothing was written.");
            }

            for (var i = 0; i < catalog.Count; i++)
            {
                LoadSprite(AssetDatabase.GetAssetPath(catalog.SpriteAt(i)));
            }

            return catalog;
        }

        private static GameObject LoadHandMade(string name)
        {
            var path = PrefabPath(HandMadeFolder, name);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path)
                ?? throw new InvalidOperationException($"{path} is missing. Nothing was written.");
        }

        /// <summary>One of Profile's statistics: its label and its value.</summary>
        private readonly struct StatisticParts
        {
            public StatisticParts(TMP_Text label, TMP_Text value)
            {
                Label = label;
                Value = value;
            }

            public TMP_Text Label { get; }
            public TMP_Text Value { get; }
        }

        /// <summary>The saved bars and pages Front End nests.</summary>
        private readonly struct FrontEndParts
        {
            public FrontEndParts(GameObject topBar, GameObject tabBar, GameObject store, GameObject home, GameObject leaderboard)
            {
                TopBar = topBar;
                TabBar = tabBar;
                Store = store;
                Home = home;
                Leaderboard = leaderboard;
            }

            public GameObject TopBar { get; }
            public GameObject TabBar { get; }
            public GameObject Store { get; }
            public GameObject Home { get; }
            public GameObject Leaderboard { get; }
        }

        /// <summary>The saved overlay prefabs Front End nests, in stacking order.</summary>
        private readonly struct OverlayAssets
        {
            public OverlayAssets(
                GameObject settings, GameObject levels, GameObject lives, GameObject notEnoughGold, GameObject message, GameObject testPurchase,
                GameObject winStreak, GameObject streakReward, GameObject profile, GameObject endOfContent)
            {
                Profile = profile;
                EndOfContent = endOfContent;
                Settings = settings;
                Levels = levels;
                Lives = lives;
                NotEnoughGold = notEnoughGold;
                Message = message;
                TestPurchase = testPurchase;
                WinStreak = winStreak;
                StreakReward = streakReward;
            }

            public GameObject Settings { get; }
            public GameObject Levels { get; }
            public GameObject Lives { get; }
            public GameObject NotEnoughGold { get; }
            public GameObject Message { get; }
            public GameObject TestPurchase { get; }
            public GameObject WinStreak { get; }
            public GameObject StreakReward { get; }
            public GameObject Profile { get; }
            public GameObject EndOfContent { get; }
        }

        /// <summary>The saved overlay prefabs Level UI nests: the stack's, in stacking order, and the level's two panels.</summary>
        private readonly struct LevelOverlayAssets
        {
            public LevelOverlayAssets(
                GameObject notEnoughGold, GameObject goldPacks, GameObject testPurchase, GameObject message, GameObject result,
                GameObject confirm)
            {
                NotEnoughGold = notEnoughGold;
                GoldPacks = goldPacks;
                TestPurchase = testPurchase;
                Message = message;
                Result = result;
                Confirm = confirm;
            }

            public GameObject NotEnoughGold { get; }
            public GameObject GoldPacks { get; }
            public GameObject TestPurchase { get; }
            public GameObject Message { get; }
            public GameObject Result { get; }
            public GameObject Confirm { get; }
        }
    }
}
