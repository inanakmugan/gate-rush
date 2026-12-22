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
    /// <para><b>The streak bar sits inside Home Page without writing it.</b>
    /// It is nested under the Home Page instance's Streak Area in Front End,
    /// where it is recorded as an object added to that instance.</para>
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
        private const string HomePageName = "Home Page";
        private const string LevelButtonName = "Level Button";
        private const string TabBarName = "Tab Bar";
        private const string TopBarName = "Top Bar";

        // The child of Button Round that the sound looks replace.
        private const string ButtonRoundIconName = "Icon";

        // The child of Home Page the streak bar is placed under.
        private const string StreakAreaName = "Streak Area";

        // Built prefabs.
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
        private const string SoundOnLookName = "Sound On Look";
        private const string SoundOffLookName = "Sound Off Look";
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
        private const string CardSubLabelName = "Sub";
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
        private const string HighlightName = "Highlight";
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
        private const string HeadlineName = "Headline";
        private const string PrizesName = "Prizes";
        private const string PrizeLabelName = "Label";
        private const string HapticsRowName = "Haptics Row";
        private const string HapticsOnLookName = "Haptics On Look";
        private const string HapticsOffLookName = "Haptics Off Look";
        private const string PrivacyRowName = "Privacy Row";
        private const string CrossName = "Cross";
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
        private const string LoseLifeName = "Lose a life";
        private const string KeepPlayingName = "Keep playing";

        // Texts. Labels the game overwrites from the state only show in the
        // Editor; those it sets from the UI Config are written from it.
        private const string StoreTitle = "Store";
        private const string LeaderboardTitle = "Leaderboard";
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
        private const string StreakRewardTitle = "Streak Reward";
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
        private const int PlaceholderMarkerCount = 2;
        private const int StreakPlaceholder = 4;
        private const int BestStreakPlaceholder = 7;

        // Placeholders for Profile: a name, and statistics of a player some
        // way into the campaign, with lifetime gold that shows a separator.
        private const string NamePlaceholder = "Player";
        private const int LevelsCompletedPlaceholder = 12;
        private const int CampaignLevelPlaceholder = 13;
        private const int LifetimeGoldPlaceholder = 1250;

        // The placeholder Leaderboard Row: the first rank, so its medal shows,
        // with a score that shows a separator.
        private const int RankPlaceholder = 1;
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
        private const string RibbonLabelColorHex = "#FFFFFF";
        private const string ViewportColorHex = "#FFFFFF00";
        private const string PanelColorHex = "#FFFFFF";

        // The cross over the haptics phone: red, since a white cross would not
        // show on the white phone.
        private const string HapticsCrossColorHex = "#E8384F";

        // Under Profile's name field, on the light panel: the muted hint and
        // the refusal line, dark enough to read there (the Module 45
        // follow-up).
        private const string NameHintColorHex = "#5B4A85";
        private const string NameRefusalColorHex = "#C62838";

        // In Profile's name field, on the dark pill: the white name and
        // caret, and the selection in the theme's blue, under which the
        // white name still reads.
        private const string NameTextColorHex = "#FFFFFF";
        private const string NameCaretColorHex = "#FFFFFF";
        private const string NameSelectionColorHex = "#36A3F099";

        // The "-1" beside the heart on the result panel after a campaign loss.
        private const string LifeLostColorHex = "#E8384F";

        // White text straight on the painting — the Store's section headers
        // and test store line, the Leaderboard's subtitle — uses this material
        // preset: the button font's own material with the theme's purple outline and a soft dark
        // underlay a little below the letters. The build creates it in
        // Assets/Art/Fonts, and Unity makes its .meta. The values stay within
        // the Fredoka atlas's padding (see WriteOutlinedTextMaterial).
        private const string OutlinedTextMaterialPath = "Assets/Art/Fonts/Fredoka-Bold SDF - Outline Underlay.mat";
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

        // Module 45: each sliced image's Pixels Per Unit Multiplier, so the
        // sprite's borders (InterfaceArtImportRules, at 100 pixels a unit)
        // are drawn at a size that reads on the image and fits it: a
        // border is its pixels divided by the multiplier, in canvas units,
        // and a border pair must stay within the image's side.
        // The overlay panels, 820 to 900 wide: corners about 68 units.
        private const float OverlayPanelPixelsPerUnitMultiplier = 0.8f;

        // The panel on cards and rows 120 to 200 units tall: 109 of border.
        private const float CardPanelPixelsPerUnitMultiplier = 1f;

        // Profile's name field, the pill 120 tall: 111 units of border.
        private const float NameFieldPixelsPerUnitMultiplier = 1.1f;

        // The Store's 220 by 52 ribbon: borders of 41 by 21 units.
        private const float RibbonPixelsPerUnitMultiplier = 2.5f;

        // The streak bar's 36-unit track and its fill: 34 units of border.
        private const float BarPixelsPerUnitMultiplier = 1.25f;

        // The plain rounded rectangle at its own scale: 13 units of border.
        private const float PlainPixelsPerUnitMultiplier = 1f;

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

        // Store and Leaderboard pages.
        private const float PageTitleFontSize = 90f;
        private const float PageTitlePosY = -20f;
        private const float PageTitleHeight = 140f;

        // The Store's scroll and sections.
        private const float StoreSideInset = 40f;
        private const int StoreBottomPadding = 40;
        private const float StoreSpacing = 24f;
        private const float SectionHeaderHeight = 90f;
        private const float SectionHeaderFontSize = 60f;
        private const float TestStoreNoteHeight = 120f;

        // One line, outlined, straight on the painting.
        private const float TestStoreNoteFontSize = 32f;

        // Every Store card. Its width is the layout's; this one is the Gold
        // Pack Card prefab's own, for the Editor.
        private const float CardPreviewWidth = 1000f;
        private const float CardHeight = 200f;
        private const float CardIconSize = 140f;
        private const float CardIconInset = 30f;
        private const float CardTextLeft = 200f;
        private const float CardTextRight = 360f;
        private const float CardTitleFontSize = 60f;
        private const float CardNameFontSize = 56f;
        private const float CardSubFontSize = 44f;
        private const float CardButtonWidth = 300f;
        private const float CardButtonHeight = 130f;
        private const float CardButtonInset = 30f;
        private const float ButtonCoinSize = 64f;
        private const float ButtonCoinInset = 30f;
        private const float ButtonLabelCoinShift = 70f;

        // A buy button showing text alone ("Full") centres it on the face,
        // which sits above the rect's centre: the rectangle sprites have 9
        // pixels of outline at the top and 19 of lip and outline at the foot,
        // drawn at their own scale, so the face's middle is 5 units higher.
        private const float ButtonFaceRaise = 5f;
        private const float RibbonWidth = 220f;
        private const float RibbonHeight = 52f;
        private const float RibbonFontSize = 34f;

        // Every overlay.
        private const float OverlayTitleFontSize = 80f;
        private const float OverlayTitlePosY = -30f;
        private const float OverlayTitleHeight = 110f;
        // The close button fully inside the panel, this far in from its
        // top-right corner at every panel size: the introduction card's
        // placement (RuntimeConfig's Intro Panel Padding Units). The title
        // keeps TitleCloseGap clear of it and shrinks no further than
        // OverlayTitleMinFontSize to fit.
        private const float CloseButtonInset = 40f;
        private const float TitleCloseGap = 10f;
        private const float OverlayTitleMinFontSize = 56f;
        private const float PanelButtonPosY = 70f;
        private const float OverlayTextInset = 60f;

        // Settings overlay: the Haptics row under the Sound row, and the
        // Privacy row (Module 49) under that, each one row height and a gap
        // lower. The panel grew by one row and a gap for Privacy, so Levels
        // at its foot keeps the room it had under Haptics.
        private const float SettingsPanelWidth = 820f;
        private const float SoundRowInset = 80f;
        private const float SoundRowPosY = -200f;
        private const float SoundRowHeight = 140f;
        private const float SettingsRowSpacing = 40f;
        private const float HapticsRowPosY = SoundRowPosY - SoundRowHeight - SettingsRowSpacing;
        private const float PrivacyRowPosY = HapticsRowPosY - SoundRowHeight - SettingsRowSpacing;
        private const float SettingsPanelHeight = 880f + SoundRowHeight + SettingsRowSpacing;
        private const float SoundLabelWidthFraction = 0.5f;
        private const float SoundLabelFontSize = 64f;

        // Each Settings look's glyph box moved right by this share of the
        // button's width, so its drawn shape is centred: Button Round's glyph
        // box is tuned for plus.png, whose opaque bounds centre at 0.52 of the
        // file, against audioOn's 0.50, audioOff's 0.38 (the speaker alone)
        // and phone's 0.49. The haptics cross moves with its phone.
        private const float SoundOnGlyphShift = 0.015f;
        private const float SoundOffGlyphShift = 0.105f;
        private const float PhoneGlyphShift = 0.0225f;

        // The cross over the haptics phone: inset by this fraction of the
        // icon on every side, so it covers its middle 70%.
        private const float HapticsCrossInset = 0.15f;

        // Avatar Button, one cell of Profile's grid. The grid sets its size;
        // this one is the prefab's own, the same, for the Editor.
        private const float AvatarCellSize = 140f;
        private const float AvatarIconInset = 6f;

        // The chosen avatar's ring over its disc (the Module 45 follow-up):
        // 160 across, so its hole, two thirds of it, covers the disc's rim
        // and the ring shows outside it, within the grid's 20-unit gaps.
        private const float AvatarSelectedOutset = 10f;

        // Profile overlay.
        private const float ProfilePanelWidth = 900f;
        private const float ProfilePanelHeight = 1600f;
        private const float ProfileAvatarSize = 260f;
        private const float ProfileAvatarPosY = -160f;
        private const float NameFieldWidth = 640f;
        private const float NameFieldHeight = 120f;
        private const float NameFieldPosY = -440f;
        private const float NameFieldTextInset = 24f;
        private const float NameFontSize = 64f;
        private const float NameHintPosY = -570f;
        private const float NameRefusalPosY = -620f;
        private const float NameLineHeight = 50f;
        private const float NameLineFontSize = 36f;
        private const float ProfileGridTop = 690f;
        private const float ProfileGridBottom = 420f;
        private const int ProfileGridColumns = 5;
        private const float StatisticsInset = 40f;
        private const float StatisticsPosY = 40f;
        private const float StatisticsHeight = 340f;
        private const float StatisticLabelFontSize = 40f;
        private const float StatisticValueFontSize = 60f;

        // Levels overlay.
        private const float LevelsPanelWidth = 900f;
        private const float LevelsPanelHeight = 1400f;
        private const float ScrollInset = 40f;
        private const float ScrollTop = 160f;
        private const int LevelGridColumns = 4;

        // Lives overlay. Every PosY is a top edge, down from the panel's top:
        // the heart spans 160 to 310 (its width the sprite's own aspect, so
        // Preserve Aspect leaves no room around it; the count scaled with it,
        // 48 in a 120 heart), "Next life in" 330 to 390 and the wait 410 to
        // 500, all clear of the title above and of Refill at the foot, whose
        // top is 580.
        private const float LivesPanelWidth = 820f;
        private const float LivesPanelHeight = 800f;
        private const float HeartHeight = 150f;
        private const float HeartPosY = -160f;
        private const float LivesOverlayCountFontSize = 60f;
        private const float NextLifePosY = -330f;
        private const float NextLifeHeight = 60f;
        private const float NextLifeFontSize = 44f;
        private const float StatusPosY = -410f;
        private const float StatusHeight = 90f;
        private const float StatusFontSize = 56f;

        // Message overlay. A short message, a failed purchase, at the short
        // size; a long one, the privacy text (Module 49), at the tall size:
        // the text box and the panel taller by the same amount, so OK stays
        // at the foot. The privacy text measures 14 lines (about 813 units)
        // at 48 in the 700-unit box with Fredoka Bold's advances, and 12
        // lines (581) at 40; the box holds 14 lines with room for kerning.
        // The text shrinks toward the minimum only when it would not fit.
        private const float MessagePanelWidth = 820f;
        private const float MessagePanelHeight = 620f;
        private const float MessageTextPosY = -170f;
        private const float MessageTextHeight = 240f;
        private const float MessageTextFontSize = 48f;
        private const float MessageTextMinFontSize = 40f;
        private const float MessageLongTextHeight = 880f;
        private const float MessageLongPanelHeight = MessagePanelHeight + MessageLongTextHeight - MessageTextHeight;

        // End of Content overlay (Module 49), in the shared frame with its
        // close button. Its title, "You finished every level!", is 629 units
        // wide at the frame's 56 minimum, wider than the 560 the close button
        // leaves it on a 900 panel, so here it wraps onto two lines in a
        // taller title box, and Restart sits at the foot. The panel keeps
        // the result panel's gap, PanelButtonPosY, between the two: the
        // title's foot is 30 + 160 = 190 down and Restart's top, Button
        // Primary being 150 tall, 70 + 150 = 220 up, so the panel is
        // 190 + 70 + 220 = 480.
        private const float EndOfContentPanelWidth = 900f;
        private const float EndOfContentPanelHeight = 480f;
        private const float EndOfContentTitleHeight = 160f;

        // Not Enough Gold overlay.
        private const float NotEnoughGoldPanelWidth = 820f;
        private const float NotEnoughGoldPanelHeight = 800f;
        private const float CoinStackSize = 220f;
        private const float CoinStackPosY = -150f;
        private const float ShortfallPosY = -400f;
        private const float ShortfallHeight = 140f;
        private const float ShortfallFontSize = 52f;

        // Test Purchase overlay.
        private const float TestPurchasePanelWidth = 860f;
        private const float TestPurchasePanelHeight = 780f;
        private const float OfferPosY = -170f;
        private const float OfferHeight = 110f;
        private const float OfferFontSize = 56f;
        private const float NotePosY = -300f;
        private const float NoteHeight = 200f;
        private const float NoteFontSize = 44f;
        private const float SheetButtonWidth = 340f;
        private const float SheetButtonHeight = 140f;
        private const float SheetButtonOffsetX = 200f;

        // Streak Marker, centred on the bar's track at its reward's place: a
        // round base, and on the next reward the gold ring, 112 across, over
        // the base, its hole (two thirds of it) covering the base's rim. The
        // ring stays inside the 200-unit bar, clear of the line under it.
        private const float MarkerSize = 84f;
        private const float MarkerHighlightOutset = 14f;
        private const float MarkerIconSize = 56f;
        private const float MarkerCountWidth = 56f;
        private const float MarkerCountHeight = 34f;
        private const float MarkerCountFontSize = 30f;
        private const float CheckWidth = 40f;
        private const float CheckHeight = 36f;
        private const float CheckOffset = 14f;

        // Streak Bar. Front End stretches it to Home Page's Streak Area; this
        // size is the area's at the reference resolution, for the Editor. The
        // track's right inset leaves room for half of the last marker.
        private const float StreakBarPreviewWidth = 1000f;
        private const float StreakBarPreviewHeight = 200f;
        private const float FireInset = 20f;
        private const float FireSize = 110f;
        private const float StreakCountLeft = 140f;
        private const float StreakCountWidth = 80f;
        private const float StreakCountFontSize = 64f;
        private const float TrackLeft = 240f;
        private const float TrackRight = 70f;
        private const float TrackRaise = 30f;
        private const float TrackHeight = 36f;
        private const float LineLeft = 240f;
        private const float LineRight = 20f;
        private const float LineBottom = 10f;
        private const float LineHeight = 56f;
        private const float LineFontSize = 40f;

        // Streak Ladder Row. Its width is the ladder's; this one is the
        // prefab's own, for the Editor.
        private const float LadderRowPreviewWidth = 780f;
        private const float LadderRowHeight = 140f;
        private const float LadderWinsLeft = 30f;
        private const float LadderWinsWidth = 200f;
        private const float LadderIconLeft = 240f;
        private const float LadderIconSize = 90f;
        private const float LadderRewardLeft = 350f;
        private const float LadderRewardRight = 230f;
        private const float LadderStateInset = 30f;
        private const float LadderStateWidth = 200f;
        private const float LadderFontSize = 48f;
        private const float LadderStateFontSize = 44f;

        // Win Streak overlay. The Module 45 follow-up sizes the panel to the
        // default reward table, so the rule sits LadderRuleGap under the last
        // ladder row; a longer table scrolls.
        private const float WinStreakPanelWidth = 900f;
        private const float StreakLinePosY = -160f;
        private const float StreakLineHeight = 80f;
        private const float StreakLineFontSize = 56f;
        private const float LadderTop = 270f;
        private const float LadderSpacing = 20f;
        private const float RulePosY = 50f;
        private const float RuleHeight = 160f;
        private const float RuleFontSize = 40f;
        private const float LadderRuleGap = 20f;
        private const float LadderBottom = RulePosY + RuleHeight + LadderRuleGap;

        // Streak Prize. Its width is the column's; this one is the prefab's
        // own, for the Editor. The icon and the label are centred as a group,
        // PrizeSpacing apart.
        private const float PrizePreviewWidth = 700f;
        private const float PrizeHeight = 110f;
        private const float PrizeIconSize = 90f;
        private const float PrizeSpacing = 20f;
        private const float PrizeFontSize = 56f;

        // Streak Reward overlay: tall enough for one line per joker kind
        // between the headline and Collect.
        private const float StreakRewardPanelWidth = 820f;
        private const float StreakRewardPanelHeight = 1040f;
        private const float RewardFireSize = 140f;
        private const float RewardFirePosY = -140f;
        private const float HeadlinePosY = -300f;
        private const float HeadlineHeight = 90f;
        private const float HeadlineFontSize = 56f;
        private const float PrizesPosY = -410f;

        // The Leaderboard Row: the medal, the rank, the avatar and the name
        // from the left; the coin and the score from the right.
        private const float LeaderboardRowPreviewWidth = 1000f;
        private const float LeaderboardRowHeight = 140f;
        private const float RowMedalLeft = 20f;
        private const float RowMedalSize = 72f;
        private const float RowRankLeft = 92f;
        private const float RowRankWidth = 80f;
        private const float RowRankFontSize = 52f;
        private const float RowAvatarLeft = 180f;
        private const float RowAvatarSize = 110f;
        private const float RowNameLeft = 305f;
        private const float RowNameRight = 264f;
        private const float RowNameFontSize = 44f;
        private const float RowCoinRight = 196f;
        private const float RowCoinSize = 56f;
        private const float RowScoreRight = 24f;
        private const float RowScoreWidth = 160f;
        private const float RowScoreFontSize = 48f;

        // The Leaderboard page: the simulated line under the title, the list
        // under it, and the status line and Retry in the middle.
        private const float LeaderboardInset = 40f;
        private const float LeaderboardNotePosY = PageTitlePosY - PageTitleHeight;
        private const float LeaderboardNoteHeight = 100f;
        private const float LeaderboardNoteFontSize = 40f;
        private const float LeaderboardListGap = 20f;
        private const float LeaderboardListTop = -LeaderboardNotePosY + LeaderboardNoteHeight + LeaderboardListGap;
        private const float LeaderboardRowSpacing = 16f;
        private const int LeaderboardListBottomPadding = 40;
        private const float LeaderboardStatusWidth = 900f;
        private const float LeaderboardStatusHeight = 200f;
        private const float LeaderboardStatusFontSize = 52f;
        private const float LeaderboardRetryPosY = -180f;

        // Module 40: the in-level gold packs. The column of Gold Pack Cards
        // sits between the title and the test store line.
        private const float GoldPacksPanelWidth = 860f;
        private const float GoldPacksPanelHeight = 1100f;
        private const float PacksInset = 40f;
        private const float PacksTop = 160f;
        private const float PacksBottom = 200f;
        private const float GoldPacksNoteBottom = 40f;
        private const float GoldPacksNoteHeight = 140f;
        private const float GoldPacksNoteFontSize = 40f;

        // The level HUD's and the joker bar's measures are in
        // UiPrefabBuilder.Level.cs.

        /// <summary>
        /// The lives count inside the heart, on the hand-made Top Bar, through
        /// <see cref="HandMadePrefabSettings"/>.
        /// </summary>
        public const float LivesCountFontSize = 38f;

        // Module 43: a locked joker's lock on its Store card, centred on the
        // 140-unit card icon.
        private const float CardLockSize = 80f;

        // Module 41: the result panel. Under the title, the gold row (coin and
        // amount, centred) and the closing message; at the foot, one centred
        // row of Next, the two Restarts (one shows at a time) and Menu.
        private const float ResultPanelWidth = 900f;
        private const float ResultPanelHeight = 680f;
        private const float GoldRowPosY = -170f;
        private const float GoldRowHeight = 120f;
        private const float GoldRowSpacing = 16f;
        private const float GoldCoinSize = 96f;
        private const float GoldFontSize = 72f;
        private const float ClosingMessagePosY = -310f;
        private const float ClosingMessageHeight = 90f;
        private const float ClosingMessageFontSize = 52f;
        private const float ResultButtonWidth = 320f;
        private const float ResultButtonHeight = 140f;
        private const float ResultButtonGap = 30f;

        // The Module 45 follow-up: Menu close to the rectangular buttons'
        // height, so the widest row is 320 + 320 + 130 + 2 x 30 = 830 units;
        // and after a loss, between the title and the buttons, the large
        // hourglass and, under it, the heart with "-1".
        private const float ResultMenuButtonSize = 130f;
        private const float LossHourglassSize = 180f;
        private const float LifeLostGap = 10f;
        private const float LifeLostRowHeight = 90f;
        private const float LifeLostSpacing = 16f;
        private const float LifeLostFontSize = 64f;

        // The UI polish pass: the panel's size follows what it shows
        // (ResultPanelShape). The middle — the hourglass, and the heart under
        // it — sits ResultMiddleGap under the title's foot and over the
        // buttons' top, the gap the buttons keep from the panel's foot, and a
        // win with nothing in its middle keeps that gap between the title and
        // the buttons, its sides as far from the widest row. The campaign's
        // win keeps the panel it always had. The title's foot is 30 + 110 =
        // 140 down and the buttons' top 70 + 140 = 210 up, so a compact win
        // is 970 by 140 + 70 + 210 = 420, a loss 900 by 210 + 180 + 70 + 210
        // = 670 and a lost life 900 by 400 + 90 + 70 + 210 = 770. The panel's
        // slice borders, 54 + 54 by 51 + 58 pixels drawn at 0.8, take 135 by
        // 136 units, inside every one of them.
        private const float ResultMiddleGap = PanelButtonPosY;
        private const float ResultTitleFoot = -OverlayTitlePosY + OverlayTitleHeight;
        private const float ResultButtonsTop = PanelButtonPosY + ResultButtonHeight;
        private const float ResultWidestRow = 2f * ResultButtonWidth + ResultMenuButtonSize + 2f * ResultButtonGap;
        private const float LossHourglassTop = ResultTitleFoot + ResultMiddleGap;
        private const float LifeLostRowTop = LossHourglassTop + LossHourglassSize + LifeLostGap;
        private static readonly Vector2 RewardPanelSize = new Vector2(ResultPanelWidth, ResultPanelHeight);
        private static readonly Vector2 CompactPanelSize =
            new Vector2(ResultWidestRow + 2f * PanelButtonPosY, ResultTitleFoot + ResultMiddleGap + ResultButtonsTop);
        private static readonly Vector2 LossPanelSize =
            new Vector2(ResultPanelWidth, LossHourglassTop + LossHourglassSize + ResultMiddleGap + ResultButtonsTop);
        private static readonly Vector2 LifeLostPanelSize =
            new Vector2(ResultPanelWidth, LifeLostRowTop + LifeLostRowHeight + ResultMiddleGap + ResultButtonsTop);

        // Module 41: the confirmation. The line under the title; Keep playing
        // at the foot and Lose a life above it, both at Button Primary's own
        // size, as wide as "Keep playing" needs.
        private const float ConfirmPanelWidth = 860f;
        private const float ConfirmPanelHeight = 820f;
        private const float ConfirmLinePosY = -170f;
        private const float ConfirmLineHeight = 200f;
        private const float ConfirmLineFontSize = 52f;
        private const float ConfirmButtonGap = 30f;

        // The bar heights the layout was planned with. The build uses the
        // heights on the prefabs and only warns when they differ.
        private const float ExpectedTopBarHeight = 160f;
        private const float ExpectedTabBarHeight = 220f;

        // Serialized field names of the components wired here.
        private const string TintRoleField = "role";
        private const string TintTargetField = "target";
        private const string ThemeSurfaceField = "surface";
        private const string ThemeSpriteTargetField = "target";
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
        private const string SubLabelField = "subLabel";
        private const string CoinIconField = "coinIcon";
        private const string LockIconField = "lockIcon";
        private const string CoinLabelShiftField = "coinLabelShift";
        private const string TextOnlyRaiseField = "textOnlyRaise";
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
        private const string CheckField = "check";
        private const string HighlightField = "highlight";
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
        private const string ShortPanelSizeField = "shortPanelSize";
        private const string ShortTextHeightField = "shortTextHeight";
        private const string LongPanelSizeField = "longPanelSize";
        private const string LongTextHeightField = "longTextHeight";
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
        private const string RewardPanelSizeField = "rewardPanelSize";
        private const string CompactPanelSizeField = "compactPanelSize";
        private const string LossPanelSizeField = "lossPanelSize";
        private const string LifeLostPanelSizeField = "lifeLostPanelSize";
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
                PanelSpritePath, PillSpritePath, RibbonSpritePath, BarTrackSpritePath, BarFillSpritePath, RedButtonSpritePath,
                CoinSpritePath, CoinStackSpritePath, HeartSpritePath, FireSpritePath, HourglassSpritePath, LockSpritePath,
                GoldMedalSpritePath, SilverMedalSpritePath, BronzeMedalSpritePath, RingSelectSpritePath, MarkerBaseSpritePath,
                PlainSpritePath, RoundGlowSpritePath, RestartSpritePath, SoundOnSpritePath, SoundOffSpritePath, CheckSpritePath,
                PhoneSpritePath, CrossSpritePath, HomeSpritePath,
            };

            foreach (var name in new[]
                     {
                         ButtonCloseName, ButtonPrimaryName, ButtonRoundName, ButtonSecondaryName, HomePageName, LevelButtonName,
                         TabBarName, TopBarName,
                     })
            {
                inputs.Add(PrefabPath(HandMadeFolder, name));
            }

            inputs.AddRange(UiArtCommand.Paths(UiArtCommand.DefaultFolders).All);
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
        /// Builds the twenty-six prefabs into <paramref name="outputFolder"/>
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
            var saver = new PrefabSaver(sources, outputFolder);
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
                var ladderRow = saver.Save(BuildStreakLadderRow(scene, sources));
                var winStreak = saver.Save(BuildWinStreakOverlay(scene, sources, ladderRow));
                var streakPrize = saver.Save(BuildStreakPrize(scene, sources));
                var streakReward = saver.Save(BuildStreakRewardOverlay(scene, sources, streakPrize));
                var avatarButton = saver.Save(BuildAvatarButton(scene, sources));
                var profile = saver.Save(BuildProfileOverlay(scene, sources, avatarButton));
                var endOfContent = saver.Save(BuildEndOfContentOverlay(scene, sources));
                var overlays = new OverlayAssets(
                    settings, levels, lives, notEnoughGold, message, testPurchase, winStreak, streakReward, profile, endOfContent);
                saver.Save(BuildFrontEnd(scene, sources, storePage, leaderboardPage, streakBar, overlays));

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
            }

            return saver.Saved;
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
            private readonly List<SavedPrefab> saved = new List<SavedPrefab>();
            private readonly HashSet<string> savedPaths = new HashSet<string>(StringComparer.Ordinal);

            public PrefabSaver(Sources sources, string outputFolder)
            {
                this.sources = sources;
                this.outputFolder = outputFolder;
            }

            /// <summary>What this build saved, in order.</summary>
            public IReadOnlyList<SavedPrefab> Saved => saved;

            /// <summary>
            /// Gives every tinted graphic under <paramref name="root"/> its
            /// colour, saves <paramref name="root"/> as a prefab named after
            /// it when it differs from the saved one, destroys it, and
            /// returns the asset.
            /// </summary>
            public GameObject Save(GameObject root)
            {
                var path = PrefabPath(outputFolder, root.name);
                try
                {
                    RequirePressFeedback(root, path);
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
            NotEnoughGoldOverlayName, MessageOverlayName, TestPurchaseOverlayName, StreakMarkerName, StreakBarName,
            StreakLadderRowName, WinStreakOverlayName, StreakPrizeName, StreakRewardOverlayName, AvatarButtonName,
            ProfileOverlayName, FrontEndName, GoldPacksOverlayName, LevelHudName, JokerBarName, LevelUiName,
            ResultOverlayName, ConfirmOverlayName, EndOfContentOverlayName
        };

        private static string PrefabPath(string folder, string name) => $"{folder}/{name}{PrefabExtension}";

        private static GameObject BuildPage(Scene scene, Sources sources, string name, string title)
        {
            var root = CreateRoot(name, scene, sources.Layer);
            var titleRect = UiBuilder.CreateRect(TitleName, root.transform);
            TopStretch(titleRect, 0f, PageTitlePosY, PageTitleHeight);
            AddText(titleRect, sources, title, PageTitleFontSize, PageTitleColorHex);
            return root;
        }

        /// <summary>
        /// One gold pack's card, the prefab the Store instantiates per offer:
        /// the coin stack, the amount, the ribbon and the price button.
        /// </summary>
        private static GameObject BuildGoldPackCard(Scene scene, Sources sources)
        {
            var root = CreateRoot(GoldPackCardName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(CardPreviewWidth, CardHeight));
            AddCardFrame(rect, sources);

            AddCardIcon(rect, sources.CoinStack);

            var amountRect = UiBuilder.CreateRect(AmountName, rect);
            CardTextBand(amountRect, AnchorLow, AnchorHigh);
            var amount = AddText(amountRect, sources, StoreTexts.GoldAmount(GoldPlaceholder, sources.Config), CardTitleFontSize, OverlayTextColorHex);
            amount.alignment = TextAlignmentOptions.MidlineLeft;

            var ribbon = UiBuilder.CreateRect(RibbonName, rect);
            UiBuilder.Place(ribbon, new Vector2(AnchorLow, AnchorHigh), Vector2.zero, new Vector2(RibbonWidth, RibbonHeight));
            AddSliced(ribbon, sources.Ribbon, OwnColorsHex, RibbonPixelsPerUnitMultiplier);
            var ribbonLabelRect = UiBuilder.CreateRect(RibbonLabelName, ribbon);
            UiBuilder.Stretch(ribbonLabelRect);
            var ribbonLabel = AddText(
                ribbonLabelRect, sources, sources.Config.RibbonFor(ProductIdPlaceholder) ?? RibbonPlaceholder, RibbonFontSize, RibbonLabelColorHex);

            var button = AddCardButton(rect, sources.ButtonPrimary);
            var priceLabel = SetNestedLabel(button, PriceTextPlaceholder);

            var card = root.AddComponent<GoldPackCard>();
            SetReferences(
                card,
                (AmountLabelField, amount),
                (RibbonField, ribbon.gameObject),
                (RibbonLabelField, ribbonLabel),
                (BuyButtonField, Single<Button>(button.gameObject, ButtonPrimaryName)),
                (PriceLabelField, priceLabel));
            return root;
        }

        /// <summary>
        /// The Store tab's page: its title over a vertical scroll of the gold
        /// packs, the three jokers, the lives refill and the test store line.
        /// </summary>
        private static GameObject BuildStorePage(Scene scene, Sources sources, GameObject goldPackCardAsset)
        {
            var root = BuildPage(scene, sources, StorePageName, StoreTitle);
            var config = sources.Config;

            var scroll = UiBuilder.CreateRect(ScrollViewName, root.transform);
            UiBuilder.Stretch(scroll);
            scroll.offsetMax = new Vector2(0f, PageTitlePosY - PageTitleHeight);

            var viewport = AddViewport(scroll, SoftScrollEdge);

            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, StoreSideInset, 0f, 0f);
            var layout = AddColumn(content);
            layout.padding = new RectOffset(0, 0, SoftScrollEdgeUnits, StoreBottomPadding);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var goldHeader = AddSectionLine(content, sources, GoldHeaderName, config.GoldHeader, SectionHeaderHeight, SectionHeaderFontSize, false);
            var goldPacks = UiBuilder.CreateRect(GoldPacksName, content);
            AddColumn(goldPacks);

            var jokersHeader = AddSectionLine(content, sources, JokersHeaderName, config.JokersHeader, SectionHeaderHeight, SectionHeaderFontSize, false);
            var jokerSub = StoreTexts.JokerCount(CountPlaceholder, config);
            var jokerPrice = StoreTexts.GoldPrice(PricePlaceholder, config);
            var clock = BuildJokerCard(content, sources, ClockCardName, JokerKind.Clock, jokerSub, jokerPrice);
            var rocket = BuildJokerCard(content, sources, RocketCardName, JokerKind.Rocket, jokerSub, jokerPrice);
            var broom = BuildJokerCard(content, sources, BroomCardName, JokerKind.Broom, jokerSub, jokerPrice);

            var livesHeader = AddSectionLine(content, sources, LivesHeaderName, config.LivesHeader, SectionHeaderHeight, SectionHeaderFontSize, false);
            var livesCard = BuildItemCard(
                content, sources, LivesCardName, sources.Heart, RefillLivesText,
                config.LivesFullLabel, config.LivesFullLabel);

            var note = AddSectionLine(content, sources, TestStoreNoteName, config.TestStoreNote, TestStoreNoteHeight, TestStoreNoteFontSize, true);
            note.textWrappingMode = TextWrappingModes.NoWrap;
            UseOutlinedText(goldHeader, sources);
            UseOutlinedText(jokersHeader, sources);
            UseOutlinedText(livesHeader, sources);
            UseOutlinedText(note, sources);

            var scrollRect = AddVerticalScroll(scroll, viewport, content);

            var screen = root.AddComponent<StoreScreen>();
            SetReferences(
                screen,
                (ScrollRectField, scrollRect),
                (GoldHeaderField, goldHeader),
                (JokersHeaderField, jokersHeader),
                (LivesHeaderField, livesHeader),
                (TestStoreNoteField, note),
                (GoldPacksField, goldPacks),
                (GoldPackCardPrefabField, Single<GoldPackCard>(goldPackCardAsset, GoldPackCardName)),
                (ClockCardField, clock),
                (RocketCardField, rocket),
                (BroomCardField, broom),
                (LivesCardField, livesCard));
            return root;
        }

        /// <summary>
        /// One row of the Leaderboard, the prefab the page instantiates per
        /// entry: the panel, the medal and the rank, the avatar, the name, and
        /// the score beside the coin. Shown as the first rank in the row
        /// colour; the screen sets every colour at runtime.
        /// </summary>
        private static GameObject BuildLeaderboardRow(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var root = CreateRoot(LeaderboardRowName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(LeaderboardRowPreviewWidth, LeaderboardRowHeight));
            var background = AddSliced(rect, sources.Panel, PanelColorHex, CardPanelPixelsPerUnitMultiplier);
            background.color = config.LeaderboardRowColor;
            root.AddComponent<LayoutElement>().preferredHeight = LeaderboardRowHeight;

            // The placeholder is the first rank, so it shows the gold medal.
            var medal = UiBuilder.CreateRect(MedalName, rect);
            UiBuilder.Place(medal, new Vector2(AnchorLow, AnchorMid), new Vector2(RowMedalLeft, 0f), new Vector2(RowMedalSize, RowMedalSize));
            var medalImage = UiBuilder.AddIcon(medal, sources.GoldMedal, ParseColor(IconColorHex));

            var rank = UiBuilder.CreateRect(RankName, rect);
            UiBuilder.SetAnchors(rank, new Vector2(AnchorLow, AnchorLow), new Vector2(AnchorLow, AnchorHigh));
            rank.offsetMin = new Vector2(RowRankLeft, 0f);
            rank.offsetMax = new Vector2(RowRankLeft + RowRankWidth, 0f);
            var rankLabel = AddText(rank, sources, LeaderboardTexts.Rank(RankPlaceholder, config), RowRankFontSize, OverlayTextColorHex);

            var avatar = UiBuilder.CreateRect(AvatarName, rect);
            UiBuilder.Place(avatar, new Vector2(AnchorLow, AnchorMid), new Vector2(RowAvatarLeft, 0f), new Vector2(RowAvatarSize, RowAvatarSize));
            var avatarImage = UiBuilder.AddIcon(avatar, sources.AvatarCatalog.SpriteAt(0), ParseColor(IconColorHex));

            var nameLabel = AddBandText(rect, sources, CardNameLabelName, RowNameLeft, RowNameRight, NamePlaceholder, RowNameFontSize);
            nameLabel.overflowMode = TextOverflowModes.Ellipsis;

            var coin = UiBuilder.CreateRect(CoinName, rect);
            UiBuilder.Place(coin, new Vector2(AnchorHigh, AnchorMid), new Vector2(-RowCoinRight, 0f), new Vector2(RowCoinSize, RowCoinSize));
            UiBuilder.AddIcon(coin, sources.Coin, ParseColor(IconColorHex));

            var score = UiBuilder.CreateRect(ScoreName, rect);
            UiBuilder.SetAnchors(score, new Vector2(AnchorHigh, AnchorLow), new Vector2(AnchorHigh, AnchorHigh));
            score.offsetMin = new Vector2(-(RowScoreRight + RowScoreWidth), 0f);
            score.offsetMax = new Vector2(-RowScoreRight, 0f);
            var scoreLabel = AddText(score, sources, LeaderboardTexts.Score(ScorePlaceholder, config), RowScoreFontSize, OverlayTextColorHex);
            scoreLabel.alignment = TextAlignmentOptions.MidlineRight;

            var row = root.AddComponent<LeaderboardRow>();
            SetReferences(
                row,
                (BackgroundField, background),
                (RankLabelField, rankLabel),
                (MedalField, medalImage),
                (GoldMedalField, sources.GoldMedal),
                (SilverMedalField, sources.SilverMedal),
                (BronzeMedalField, sources.BronzeMedal),
                (AvatarField, avatarImage),
                (NameLabelField, nameLabel),
                (ScoreLabelField, scoreLabel));
            return root;
        }

        /// <summary>
        /// The Leaderboard tab's page: its title, the line saying the table is
        /// simulated, the list in a vertical scroll whose rows are created at
        /// runtime, and the status line and Retry, saved hidden, in the
        /// middle.
        /// </summary>
        private static GameObject BuildLeaderboardPage(Scene scene, Sources sources, GameObject rowAsset)
        {
            var config = sources.Config;
            var root = BuildPage(scene, sources, LeaderboardPageName, LeaderboardTitle);

            var note = UiBuilder.CreateRect(NoteName, root.transform);
            TopStretch(note, LeaderboardInset, LeaderboardNotePosY, LeaderboardNoteHeight);
            var noteLabel = AddText(note, sources, config.LeaderboardSimulatedNote, LeaderboardNoteFontSize, PageTitleColorHex);
            noteLabel.enableAutoSizing = true;
            noteLabel.fontSizeMin = LeaderboardNoteMinFontSize;
            noteLabel.fontSizeMax = LeaderboardNoteFontSize;
            UseOutlinedText(noteLabel, sources);

            var scroll = UiBuilder.CreateRect(ScrollViewName, root.transform);
            UiBuilder.Stretch(scroll);
            scroll.offsetMin = new Vector2(LeaderboardInset, LeaderboardInset);
            scroll.offsetMax = new Vector2(-LeaderboardInset, -LeaderboardListTop);
            var viewport = AddViewport(scroll, SoftScrollEdge);
            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, 0f);
            var layout = AddColumn(content);
            layout.spacing = LeaderboardRowSpacing;
            layout.padding = new RectOffset(0, 0, SoftScrollEdgeUnits, LeaderboardListBottomPadding);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scrollRect = AddVerticalScroll(scroll, viewport, content);

            var status = UiBuilder.CreateRect(StatusName, root.transform);
            UiBuilder.PlaceCentered(status, new Vector2(LeaderboardStatusWidth, LeaderboardStatusHeight));
            var statusLabel = AddWrappingText(status, sources, config.LeaderboardLoadingText, LeaderboardStatusFontSize, PageTitleColorHex);
            status.gameObject.SetActive(false);

            var retry = Nest(sources.ButtonPrimary, root.transform);
            retry.name = RetryName;
            UiBuilder.Place(retry, new Vector2(AnchorMid, AnchorMid), new Vector2(0f, LeaderboardRetryPosY), retry.sizeDelta);
            Record(retry);
            Record(retry.gameObject);
            var retryLabel = SetNestedLabel(retry, config.LeaderboardRetryLabel);
            retry.gameObject.SetActive(false);
            Record(retry.gameObject);

            var screen = root.AddComponent<LeaderboardScreen>();
            SetReferences(
                screen,
                (ScrollRectField, scrollRect),
                (NoteLabelField, noteLabel),
                (StatusLabelField, statusLabel),
                (RetryButtonField, Single<Button>(retry.gameObject, ButtonPrimaryName)),
                (RetryLabelField, retryLabel),
                (RowsField, content),
                (RowPrefabField, Single<LeaderboardRow>(rowAsset, LeaderboardRowName)));
            return root;
        }

        /// <summary>A joker's Store card, with the icon from the Joker Icons asset and the name from the UI Config.</summary>
        private static StoreItemCard BuildJokerCard(
            RectTransform parent, Sources sources, string name, JokerKind kind, string subText, string priceText)
        {
            return BuildItemCard(
                parent, sources, name, sources.JokerIcons.IconOf(kind), sources.Config.JokerName(kind), subText, priceText);
        }

        /// <summary>
        /// A Store card bought for gold: the icon, in its own colours, with
        /// the lock over it, saved hidden (Module 43; the lives card's is
        /// never shown), the name, the line under it, and the buy button with
        /// the coin beside its label.
        /// </summary>
        private static StoreItemCard BuildItemCard(
            RectTransform parent, Sources sources, string name, Sprite icon, string title, string subText, string priceText)
        {
            var card = UiBuilder.CreateRect(name, parent);
            AddCardFrame(card, sources);
            var iconImage = AddCardIcon(card, icon);
            var lockIcon = AddLock(iconImage.rectTransform, sources, CardLockSize);

            var nameRect = UiBuilder.CreateRect(CardNameLabelName, card);
            CardTextBand(nameRect, AnchorMid, AnchorHigh);
            var nameLabel = AddText(nameRect, sources, title, CardNameFontSize, OverlayTextColorHex);
            nameLabel.alignment = TextAlignmentOptions.BottomLeft;

            var subRect = UiBuilder.CreateRect(CardSubLabelName, card);
            CardTextBand(subRect, AnchorLow, AnchorMid);
            var subLabel = AddText(subRect, sources, subText, CardSubFontSize, OverlayTextColorHex);
            subLabel.alignment = TextAlignmentOptions.TopLeft;

            var button = AddCardButton(card, sources.ButtonPrimary);
            var priceLabel = SetNestedLabel(button, priceText);

            // The coin is added to this instance only; the label moves right
            // to make room for it, and StoreItemCard takes the move back, and
            // raises the label onto the face, while the coin is hidden.
            var coin = UiBuilder.CreateRect(CoinName, button);
            UiBuilder.Place(coin, new Vector2(AnchorLow, AnchorMid), new Vector2(ButtonCoinInset, 0f), new Vector2(ButtonCoinSize, ButtonCoinSize));
            UiBuilder.AddIcon(coin, sources.Coin, ParseColor(IconColorHex));
            var labelRect = priceLabel.rectTransform;
            labelRect.offsetMin += new Vector2(ButtonLabelCoinShift, 0f);
            Record(labelRect);

            var component = card.gameObject.AddComponent<StoreItemCard>();
            SetReferences(
                component,
                (IconField, iconImage),
                (LockIconField, lockIcon),
                (SubLabelField, subLabel),
                (BuyButtonField, Single<Button>(button.gameObject, ButtonPrimaryName)),
                (PriceLabelField, priceLabel),
                (CoinIconField, coin.gameObject));
            SetFloat(component, CoinLabelShiftField, ButtonLabelCoinShift);
            SetFloat(component, TextOnlyRaiseField, ButtonFaceRaise);
            return component;
        }

        private static GameObject BuildSettingsOverlay(Scene scene, Sources sources)
        {
            var frame = BuildOverlayFrame(scene, sources, SettingsOverlayName, SettingsTitle, SettingsPanelWidth, SettingsPanelHeight, true);

            var sound = AddToggleRow(frame.Panel, sources, SoundRowName, SoundText, SoundRowPosY);
            var soundOnLook = AddLook(sound.Toggle, sound.OwnIcon, SoundOnLookName, sources.SoundOn, SoundOnGlyphShift);
            var soundOffLook = AddLook(sound.Toggle, sound.OwnIcon, SoundOffLookName, sources.SoundOff, SoundOffGlyphShift);
            soundOffLook.SetActive(false);

            // Off is the phone with the red cross over its middle.
            var haptics = AddToggleRow(frame.Panel, sources, HapticsRowName, sources.Config.HapticsLabel, HapticsRowPosY);
            var hapticsOnLook = AddLook(haptics.Toggle, haptics.OwnIcon, HapticsOnLookName, sources.Phone, PhoneGlyphShift);
            var hapticsOffLook = AddLook(haptics.Toggle, haptics.OwnIcon, HapticsOffLookName, sources.Phone, PhoneGlyphShift);
            var cross = UiBuilder.CreateRect(CrossName, hapticsOffLook.transform);
            UiBuilder.SetAnchors(
                cross, new Vector2(HapticsCrossInset, HapticsCrossInset), new Vector2(AnchorHigh - HapticsCrossInset, AnchorHigh - HapticsCrossInset));
            UiBuilder.AddIcon(cross, sources.Cross, ParseColor(HapticsCrossColorHex));
            hapticsOffLook.SetActive(false);

            // Module 49: Privacy opens a text rather than switching, so its
            // Button Round keeps its own icon, the lock, and its transition.
            var privacyButton = AddSettingsRow(frame.Panel, sources, PrivacyRowName, sources.Config.PrivacyTitle, PrivacyRowPosY, out var privacyLabel);
            SetRoundIcon(privacyButton, sources.Lock);

            var levels = Nest(sources.ButtonPrimary, frame.Panel);
            PlaceAtPanelBottom(levels);
            SetNestedLabel(levels, LevelsButtonText);

            var overlay = frame.Root.AddComponent<SettingsOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (SoundButtonField, sound.Button),
                (SoundOnLookField, soundOnLook),
                (SoundOffLookField, soundOffLook),
                (HapticsLabelField, haptics.Label),
                (HapticsButtonField, haptics.Button),
                (HapticsOnLookField, hapticsOnLook),
                (HapticsOffLookField, hapticsOffLook),
                (PrivacyLabelField, privacyLabel),
                (PrivacyButtonField, Single<Button>(privacyButton.gameObject, ButtonRoundName)),
                (LevelsButtonField, Single<Button>(levels.gameObject, ButtonPrimaryName)));
            return frame.Root;
        }

        /// <summary>
        /// One row of the Settings overlay at <paramref name="posY"/>: the
        /// label at its left, returned in <paramref name="label"/>, and a
        /// Button Round at its right, returned, as Button Round made it.
        /// </summary>
        private static RectTransform AddSettingsRow(
            RectTransform panel, Sources sources, string name, string labelText, float posY, out TMP_Text label)
        {
            var row = UiBuilder.CreateRect(name, panel);
            TopStretch(row, SoundRowInset, posY, SoundRowHeight);
            var labelRect = UiBuilder.CreateRect(SoundLabelName, row);
            UiBuilder.SetAnchors(labelRect, new Vector2(AnchorLow, AnchorLow), new Vector2(SoundLabelWidthFraction, AnchorHigh));
            var text = AddText(labelRect, sources, labelText, SoundLabelFontSize, OverlayTextColorHex);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            label = text;

            var roundButton = Nest(sources.ButtonRound, row);
            UiBuilder.Place(roundButton, new Vector2(AnchorHigh, AnchorMid), Vector2.zero, roundButton.sizeDelta);
            Record(roundButton);
            return roundButton;
        }

        /// <summary>
        /// One toggle row of the Settings overlay at <paramref name="posY"/>
        /// (<see cref="AddSettingsRow"/>): its Button Round has no transition,
        /// and its own icon is switched off on this instance for the two looks
        /// the caller adds in its place.
        /// </summary>
        private static ToggleRow AddToggleRow(RectTransform panel, Sources sources, string name, string labelText, float posY)
        {
            var toggle = AddSettingsRow(panel, sources, name, labelText, posY, out var label);
            var button = Single<Button>(toggle.gameObject, ButtonRoundName);
            button.transition = Selectable.Transition.None;
            Record(button);

            // The looks take the place of Button Round's own icon, which stays
            // in the prefab and is switched off on this instance.
            var ownIcon = toggle.Find(ButtonRoundIconName) as RectTransform;
            if (ownIcon == null)
            {
                throw new InvalidOperationException($"{ButtonRoundName} has no child '{ButtonRoundIconName}' for the {name} looks to replace.");
            }

            ownIcon.gameObject.SetActive(false);
            Record(ownIcon.gameObject);
            return new ToggleRow(toggle, ownIcon, button, label);
        }

        private static GameObject BuildLevelsOverlay(Scene scene, Sources sources)
        {
            var frame = BuildOverlayFrame(scene, sources, LevelsOverlayName, LevelsTitle, LevelsPanelWidth, LevelsPanelHeight, true);

            var scroll = UiBuilder.CreateRect(ScrollViewName, frame.Panel);
            UiBuilder.Stretch(scroll);
            scroll.offsetMin = new Vector2(ScrollInset, ScrollInset);
            scroll.offsetMax = new Vector2(-ScrollInset, -ScrollTop);

            var viewport = AddViewport(scroll, SoftScrollEdge);

            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, 0f);
            AddCenteredGrid(
                content, ((RectTransform)sources.LevelButton.transform).sizeDelta, LevelGridColumns,
                LevelsPanelWidth - (ScrollInset + ScrollInset), LevelButtonName);

            var scrollRect = AddVerticalScroll(scroll, viewport, content);

            var overlay = frame.Root.AddComponent<LevelsOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (GridField, content),
                (LevelButtonPrefabField, sources.LevelButton));
            return frame.Root;
        }

        private static GameObject BuildLivesOverlay(Scene scene, Sources sources)
        {
            var frame = BuildOverlayFrame(scene, sources, LivesOverlayName, LivesTitle, LivesPanelWidth, LivesPanelHeight, true);

            var heart = UiBuilder.CreateRect(HeartName, frame.Panel);
            var heartWidth = HeartHeight * sources.Heart.rect.width / sources.Heart.rect.height;
            UiBuilder.Place(heart, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, HeartPosY), new Vector2(heartWidth, HeartHeight));
            UiBuilder.AddIcon(heart, sources.Heart, ParseColor(IconColorHex));

            var livesRect = UiBuilder.CreateRect(LivesLabelName, heart);
            UiBuilder.Stretch(livesRect);
            var livesLabel = AddText(livesRect, sources, LivesPlaceholder, LivesOverlayCountFontSize, LivesLabelColorHex);

            // Saved hidden with the lives full, as the status placeholder shows.
            var nextLifeRect = UiBuilder.CreateRect(NextLifeName, frame.Panel);
            TopStretch(nextLifeRect, 0f, NextLifePosY, NextLifeHeight);
            var nextLifeLabel = AddText(nextLifeRect, sources, sources.Config.NextLifeLabel, NextLifeFontSize, OverlayTextColorHex);
            nextLifeRect.gameObject.SetActive(false);

            var statusRect = UiBuilder.CreateRect(StatusLabelName, frame.Panel);
            TopStretch(statusRect, 0f, StatusPosY, StatusHeight);
            var statusLabel = AddText(statusRect, sources, StatusPlaceholder, StatusFontSize, OverlayTextColorHex);

            var refill = Nest(sources.ButtonPrimary, frame.Panel);
            PlaceAtPanelBottom(refill);
            var refillLabel = SetNestedLabel(refill, RefillText);

            var overlay = frame.Root.AddComponent<LivesOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (LivesLabelField, livesLabel),
                (NextLifeLabelField, nextLifeLabel),
                (StatusLabelField, statusLabel),
                (RefillButtonField, Single<Button>(refill.gameObject, ButtonPrimaryName)),
                (RefillLabelField, refillLabel));
            return frame.Root;
        }

        private static GameObject BuildNotEnoughGoldOverlay(Scene scene, Sources sources)
        {
            var frame = BuildOverlayFrame(
                scene, sources, NotEnoughGoldOverlayName, NotEnoughGoldTitle, NotEnoughGoldPanelWidth, NotEnoughGoldPanelHeight, true);

            var stack = UiBuilder.CreateRect(CoinStackName, frame.Panel);
            UiBuilder.Place(stack, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, CoinStackPosY), new Vector2(CoinStackSize, CoinStackSize));
            UiBuilder.AddIcon(stack, sources.CoinStack, ParseColor(IconColorHex));

            var shortfallRect = UiBuilder.CreateRect(ShortfallName, frame.Panel);
            TopStretch(shortfallRect, OverlayTextInset, ShortfallPosY, ShortfallHeight);
            var shortfall = AddWrappingText(
                shortfallRect, sources, StoreTexts.Shortfall(ShortfallPlaceholder, sources.Config), ShortfallFontSize, OverlayTextColorHex);

            var getGold = Nest(sources.ButtonPrimary, frame.Panel);
            PlaceAtPanelBottom(getGold);
            SetNestedLabel(getGold, GetGoldText);

            var overlay = frame.Root.AddComponent<NotEnoughGoldOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (ShortfallLabelField, shortfall),
                (GetGoldButtonField, Single<Button>(getGold.gameObject, ButtonPrimaryName)));
            return frame.Root;
        }

        /// <summary>
        /// A title, a text and an OK button; no close button, since OK is its
        /// one button. Written at the short size with a failed purchase; the
        /// tall size, for the privacy text (Module 49), is written beside it
        /// for <see cref="MessageOverlay.ShowLong"/>. The text shrinks from
        /// 48 toward 40 only when it would not fit.
        /// </summary>
        private static GameObject BuildMessageOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, MessageOverlayName, config.PurchaseFailedTitle, MessagePanelWidth, MessagePanelHeight, false);

            var textRect = UiBuilder.CreateRect(TextName, frame.Panel);
            TopStretch(textRect, OverlayTextInset, MessageTextPosY, MessageTextHeight);
            var text = AddWrappingText(textRect, sources, config.PurchaseFailedText, MessageTextFontSize, OverlayTextColorHex);
            text.enableAutoSizing = true;
            text.fontSizeMin = MessageTextMinFontSize;
            text.fontSizeMax = MessageTextFontSize;

            var ok = Nest(sources.ButtonPrimary, frame.Panel);
            PlaceAtPanelBottom(ok);
            SetNestedLabel(ok, OkText);

            var overlay = frame.Root.AddComponent<MessageOverlay>();
            SetReferences(
                overlay,
                (TitleLabelField, frame.Title),
                (TextLabelField, text),
                (OkButtonField, Single<Button>(ok.gameObject, ButtonPrimaryName)),
                (PanelField, frame.Panel));
            SetVector2(overlay, ShortPanelSizeField, new Vector2(MessagePanelWidth, MessagePanelHeight));
            SetFloat(overlay, ShortTextHeightField, MessageTextHeight);
            SetVector2(overlay, LongPanelSizeField, new Vector2(MessagePanelWidth, MessageLongPanelHeight));
            SetFloat(overlay, LongTextHeightField, MessageLongTextHeight);
            return frame.Root;
        }

        /// <summary>
        /// The end of the campaign (Module 49): the frame with its close
        /// button, the title wrapping onto two lines and Restart (Button
        /// Primary) at the foot, the texts from the UI Config; the overlay
        /// sets them again when it opens.
        /// </summary>
        private static GameObject BuildEndOfContentOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, EndOfContentOverlayName, config.EndOfContentTitle, EndOfContentPanelWidth, EndOfContentPanelHeight, true);

            // The frame's title, kept clear of the close button, grows
            // downward from its top: its pivot is the top edge.
            frame.Title.textWrappingMode = TextWrappingModes.Normal;
            var titleRect = frame.Title.rectTransform;
            titleRect.sizeDelta = new Vector2(titleRect.sizeDelta.x, EndOfContentTitleHeight);

            var restart = Nest(sources.ButtonPrimary, frame.Panel);
            restart.name = RestartName;
            PlaceAtPanelBottom(restart);
            Record(restart.gameObject);
            var restartLabel = SetNestedLabel(restart, config.EndOfContentRestartLabel);

            var overlay = frame.Root.AddComponent<EndOfContentOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (TitleLabelField, frame.Title),
                (RestartButtonField, Single<Button>(restart.gameObject, ButtonPrimaryName)),
                (RestartLabelField, restartLabel));
            return frame.Root;
        }

        /// <summary>The simulated store's sheet: the offer, the line saying nothing is charged, Cancel and Buy.</summary>
        private static GameObject BuildTestPurchaseOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, TestPurchaseOverlayName, config.TestPurchaseTitle, TestPurchasePanelWidth, TestPurchasePanelHeight, true);

            var offerRect = UiBuilder.CreateRect(OfferName, frame.Panel);
            TopStretch(offerRect, OverlayTextInset, OfferPosY, OfferHeight);
            var offerText = StoreTexts.OfferLine(new GoldOffer(ProductIdPlaceholder, GoldPlaceholder, PriceTextPlaceholder), config);
            var offer = AddText(offerRect, sources, offerText, OfferFontSize, OverlayTextColorHex);

            var noteRect = UiBuilder.CreateRect(NoteName, frame.Panel);
            TopStretch(noteRect, OverlayTextInset, NotePosY, NoteHeight);
            var note = AddWrappingText(noteRect, sources, config.TestPurchaseNote, NoteFontSize, OverlayTextColorHex);

            var cancel = Nest(sources.ButtonSecondary, frame.Panel);
            PlaceSheetButton(cancel, -SheetButtonOffsetX);
            SetNestedLabel(cancel, CancelText);

            var buy = Nest(sources.ButtonPrimary, frame.Panel);
            PlaceSheetButton(buy, SheetButtonOffsetX);
            SetNestedLabel(buy, BuyText);

            var overlay = frame.Root.AddComponent<TestPurchaseOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (TitleLabelField, frame.Title),
                (OfferLabelField, offer),
                (NoteLabelField, note),
                (BuyButtonField, Single<Button>(buy.gameObject, ButtonPrimaryName)),
                (CancelButtonField, Single<Button>(cancel.gameObject, ButtonSecondaryName)));
            return frame.Root;
        }

        /// <summary>
        /// One reward's marker on the streak bar, the prefab the bar
        /// instantiates per reward: the round base, the gold ring over its rim
        /// (shown on the next reward; drawn in its own colours, untinted), the
        /// joker's icon, its count and the check (shown once reached).
        /// Centred, so the bar only moves its anchor.
        /// </summary>
        private static GameObject BuildStreakMarker(Scene scene, Sources sources)
        {
            var root = CreateRoot(StreakMarkerName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(MarkerSize, MarkerSize));

            var disc = UiBuilder.CreateRect(DiscName, rect);
            UiBuilder.Stretch(disc);
            UiBuilder.AddIcon(disc, sources.MarkerBase, ParseColor(OwnColorsHex));

            var highlight = UiBuilder.CreateRect(HighlightName, rect);
            UiBuilder.Stretch(highlight);
            highlight.offsetMin = new Vector2(-MarkerHighlightOutset, -MarkerHighlightOutset);
            highlight.offsetMax = new Vector2(MarkerHighlightOutset, MarkerHighlightOutset);
            UiBuilder.AddIcon(highlight, sources.RingSelect, ParseColor(OwnColorsHex));
            highlight.gameObject.SetActive(false);

            var icon = UiBuilder.CreateRect(IconName, rect);
            UiBuilder.PlaceCentered(icon, new Vector2(MarkerIconSize, MarkerIconSize));
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(JokerKind.Rocket), ParseColor(IconColorHex));

            var count = UiBuilder.CreateRect(CountName, rect);
            UiBuilder.Place(count, new Vector2(AnchorHigh, AnchorLow), Vector2.zero, new Vector2(MarkerCountWidth, MarkerCountHeight));
            var countLabel = AddText(
                count, sources, StreakTexts.MarkerCount(PlaceholderMarkerCount, sources.Config), MarkerCountFontSize, OverlayTextColorHex);

            var check = UiBuilder.CreateRect(CheckName, rect);
            UiBuilder.Place(check, new Vector2(AnchorHigh, AnchorHigh), new Vector2(CheckOffset, CheckOffset), new Vector2(CheckWidth, CheckHeight));
            UiBuilder.AddIcon(check, sources.Check, ParseColor(IconColorHex));

            var marker = root.AddComponent<StreakMarker>();
            SetReferences(
                marker,
                (IconField, iconImage),
                (CountLabelField, countLabel),
                (CheckField, check.gameObject),
                (HighlightField, highlight.gameObject));
            return root;
        }

        /// <summary>
        /// The streak bar on Home: one pressable panel holding the fire and
        /// the streak, the track with its fill and the markers' layer, and the
        /// line under it. The markers are created at runtime, one per reward.
        /// </summary>
        private static GameObject BuildStreakBar(Scene scene, Sources sources, GameObject markerAsset)
        {
            var config = sources.Config;
            var placeholder = StreakProgress.Of(StreakPlaceholder, PlaceholderStreakRewards());
            var root = CreateRoot(StreakBarName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(StreakBarPreviewWidth, StreakBarPreviewHeight));
            var background = AddSliced(rect, sources.Panel, PanelColorHex, CardPanelPixelsPerUnitMultiplier);
            background.raycastTarget = true;
            var button = UiBuilder.AddButton(rect, background);
            AddPressFeedback(root, sources);

            var fire = UiBuilder.CreateRect(FireName, rect);
            UiBuilder.Place(fire, new Vector2(AnchorLow, AnchorMid), new Vector2(FireInset, 0f), new Vector2(FireSize, FireSize));
            UiBuilder.AddIcon(fire, sources.Fire, ParseColor(IconColorHex));

            var count = UiBuilder.CreateRect(CountName, rect);
            UiBuilder.Place(count, new Vector2(AnchorLow, AnchorMid), new Vector2(StreakCountLeft, 0f), new Vector2(StreakCountWidth, FireSize));
            var countLabel = AddText(count, sources, StreakTexts.StreakCount(StreakPlaceholder, config), StreakCountFontSize, OverlayTextColorHex);
            countLabel.alignment = TextAlignmentOptions.MidlineLeft;

            // Across the panel between the insets, its middle raised above the panel's.
            var track = UiBuilder.CreateRect(TrackName, rect);
            track.anchorMin = new Vector2(AnchorLow, AnchorMid);
            track.anchorMax = new Vector2(AnchorHigh, AnchorMid);
            track.pivot = new Vector2(AnchorMid, AnchorMid);
            track.offsetMin = new Vector2(TrackLeft, TrackRaise - TrackHeight / 2f);
            track.offsetMax = new Vector2(-TrackRight, TrackRaise + TrackHeight / 2f);
            AddSliced(track, sources.BarTrack, OwnColorsHex, BarPixelsPerUnitMultiplier);

            var fill = UiBuilder.CreateRect(FillName, track);
            UiBuilder.SetAnchors(fill, new Vector2(AnchorLow, AnchorLow), new Vector2(placeholder.Fill, AnchorHigh));
            AddSliced(fill, sources.BarFill, OwnColorsHex, BarPixelsPerUnitMultiplier);

            var markers = UiBuilder.CreateRect(MarkersName, track);
            UiBuilder.Stretch(markers);

            var line = UiBuilder.CreateRect(LineName, rect);
            BottomStretch(line, 0f, LineBottom, LineHeight);
            line.offsetMin = new Vector2(LineLeft, line.offsetMin.y);
            line.offsetMax = new Vector2(-LineRight, line.offsetMax.y);
            var lineLabel = AddText(line, sources, StreakTexts.BarLine(placeholder, config), LineFontSize, OverlayTextColorHex);
            lineLabel.alignment = TextAlignmentOptions.MidlineLeft;

            var bar = root.AddComponent<StreakBar>();
            SetReferences(
                bar,
                (ButtonField, button),
                (StreakLabelField, countLabel),
                (FillField, fill),
                (MarkersField, markers),
                (MarkerPrefabField, Single<StreakMarker>(markerAsset, StreakMarkerName)),
                (LineLabelField, lineLabel));
            return root;
        }

        /// <summary>One row of the Win Streak ladder: the wins, the joker's icon, the reward and its state.</summary>
        private static GameObject BuildStreakLadderRow(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var reward = new StreakReward(PlaceholderClockWins, JokerKind.Clock, PlaceholderRewardCount);
            var root = CreateRoot(StreakLadderRowName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(LadderRowPreviewWidth, LadderRowHeight));
            AddSliced(rect, sources.Panel, PanelColorHex, CardPanelPixelsPerUnitMultiplier);
            root.AddComponent<LayoutElement>().preferredHeight = LadderRowHeight;

            var wins = UiBuilder.CreateRect(WinsName, rect);
            UiBuilder.SetAnchors(wins, new Vector2(AnchorLow, AnchorLow), new Vector2(AnchorLow, AnchorHigh));
            wins.offsetMin = new Vector2(LadderWinsLeft, 0f);
            wins.offsetMax = new Vector2(LadderWinsLeft + LadderWinsWidth, 0f);
            var winsLabel = AddText(wins, sources, StreakTexts.LadderWins(reward.Wins, config), LadderFontSize, OverlayTextColorHex);
            winsLabel.alignment = TextAlignmentOptions.MidlineLeft;

            var icon = UiBuilder.CreateRect(IconName, rect);
            UiBuilder.Place(icon, new Vector2(AnchorLow, AnchorMid), new Vector2(LadderIconLeft, 0f), new Vector2(LadderIconSize, LadderIconSize));
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(reward.Joker), ParseColor(IconColorHex));

            var rewardLabel = AddBandText(
                rect, sources, RewardName, LadderRewardLeft, LadderRewardRight, StreakTexts.LadderReward(reward, config), LadderFontSize);

            var state = UiBuilder.CreateRect(StateName, rect);
            UiBuilder.SetAnchors(state, new Vector2(AnchorHigh, AnchorLow), new Vector2(AnchorHigh, AnchorHigh));
            state.offsetMin = new Vector2(-(LadderStateInset + LadderStateWidth), 0f);
            state.offsetMax = new Vector2(-LadderStateInset, 0f);
            var stateLabel = AddText(
                state, sources, StreakTexts.LadderState(StreakRewardState.Next, config), LadderStateFontSize, OverlayTextColorHex);
            stateLabel.alignment = TextAlignmentOptions.MidlineRight;

            var row = root.AddComponent<StreakLadderRow>();
            SetReferences(
                row,
                (WinsLabelField, winsLabel),
                (IconField, iconImage),
                (RewardLabelField, rewardLabel),
                (StateLabelField, stateLabel));
            return root;
        }

        /// <summary>
        /// The Win Streak overlay: the current and best streaks side by side,
        /// the ladder in a scroll view — its rows created at runtime, one per
        /// reward — and the rule at the bottom.
        /// </summary>
        private static GameObject BuildWinStreakOverlay(Scene scene, Sources sources, GameObject rowAsset)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, WinStreakOverlayName, WinStreakTitle, WinStreakPanelWidth, WinStreakPanelHeight(), true);

            var streak = UiBuilder.CreateRect(StreakName, frame.Panel);
            TopStretch(streak, 0f, StreakLinePosY, StreakLineHeight);
            streak.anchorMax = new Vector2(AnchorMid, AnchorHigh);
            var streakLabel = AddText(streak, sources, StreakTexts.CurrentStreak(StreakPlaceholder, config), StreakLineFontSize, OverlayTextColorHex);

            var best = UiBuilder.CreateRect(BestName, frame.Panel);
            TopStretch(best, 0f, StreakLinePosY, StreakLineHeight);
            best.anchorMin = new Vector2(AnchorMid, AnchorHigh);
            var bestLabel = AddText(best, sources, StreakTexts.BestStreak(BestStreakPlaceholder, config), StreakLineFontSize, OverlayTextColorHex);

            var scroll = UiBuilder.CreateRect(ScrollViewName, frame.Panel);
            UiBuilder.Stretch(scroll);
            scroll.offsetMin = new Vector2(ScrollInset, LadderBottom);
            scroll.offsetMax = new Vector2(-ScrollInset, -LadderTop);
            var viewport = AddViewport(scroll, HardScrollEdge);
            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, 0f);
            var layout = AddColumn(content);
            layout.spacing = LadderSpacing;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            AddVerticalScroll(scroll, viewport, content);

            var rule = UiBuilder.CreateRect(RuleName, frame.Panel);
            BottomStretch(rule, OverlayTextInset, RulePosY, RuleHeight);
            var ruleLabel = AddWrappingText(rule, sources, config.StreakRuleText, RuleFontSize, OverlayTextColorHex);

            var overlay = frame.Root.AddComponent<WinStreakOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (StreakLabelField, streakLabel),
                (BestLabelField, bestLabel),
                (RowsField, content),
                (RowPrefabField, Single<StreakLadderRow>(rowAsset, StreakLadderRowName)),
                (RuleLabelField, ruleLabel));
            return frame.Root;
        }

        /// <summary>
        /// The Win Streak panel's height (the Module 45 follow-up): the header,
        /// the ladder of the default reward table (D61) and the rule under it,
        /// so no gap is left between them; a longer table scrolls.
        /// </summary>
        private static float WinStreakPanelHeight()
        {
            var rows = PlaceholderStreakRewards().Length;
            return LadderTop + rows * LadderRowHeight + (rows - 1) * LadderSpacing + LadderBottom;
        }

        /// <summary>One line of the Streak Reward overlay: a joker's icon and "+1 Rocket", centred together.</summary>
        private static GameObject BuildStreakPrize(Scene scene, Sources sources)
        {
            var prize = new JokerPrize(JokerKind.Rocket, PlaceholderRewardCount);
            var root = CreateRoot(StreakPrizeName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(PrizePreviewWidth, PrizeHeight));
            root.AddComponent<LayoutElement>().preferredHeight = PrizeHeight;

            // The icon and the label centred together as one group, under the
            // centred lines above them, whatever the label's width.
            var group = root.AddComponent<HorizontalLayoutGroup>();
            group.spacing = PrizeSpacing;
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;

            var icon = UiBuilder.CreateRect(IconName, rect);
            var iconElement = icon.gameObject.AddComponent<LayoutElement>();
            iconElement.preferredWidth = PrizeIconSize;
            iconElement.preferredHeight = PrizeIconSize;
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(prize.Joker), ParseColor(IconColorHex));

            var labelRect = UiBuilder.CreateRect(PrizeLabelName, rect);
            var label = AddText(labelRect, sources, StreakTexts.Prize(prize, sources.Config), PrizeFontSize, OverlayTextColorHex);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);

            var component = root.AddComponent<StreakPrize>();
            SetReferences(component, (IconField, iconImage), (LabelField, label));
            return root;
        }

        /// <summary>
        /// The Streak Reward overlay: the fire, the headline, a column of
        /// prize lines created at runtime, and Collect. No close button:
        /// Collect is its one button, and Back closes it too.
        /// </summary>
        private static GameObject BuildStreakRewardOverlay(Scene scene, Sources sources, GameObject prizeAsset)
        {
            var frame = BuildOverlayFrame(
                scene, sources, StreakRewardOverlayName, StreakRewardTitle, StreakRewardPanelWidth, StreakRewardPanelHeight, false);

            var fire = UiBuilder.CreateRect(FireName, frame.Panel);
            UiBuilder.Place(fire, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, RewardFirePosY), new Vector2(RewardFireSize, RewardFireSize));
            UiBuilder.AddIcon(fire, sources.Fire, ParseColor(IconColorHex));

            var headline = UiBuilder.CreateRect(HeadlineName, frame.Panel);
            TopStretch(headline, OverlayTextInset, HeadlinePosY, HeadlineHeight);
            var headlineLabel = AddText(
                headline, sources, StreakTexts.RewardHeadline(PlaceholderRocketWins, sources.Config), HeadlineFontSize, OverlayTextColorHex);

            var prizes = UiBuilder.CreateRect(PrizesName, frame.Panel);
            TopStretch(prizes, OverlayTextInset, PrizesPosY, 0f);
            AddColumn(prizes);
            var fitter = prizes.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var collect = Nest(sources.ButtonPrimary, frame.Panel);
            PlaceAtPanelBottom(collect);
            SetNestedLabel(collect, CollectText);

            var overlay = frame.Root.AddComponent<StreakRewardOverlay>();
            SetReferences(
                overlay,
                (HeadlineLabelField, headlineLabel),
                (PrizesField, prizes),
                (PrizePrefabField, Single<StreakPrize>(prizeAsset, StreakPrizeName)),
                (CollectButtonField, Single<Button>(collect.gameObject, ButtonPrimaryName)));
            return frame.Root;
        }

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

        /// <summary>
        /// The Profile overlay: the chosen avatar, large; the name field with
        /// the edit hint and the refusal line under it; the scrolling grid of
        /// avatars, five per row, whose cells are created at runtime; and the
        /// four statistics in two rows.
        /// </summary>
        private static GameObject BuildProfileOverlay(Scene scene, Sources sources, GameObject avatarButtonAsset)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, ProfileOverlayName, config.ProfileTitle, ProfilePanelWidth, ProfilePanelHeight, true);

            var avatar = UiBuilder.CreateRect(AvatarName, frame.Panel);
            UiBuilder.Place(
                avatar, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, ProfileAvatarPosY), new Vector2(ProfileAvatarSize, ProfileAvatarSize));
            var avatarImage = UiBuilder.AddIcon(avatar, sources.AvatarCatalog.SpriteAt(0), ParseColor(IconColorHex));

            var nameField = AddNameField(frame.Panel, sources);

            var hint = UiBuilder.CreateRect(HintName, frame.Panel);
            TopStretch(hint, OverlayTextInset, NameHintPosY, NameLineHeight);
            var hintLabel = AddText(hint, sources, config.NameEditHint, NameLineFontSize, NameHintColorHex);

            var refusal = UiBuilder.CreateRect(RefusalName, frame.Panel);
            TopStretch(refusal, OverlayTextInset, NameRefusalPosY, NameLineHeight);
            var refusalLabel = AddWrappingText(refusal, sources, string.Empty, NameLineFontSize, NameRefusalColorHex);

            var scroll = UiBuilder.CreateRect(ScrollViewName, frame.Panel);
            UiBuilder.Stretch(scroll);
            scroll.offsetMin = new Vector2(ScrollInset, ProfileGridBottom);
            scroll.offsetMax = new Vector2(-ScrollInset, -ProfileGridTop);
            var viewport = AddViewport(scroll, SoftScrollEdge);
            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, 0f);
            var avatarButton = Single<AvatarButton>(avatarButtonAsset, AvatarButtonName);
            AddCenteredGrid(
                content, ((RectTransform)avatarButton.transform).sizeDelta, ProfileGridColumns,
                ProfilePanelWidth - (ScrollInset + ScrollInset), AvatarButtonName);
            AddVerticalScroll(scroll, viewport, content);

            var statistics = UiBuilder.CreateRect(StatisticsName, frame.Panel);
            BottomStretch(statistics, StatisticsInset, StatisticsPosY, StatisticsHeight);
            var levelsCompleted = AddStatistic(
                statistics, sources, LevelsCompletedName, new Vector2(AnchorLow, AnchorMid), new Vector2(AnchorMid, AnchorHigh),
                config.LevelsCompletedLabel, ProfileTexts.Statistic(LevelsCompletedPlaceholder, config));
            var campaignLevel = AddStatistic(
                statistics, sources, CampaignLevelName, new Vector2(AnchorMid, AnchorMid), new Vector2(AnchorHigh, AnchorHigh),
                config.CampaignLevelLabel, ProfileTexts.CampaignLevel(CampaignLevelPlaceholder, config));
            var bestStreak = AddStatistic(
                statistics, sources, BestStreakName, new Vector2(AnchorLow, AnchorLow), new Vector2(AnchorMid, AnchorMid),
                config.BestStreakLabel, ProfileTexts.Statistic(BestStreakPlaceholder, config));
            var lifetimeGold = AddStatistic(
                statistics, sources, LifetimeGoldName, new Vector2(AnchorMid, AnchorLow), new Vector2(AnchorHigh, AnchorMid),
                config.LifetimeGoldLabel, ProfileTexts.Statistic(LifetimeGoldPlaceholder, config));

            var overlay = frame.Root.AddComponent<ProfileOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (TitleLabelField, frame.Title),
                (AvatarImageField, avatarImage),
                (NameFieldField, nameField),
                (HintLabelField, hintLabel),
                (RefusalLabelField, refusalLabel),
                (GridField, content),
                (AvatarButtonPrefabField, avatarButton),
                (LevelsCompletedLabelField, levelsCompleted.Label),
                (LevelsCompletedValueField, levelsCompleted.Value),
                (CampaignLevelLabelField, campaignLevel.Label),
                (CampaignLevelValueField, campaignLevel.Value),
                (BestStreakLabelField, bestStreak.Label),
                (BestStreakValueField, bestStreak.Value),
                (LifetimeGoldLabelField, lifetimeGold.Label),
                (LifetimeGoldValueField, lifetimeGold.Value));
            return frame.Root;
        }

        /// <summary>
        /// Profile's name field: the dark pill as its box (the Module 45
        /// follow-up), a masked text area holding the one-line white text, and
        /// TextMeshPro's input field over them — one line, no character limit,
        /// so a name too long can be typed and refused, the text selected on
        /// focus and the old name back on Escape, with a white caret and a
        /// blue selection the white text reads on. Its navigation is off, as
        /// every button's is.
        /// </summary>
        private static TMP_InputField AddNameField(RectTransform panel, Sources sources)
        {
            var field = UiBuilder.CreateRect(NameFieldName, panel);
            UiBuilder.Place(
                field, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, NameFieldPosY), new Vector2(NameFieldWidth, NameFieldHeight));
            var box = AddSliced(field, sources.Pill, OwnColorsHex, NameFieldPixelsPerUnitMultiplier);
            box.raycastTarget = true;

            var textArea = UiBuilder.CreateRect(TextAreaName, field);
            UiBuilder.Stretch(textArea);
            textArea.offsetMin = new Vector2(NameFieldTextInset, 0f);
            textArea.offsetMax = new Vector2(-NameFieldTextInset, 0f);
            textArea.gameObject.AddComponent<RectMask2D>();

            var textRect = UiBuilder.CreateRect(TextName, textArea);
            UiBuilder.Stretch(textRect);
            var text = AddText(textRect, sources, NamePlaceholder, NameFontSize, NameTextColorHex);

            var input = field.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = box;
            input.textViewport = textArea;
            input.textComponent = text;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.characterLimit = 0;
            input.onFocusSelectAll = true;
            input.restoreOriginalTextOnEscape = true;
            input.customCaretColor = true;
            input.caretColor = ParseColor(NameCaretColorHex);
            input.selectionColor = ParseColor(NameSelectionColorHex);
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            input.text = NamePlaceholder;
            return input;
        }

        /// <summary>One of Profile's statistics between <paramref name="anchorMin"/> and <paramref name="anchorMax"/>: its label over its value.</summary>
        private static StatisticParts AddStatistic(
            RectTransform parent, Sources sources, string name, Vector2 anchorMin, Vector2 anchorMax, string labelText, string valueText)
        {
            var cell = UiBuilder.CreateRect(name, parent);
            UiBuilder.SetAnchors(cell, anchorMin, anchorMax);

            var labelRect = UiBuilder.CreateRect(StatisticLabelName, cell);
            UiBuilder.SetAnchors(labelRect, new Vector2(AnchorLow, AnchorMid), new Vector2(AnchorHigh, AnchorHigh));
            var label = AddText(labelRect, sources, labelText, StatisticLabelFontSize, OverlayTextColorHex);

            var valueRect = UiBuilder.CreateRect(StatisticValueName, cell);
            UiBuilder.SetAnchors(valueRect, new Vector2(AnchorLow, AnchorLow), new Vector2(AnchorHigh, AnchorMid));
            var value = AddText(valueRect, sources, valueText, StatisticValueFontSize, OverlayTextColorHex);
            return new StatisticParts(label, value);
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
        private static GameObject BuildFrontEnd(
            Scene scene, Sources sources, GameObject storeAsset, GameObject leaderboardAsset, GameObject streakBarAsset,
            OverlayAssets overlayAssets)
        {
            var topBarHeight = ((RectTransform)sources.TopBar.transform).sizeDelta.y;
            var tabBarHeight = ((RectTransform)sources.TabBar.transform).sizeDelta.y;
            WarnIfUnexpected(TopBarName, topBarHeight, ExpectedTopBarHeight);
            WarnIfUnexpected(TabBarName, tabBarHeight, ExpectedTabBarHeight);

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
            pages.offsetMin = new Vector2(0f, tabBarHeight);
            pages.offsetMax = new Vector2(0f, -topBarHeight);
            var store = NestStretched(storeAsset, pages, false);
            var home = NestStretched(sources.HomePage, pages, true);
            var leaderboard = NestStretched(leaderboardAsset, pages, false);

            // Module 47: a new tab's page fades in over the old one through
            // its group, added to each instance; Home Page's own file is
            // never written.
            store.gameObject.AddComponent<CanvasGroup>();
            home.gameObject.AddComponent<CanvasGroup>();
            leaderboard.gameObject.AddComponent<CanvasGroup>();

            // Added to the Home Page instance, which stays linked; its own file
            // is never written.
            var streakArea = home.Find(StreakAreaName) as RectTransform;
            if (streakArea == null)
            {
                throw new InvalidOperationException($"{HomePageName} has no child '{StreakAreaName}' for the streak bar.");
            }

            var streakBar = Nest(streakBarAsset, streakArea);
            UiBuilder.Stretch(streakBar);
            Record(streakBar);

            var topBar = Nest(sources.TopBar, safe);
            TopStretch(topBar, 0f, 0f, topBarHeight);
            Record(topBar);

            var tabBar = Nest(sources.TabBar, safe);
            tabBar.anchorMin = new Vector2(AnchorLow, AnchorLow);
            tabBar.anchorMax = new Vector2(AnchorHigh, AnchorLow);
            tabBar.pivot = new Vector2(AnchorMid, AnchorLow);
            tabBar.anchoredPosition = Vector2.zero;
            tabBar.sizeDelta = new Vector2(0f, tabBarHeight);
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
                (StreakBarField, Single<StreakBar>(streakBar.gameObject, StreakBarName)),
                (JokerIconsField, sources.JokerIcons),
                (AvatarCatalogField, sources.AvatarCatalog),
                (PaintingField, paintingImage),
                (PaintingFitField, paintingFit),
                (CoinFlightField, coinFlight));

            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// The gold packs over a level (Module 40): the overlay frame with its
        /// close button, a column the Gold Pack Cards are created under at
        /// runtime, one per offer, and the test store line at the bottom.
        /// </summary>
        private static GameObject BuildGoldPacksOverlay(Scene scene, Sources sources, GameObject goldPackCardAsset)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, GoldPacksOverlayName, config.GoldPacksTitle, GoldPacksPanelWidth, GoldPacksPanelHeight, true);

            var packs = UiBuilder.CreateRect(PacksName, frame.Panel);
            UiBuilder.Stretch(packs);
            packs.offsetMin = new Vector2(PacksInset, PacksBottom);
            packs.offsetMax = new Vector2(-PacksInset, -PacksTop);
            AddColumn(packs);

            var note = UiBuilder.CreateRect(NoteName, frame.Panel);
            BottomStretch(note, PacksInset, GoldPacksNoteBottom, GoldPacksNoteHeight);
            var noteLabel = AddWrappingText(note, sources, config.TestStoreNote, GoldPacksNoteFontSize, OverlayTextColorHex);

            var overlay = frame.Root.AddComponent<GoldPacksOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, frame.Close),
                (TitleLabelField, frame.Title),
                (NoteLabelField, noteLabel),
                (PacksField, packs),
                (GoldPackCardPrefabField, Single<GoldPackCard>(goldPackCardAsset, GoldPackCardName)));
            return frame.Root;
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
        /// The result panel over a level (Module 41): the frame with no close
        /// button — the buttons are the way out — and the title, the gold row
        /// with the coin, the closing message, and the row of Next (Button
        /// Primary), Restart after a free-play win (Button Secondary), Restart
        /// after a loss (Button Primary, saved hidden) and Menu (Button Round
        /// with the home icon, close to their height), and, saved hidden for
        /// a loss, the large hourglass and the heart with "-1" (the Module 45
        /// follow-up). Written as a campaign win with gold and the
        /// closing message, the texts from the UI Config; the overlay sets
        /// them all again when it opens, and sizes the panel by the result's
        /// shape from the four sizes written here (the UI polish pass). The
        /// frame's motion opens and closes it (Module 47).
        /// </summary>
        private static GameObject BuildResultOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, ResultOverlayName, config.LevelCompleteTitle, ResultPanelWidth, ResultPanelHeight, false);

            // Centred on the panel whatever the amount's width: the fitter
            // sizes the row to the coin and the amount.
            var gold = UiBuilder.CreateRect(GoldRowName, frame.Panel);
            UiBuilder.Place(gold, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, GoldRowPosY), new Vector2(0f, GoldRowHeight));
            var goldLayout = gold.gameObject.AddComponent<HorizontalLayoutGroup>();
            goldLayout.spacing = GoldRowSpacing;
            goldLayout.childAlignment = TextAnchor.MiddleCenter;
            goldLayout.childControlWidth = true;
            goldLayout.childControlHeight = true;
            goldLayout.childForceExpandWidth = false;
            goldLayout.childForceExpandHeight = false;
            var goldFitter = gold.gameObject.AddComponent<ContentSizeFitter>();
            goldFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            goldFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var coin = UiBuilder.CreateRect(CoinName, gold);
            var coinElement = coin.gameObject.AddComponent<LayoutElement>();
            coinElement.preferredWidth = GoldCoinSize;
            coinElement.preferredHeight = GoldCoinSize;
            UiBuilder.AddIcon(coin, sources.Coin, ParseColor(IconColorHex));

            var amount = UiBuilder.CreateRect(AmountName, gold);
            var goldLabel = AddText(amount, sources, LevelPanelTexts.GoldEarned(GoldEarnedPlaceholder, config), GoldFontSize, OverlayTextColorHex);

            var messageRect = UiBuilder.CreateRect(MessageName, frame.Panel);
            TopStretch(messageRect, OverlayTextInset, ClosingMessagePosY, ClosingMessageHeight);
            var messageLabel = AddWrappingText(messageRect, sources, config.ClosingMessage, ClosingMessageFontSize, OverlayTextColorHex);

            // After a loss, the middle the gold row and the message leave
            // empty: the large hourglass and, under it in the campaign, the
            // heart with "-1". Both saved hidden, as for the win written here.
            var lossArt = UiBuilder.CreateRect(LossArtName, frame.Panel);
            PlaceBelowTop(lossArt, AnchorMid, 0f, LossHourglassTop, new Vector2(LossHourglassSize, LossHourglassSize));
            UiBuilder.AddIcon(lossArt, sources.Hourglass, ParseColor(IconColorHex));
            lossArt.gameObject.SetActive(false);

            var lifeLost = UiBuilder.CreateRect(LifeLostName, frame.Panel);
            UiBuilder.Place(lifeLost, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, -LifeLostRowTop), new Vector2(0f, LifeLostRowHeight));
            var lifeLostLayout = lifeLost.gameObject.AddComponent<HorizontalLayoutGroup>();
            lifeLostLayout.spacing = LifeLostSpacing;
            lifeLostLayout.childAlignment = TextAnchor.MiddleCenter;
            lifeLostLayout.childControlWidth = true;
            lifeLostLayout.childControlHeight = true;
            lifeLostLayout.childForceExpandWidth = false;
            lifeLostLayout.childForceExpandHeight = false;
            var lifeLostFitter = lifeLost.gameObject.AddComponent<ContentSizeFitter>();
            lifeLostFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            lifeLostFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var lostHeart = UiBuilder.CreateRect(HeartName, lifeLost);
            var lostHeartElement = lostHeart.gameObject.AddComponent<LayoutElement>();
            lostHeartElement.preferredHeight = LifeLostRowHeight;
            lostHeartElement.preferredWidth = LifeLostRowHeight * sources.Heart.rect.width / sources.Heart.rect.height;
            UiBuilder.AddIcon(lostHeart, sources.Heart, ParseColor(IconColorHex));

            var lostAmount = UiBuilder.CreateRect(AmountName, lifeLost);
            var lifeLostLabel = AddText(lostAmount, sources, config.LifeLostLabel, LifeLostFontSize, LifeLostColorHex);
            lifeLost.gameObject.SetActive(false);

            // The row centres the buttons that show: hidden ones take no room.
            var row = UiBuilder.CreateRect(ButtonsName, frame.Panel);
            BottomStretch(row, 0f, PanelButtonPosY, ResultButtonHeight);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = ResultButtonGap;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            var next = AddResultButton(row, sources.ButtonPrimary, NextName);
            var nextLabel = SetNestedLabel(next, config.NextButtonLabel);
            var winRestart = AddResultButton(row, sources.ButtonSecondary, WinRestartName);
            var winRestartLabel = SetNestedLabel(winRestart, config.RestartButtonLabel);
            var lossRestart = AddResultButton(row, sources.ButtonPrimary, LossRestartName);
            var lossRestartLabel = SetNestedLabel(lossRestart, config.RestartButtonLabel);
            lossRestart.gameObject.SetActive(false);
            Record(lossRestart.gameObject);

            var menu = Nest(sources.ButtonRound, row);
            menu.name = MenuName;
            menu.sizeDelta = new Vector2(ResultMenuButtonSize, ResultMenuButtonSize);
            Record(menu);
            Record(menu.gameObject);
            SetRoundIcon(menu, sources.Home);

            var overlay = frame.Root.AddComponent<ResultOverlay>();
            SetReferences(
                overlay,
                (MotionField, frame.Motion),
                (PanelField, frame.Panel),
                (TitleLabelField, frame.Title),
                (GoldRowField, gold.gameObject),
                (GoldCoinField, coin),
                (GoldLabelField, goldLabel),
                (MessageLabelField, messageLabel),
                (LossArtField, lossArt.gameObject),
                (LifeLostField, lifeLost.gameObject),
                (LifeLostLabelField, lifeLostLabel),
                (NextButtonField, Single<Button>(next.gameObject, ButtonPrimaryName)),
                (NextLabelField, nextLabel),
                (WinRestartButtonField, Single<Button>(winRestart.gameObject, ButtonSecondaryName)),
                (WinRestartLabelField, winRestartLabel),
                (LossRestartButtonField, Single<Button>(lossRestart.gameObject, ButtonPrimaryName)),
                (LossRestartLabelField, lossRestartLabel),
                (MenuButtonField, Single<Button>(menu.gameObject, ButtonRoundName)));
            SetVector2(overlay, RewardPanelSizeField, RewardPanelSize);
            SetVector2(overlay, CompactPanelSizeField, CompactPanelSize);
            SetVector2(overlay, LossPanelSizeField, LossPanelSize);
            SetVector2(overlay, LifeLostPanelSizeField, LifeLostPanelSize);
            return frame.Root;
        }

        /// <summary>One of the result panel's rectangular buttons: a <paramref name="prefab"/> instance named <paramref name="name"/> at the result button's size.</summary>
        private static RectTransform AddResultButton(RectTransform row, GameObject prefab, string name)
        {
            var button = Nest(prefab, row);
            button.name = name;
            button.sizeDelta = new Vector2(ResultButtonWidth, ResultButtonHeight);
            Record(button);
            Record(button.gameObject);
            return button;
        }

        /// <summary>
        /// The confirmation before a lost life (Module 41): the frame with no
        /// close button, the title, the line, Keep playing at the foot (Button
        /// Primary, green) and Lose a life above it — a Button Primary whose
        /// face is red on this instance only. Written as
        /// Leave level with a streak at risk, the texts from the UI Config; the
        /// overlay sets them all again when it opens. The frame's motion opens
        /// and closes it (Module 47).
        /// </summary>
        private static GameObject BuildConfirmOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, ConfirmOverlayName, config.LeaveLevelTitle, ConfirmPanelWidth, ConfirmPanelHeight, false);

            var lineRect = UiBuilder.CreateRect(LineName, frame.Panel);
            TopStretch(lineRect, OverlayTextInset, ConfirmLinePosY, ConfirmLineHeight);
            var line = AddWrappingText(
                lineRect, sources, LevelPanelTexts.ConfirmLine(StreakAtRiskPlaceholder, config), ConfirmLineFontSize, OverlayTextColorHex);

            var keep = Nest(sources.ButtonPrimary, frame.Panel);
            keep.name = KeepPlayingName;
            Record(keep.gameObject);
            PlaceAtPanelBottom(keep);
            var keepLabel = SetNestedLabel(keep, config.KeepPlayingLabel);

            var lose = Nest(sources.ButtonPrimary, frame.Panel);
            lose.name = LoseLifeName;
            UiBuilder.Place(
                lose, new Vector2(AnchorMid, AnchorLow), new Vector2(0f, PanelButtonPosY + keep.sizeDelta.y + ConfirmButtonGap), lose.sizeDelta);
            Record(lose);
            Record(lose.gameObject);
            var loseLabel = SetNestedLabel(lose, config.LoseLifeLabel);
            var loseButton = Single<Button>(lose.gameObject, ButtonPrimaryName);
            var loseFace = FaceOf(loseButton, "the red face");
            loseFace.sprite = sources.RedButton;
            Record(loseFace);

            // No pressed look until Module 46's press effect, as on Button Primary.
            var sprites = loseButton.spriteState;
            sprites.pressedSprite = null;
            loseButton.spriteState = sprites;
            Record(loseButton);

            var overlay = frame.Root.AddComponent<ConfirmOverlay>();
            SetReferences(
                overlay,
                (MotionField, frame.Motion),
                (TitleLabelField, frame.Title),
                (LineLabelField, line),
                (LoseLifeButtonField, loseButton),
                (LoseLifeLabelField, loseLabel),
                (KeepPlayingButtonField, Single<Button>(keep.gameObject, ButtonPrimaryName)),
                (KeepPlayingLabelField, keepLabel));
            return frame.Root;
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

        /// <summary>Assigns the serialized Vector2 <paramref name="field"/> by name; a missing field throws.</summary>
        private static void SetVector2(Object component, string field, Vector2 value)
        {
            using (var serialized = new SerializedObject(component))
            {
                Property(serialized, field).vector2Value = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// The root, scrim, panel and title every overlay shares, and the
        /// close button in the panel's corner when <paramref name="hasClose"/>.
        /// </summary>
        private static OverlayFrame BuildOverlayFrame(
            Scene scene, Sources sources, string name, string title, float width, float height, bool hasClose)
        {
            var root = CreateRoot(name, scene, sources.Layer);

            var scrim = UiBuilder.CreateRect(ScrimName, root.transform);
            UiBuilder.Stretch(scrim);
            // The theme's dim (the Module 45 follow-up): its colour is the UI
            // Config's, written at save and applied again when the screens open.
            var scrimImage = scrim.gameObject.AddComponent<Image>();
            scrimImage.raycastTarget = true;
            AddTint(scrim.gameObject, scrimImage, UiColorRole.Scrim);

            var panel = UiBuilder.CreateRect(PanelName, root.transform);
            UiBuilder.PlaceCentered(panel, new Vector2(width, height));
            var panelImage = AddSliced(panel, sources.Panel, PanelColorHex, OverlayPanelPixelsPerUnitMultiplier);

            // A raycast target, as the panel always was: taps on it stop there.
            panelImage.raycastTarget = true;

            // With a close button the title keeps clear of it on both sides,
            // so it stays centred, and shrinks when it would not fit.
            var closeSize = ((RectTransform)sources.ButtonClose.transform).sizeDelta;
            var titleInset = hasClose ? CloseButtonInset + closeSize.x + TitleCloseGap : 0f;
            var titleRect = UiBuilder.CreateRect(TitleName, panel);
            TopStretch(titleRect, titleInset, OverlayTitlePosY, OverlayTitleHeight);
            var titleLabel = AddText(titleRect, sources, title, OverlayTitleFontSize, OverlayTextColorHex);
            if (hasClose)
            {
                titleLabel.enableAutoSizing = true;
                titleLabel.fontSizeMin = OverlayTitleMinFontSize;
                titleLabel.fontSizeMax = OverlayTitleFontSize;
            }

            Button closeButton = null;
            if (hasClose)
            {
                var close = Nest(sources.ButtonClose, panel);
                UiBuilder.Place(close, new Vector2(AnchorHigh, AnchorHigh), new Vector2(-CloseButtonInset, -CloseButtonInset), closeSize);
                Record(close);
                closeButton = Single<Button>(close.gameObject, ButtonCloseName);
            }

            // Module 47: every overlay's shared open and close, fading the
            // root's group and scaling the panel.
            var group = root.AddComponent<CanvasGroup>();
            var motion = root.AddComponent<OverlayMotion>();
            SetReferences(motion, (GroupField, group), (PanelField, panel));

            return new OverlayFrame(root, panel, closeButton, titleLabel, motion);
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

        private static void PlaceAtPanelBottom(RectTransform button)
        {
            UiBuilder.Place(button, new Vector2(AnchorMid, AnchorLow), new Vector2(0f, PanelButtonPosY), button.sizeDelta);
            Record(button);
        }

        private static void PlaceSheetButton(RectTransform button, float offsetX)
        {
            UiBuilder.Place(button, new Vector2(AnchorMid, AnchorLow), new Vector2(offsetX, PanelButtonPosY), new Vector2(SheetButtonWidth, SheetButtonHeight));
            Record(button);
        }

        private static TMP_Text SetNestedLabel(RectTransform button, string text)
        {
            var label = Single<TMP_Text>(button.gameObject, button.name);
            label.text = text;
            Record(label);
            return label;
        }

        /// <summary>The panel sprite behind a Store card, and its height in the Store's column.</summary>
        private static void AddCardFrame(RectTransform card, Sources sources)
        {
            AddSliced(card, sources.Panel, PanelColorHex, CardPanelPixelsPerUnitMultiplier);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = CardHeight;
        }

        /// <summary>A Store card's icon at its left, drawn in its own colours.</summary>
        private static Image AddCardIcon(RectTransform card, Sprite sprite)
        {
            var icon = UiBuilder.CreateRect(IconName, card);
            UiBuilder.Place(icon, new Vector2(AnchorLow, AnchorMid), new Vector2(CardIconInset, 0f), new Vector2(CardIconSize, CardIconSize));
            return UiBuilder.AddIcon(icon, sprite, ParseColor(IconColorHex));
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

        /// <summary>A Button Primary at a Store card's right, at the card button's size.</summary>
        private static RectTransform AddCardButton(RectTransform card, GameObject buttonPrefab)
        {
            var button = Nest(buttonPrefab, card);
            UiBuilder.Place(
                button, new Vector2(AnchorHigh, AnchorMid), new Vector2(-CardButtonInset, 0f), new Vector2(CardButtonWidth, CardButtonHeight));
            Record(button);
            return button;
        }

        /// <summary>Spans a card's text area, between the icon and the button, from <paramref name="yMin"/> to <paramref name="yMax"/> of its height.</summary>
        private static void CardTextBand(RectTransform rect, float yMin, float yMax)
        {
            UiBuilder.SetAnchors(rect, new Vector2(AnchorLow, yMin), new Vector2(AnchorHigh, yMax));
            rect.offsetMin = new Vector2(CardTextLeft, 0f);
            rect.offsetMax = new Vector2(-CardTextRight, 0f);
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
        /// A one-line label, left-aligned, in a band over the full height of
        /// <paramref name="parent"/>, from <paramref name="left"/> to
        /// <paramref name="right"/> in from its sides.
        /// </summary>
        private static TextMeshProUGUI AddBandText(
            RectTransform parent, Sources sources, string name, float left, float right, string text, float fontSize)
        {
            var rect = UiBuilder.CreateRect(name, parent);
            HorizontalBand(rect, left, right);
            var label = AddText(rect, sources, text, fontSize, OverlayTextColorHex);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        /// <summary>
        /// A grid of <paramref name="columns"/> cells of <paramref name="cell"/>
        /// size on <paramref name="content"/>, with one gap between the columns
        /// and at both sides, all equal, so the grid is centred in a viewport
        /// <paramref name="viewportWidth"/> wide with the cells at their own
        /// size; the content grows with its rows. Its top and bottom padding
        /// are at least <see cref="SoftScrollEdgeUnits"/>, so the viewport's
        /// soft edge fades no cell at rest.
        /// </summary>
        private static void AddCenteredGrid(RectTransform content, Vector2 cell, int columns, float viewportWidth, string cellName)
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

        /// <summary>One line of the Store's column — a section header, or the test store line — at <paramref name="height"/>.</summary>
        private static TMP_Text AddSectionLine(
            RectTransform column, Sources sources, string name, string text, float height, float fontSize, bool isCentred)
        {
            var rect = UiBuilder.CreateRect(name, column);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            var label = UiBuilder.AddLabel(rect, sources.Font, fontSize, ParseColor(PageTitleColorHex), isCentred);
            label.text = text;
            label.alignment = isCentred ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            return label;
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
        /// glyph edge clips: Fredoka-Bold SDF is sampled at 94 points with a
        /// padding of 7, which TMP reads as a range of 1 — outline and face
        /// dilate with the bold weight come to 0.49, and the underlay's
        /// offset, dilate and softness to 0.9.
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

        /// <summary>
        /// An icon placed where <paramref name="template"/> is, its anchors
        /// moved right by <paramref name="shift"/> of the parent's width so the
        /// glyph's drawn shape, not its file, is centred; tinted as an icon.
        /// </summary>
        private static GameObject AddLook(RectTransform parent, RectTransform template, string name, Sprite sprite, float shift)
        {
            var look = UiBuilder.CreateRect(name, parent);
            var offset = new Vector2(shift, 0f);
            look.anchorMin = template.anchorMin + offset;
            look.anchorMax = template.anchorMax + offset;
            look.pivot = template.pivot;
            look.anchoredPosition = template.anchoredPosition;
            look.sizeDelta = template.sizeDelta;
            var image = UiBuilder.AddIcon(look, sprite, ParseColor(IconColorHex));
            AddTint(look.gameObject, image, UiColorRole.Icon);
            return look.gameObject;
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

        private static void WarnIfUnexpected(string prefabName, float actual, float expected)
        {
            if (!Mathf.Approximately(actual, expected))
            {
                Debug.LogWarning(
                    $"{LogPrefix}: {prefabName} is {actual} tall, not the planned {expected}; Front End's pages are laid out with {actual}.");
            }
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

        /// <summary>A sprite drawn 9-sliced: it must import as one sprite, with a border.</summary>
        private static Sprite LoadSlicedSprite(string path)
        {
            var sprite = LoadSprite(path);
            if (sprite.border == Vector4.zero)
            {
                throw new InvalidOperationException(
                    $"{path} is drawn 9-sliced, so it needs a border (Sprite Editor: Border); it has none. Nothing was written.");
            }

            return sprite;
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

        /// <summary>Home Page, which must hold the Streak Area the streak bar is placed under.</summary>
        private static GameObject LoadHomePage()
        {
            var homePage = LoadHandMade(HomePageName);
            if (homePage.transform.Find(StreakAreaName) == null)
            {
                throw new InvalidOperationException(
                    $"{HomePageName} has no child '{StreakAreaName}' for the streak bar. Nothing was written.");
            }

            return homePage;
        }

        private static GameObject LoadHandMade(string name)
        {
            var path = PrefabPath(HandMadeFolder, name);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path)
                ?? throw new InvalidOperationException($"{path} is missing. Nothing was written.");
        }

        private readonly struct OverlayFrame
        {
            public OverlayFrame(GameObject root, RectTransform panel, Button close, TMP_Text title, OverlayMotion motion)
            {
                Root = root;
                Panel = panel;
                Close = close;
                Title = title;
                Motion = motion;
            }

            public GameObject Root { get; }
            public RectTransform Panel { get; }

            /// <summary>The close button; null for a frame built without one.</summary>
            public Button Close { get; }

            public TMP_Text Title { get; }

            /// <summary>The overlay's shared open and close (Module 47), wired to the root's CanvasGroup and the panel.</summary>
            public OverlayMotion Motion { get; }
        }

        /// <summary>A Settings row's toggle, the Button Round instance with its own icon switched off, its button and its label.</summary>
        private readonly struct ToggleRow
        {
            public ToggleRow(RectTransform toggle, RectTransform ownIcon, Button button, TMP_Text label)
            {
                Toggle = toggle;
                OwnIcon = ownIcon;
                Button = button;
                Label = label;
            }

            public RectTransform Toggle { get; }

            /// <summary>Button Round's own icon, switched off; the looks take its place.</summary>
            public RectTransform OwnIcon { get; }

            public Button Button { get; }
            public TMP_Text Label { get; }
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
