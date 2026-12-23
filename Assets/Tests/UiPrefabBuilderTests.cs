using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Editor;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.UI;
using GateRush.UI.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="UiPrefabBuilder"/> (Modules 35 to 38): the build
    /// writes the twenty-nine prefabs and nothing else, the Front End it
    /// builds reports no missing part, every overlay's, the Store's, its
    /// cards' and the Gold Pack Card's fields are wired, the hand-made
    /// buttons stay linked to their prefabs and their files unwritten, every
    /// tinted graphic carries its UI Config colour, and the front end starts
    /// as <see cref="FrontEnd.Show"/> leaves it. The streak's parts are fully
    /// wired. Module 38's Avatar Button and Profile overlay are fully wired,
    /// and the grid has five columns of the built Avatar Button. Module 39's
    /// Leaderboard page and Leaderboard Row are fully wired, the page
    /// creating its rows from the built row. Module 40's Level UI reports no
    /// missing part under a canvas, its views, the joker buttons and the
    /// in-level overlays are fully wired, the overlays are the built prefabs
    /// and start closed under a root saved inactive, the HUD's texts and
    /// colours come from the UI Config, Menu and Restart are Button Rounds
    /// with the home and return icons, and the bar's icons are the Joker
    /// Icons'; the hand-made prefabs stay unwritten. Module 50's second pass:
    /// the Top Bar, the Tab Bar and the Home Page are built, with the streak
    /// panel nested in the Home Page; the top bar's buttons, pills, icons and
    /// plus discs stand at the spec's measures and five-digit gold and the
    /// longest wait fit; the tab bar's band spans the window and its tabs keep
    /// to the column; the logo is two lines in its own font; on a wide window
    /// every page keeps to one centred 1080 column, and on a tall one Home's
    /// extra height goes either side of the logo and Ranks' to its list; the
    /// Store's cards stand in rows of three and fit without scrolling; the
    /// podium stands second, first, third over the list, which ends above
    /// the fixed row; and long names shrink, then end in an ellipsis. Module 41's Result and Confirm overlays are
    /// fully wired, nested in Level UI's Overlays and saved closed; their
    /// buttons are the theme's prefabs, Lose a life a red Button Primary and
    /// Menu a Button Round with the home icon, neither has a close button,
    /// and their texts come from the UI Config. Module 42's joker buttons are
    /// square Button Primaries with the square face and grey disabled look,
    /// the icon centred above the lip and the red badge hanging off the
    /// bottom-right corner, widening leftwards; every coin draws the owner's
    /// coin or pile of coins. Module 43: the joker buttons and the Store's
    /// cards have the lock wired, centred on their icons and saved hidden;
    /// the joker buttons' glow is saved hidden behind the ring and the
    /// button; a Store card shown locked hides the count and the buy button,
    /// and shown again restores them. Module 45: the build draws the new
    /// interface art, never tinted and never a replaced piece; there is no
    /// pressed look until Module 46; the joker buttons, badge and gap are
    /// about 1.4 times Module 42's and stay inside the row clear of its foot;
    /// the Front End's painting envelops the screen behind everything; and
    /// the Leaderboard Row holds the three medals. Its follow-up: the HUD's
    /// Menu and Restart are one large size, mirrored; the level label sits on
    /// the ribbon above the timer; the icons hang off their pills' left ends;
    /// the pills are symmetric and the gold pill centres alone; every part
    /// stays inside the row, which the top band holds unscaled; the white
    /// glyphs are 55 to 60 percent of their round buttons; every scrim is the
    /// UI Config's; the result panel shows a loss's hourglass and lost life
    /// and its Menu is close to the other buttons' height; Profile's name
    /// field is the pill with white text and the chosen avatar wears the gold
    /// ring; "Next life in" sits above the wait; and the Win Streak rule sits
    /// right under the shipped ladder. The UI polish pass: the joker icons
    /// are centred on the raised face, the marked glow is the round generated
    /// glow reaching past the button's corners, and the result panel has one
    /// size per shape, the middle the same gap under the title and over the
    /// buttons and the compact panel's sides as far from its widest row.
    /// </summary>
    /// <remarks>
    /// The build reads the project's real hand-made prefabs, sprites and UI
    /// Config, so these tests also fail when one of those is missing or
    /// unusable. It runs once, into a temporary folder deleted afterwards.
    /// </remarks>
    public class UiPrefabBuilderTests
    {
        private const string TestFolder = "Assets/UiPrefabBuilderTest";
        private const string HandMadeFolder = "Assets/Prefabs/UI";
        private const string UiConfigPath = "Assets/Config/UiConfig.asset";
        private const string FrontEndName = "Front End";
        private const string GoldPackCardName = "Gold Pack Card";
        private const string StreakMarkerName = "Streak Marker";
        private const string StreakBarName = "Streak Bar";
        private const string StreakLadderRowName = "Streak Ladder Row";
        private const string StreakPrizeName = "Streak Prize";
        private const string TopBarName = "Top Bar";
        private const string TabBarName = "Tab Bar";
        private const string HomePageName = "Home Page";
        private const string StorePageName = "Store Page";
        private const float StreakPanelTop = 54f;
        private const float TopBarHeight = 160f;
        private const float TabBarHeight = 220f;
        private const float ColumnWidth = 1080f;

        // Module 50's second pass, as the spec and the owner's corrections
        // give them on the 1080 x 1920 reference canvas.
        private const float BarButtonSize = 128f;
        private const float BarSideInset = 36f;
        private const float BarPillTop = 58f;
        private const float BarPillHeight = 88f;
        private const float BarGoldPillLeft = 204f;
        private const float BarGoldPillWidth = 290f;
        private const float BarLivesPillLeft = 546f;
        private const float BarLivesPillWidth = 300f;
        private const float BarIconHeight = 92f;
        private const float CoinOverhang = 20f;
        private const float HeartOverhang = 22f;
        private const float PlusDiscSize = 60f;
        private const float PlusDiscInset = 12f;
        private const string Digits = "0123456789";
        private const int LargestShownGold = 99999;
        private const float PlayWidth = 620f;
        private const float PlayHeight = 209f;
        private const float PlayBottom = 71f;
        private const float StoreCardWidth = 320f;
        private const float StoreCardHeight = 441f;
        private const float StoreCardGap = 24f;
        private const float RanksRowHeight = 128f;
        private static readonly TimeSpan LongestWait = new TimeSpan(0, 59, 59);
        private static readonly Vector2 ReferenceCanvas = new Vector2(1080f, 1920f);
        private static readonly Vector2 ReferencePage = new Vector2(1080f, 1920f - 160f - 220f);
        private static readonly Vector2 WideCanvas = new Vector2(3413f, 1920f);
        private static readonly Vector2 WidePage = new Vector2(3413f, 1920f - 160f - 220f);
        private static readonly Vector2 TallPage = new Vector2(1080f, 2400f - 160f - 220f);
        private static readonly Vector2 StreakPanelSize = new Vector2(1008f, 196f);
        private const string AvatarButtonName = "Avatar Button";
        private const string ProfileOverlayName = "Profile Overlay";
        private const string LeaderboardRowName = "Leaderboard Row";
        private const string LeaderboardPageName = "Leaderboard Page";
        private const int ProfileGridColumns = 5;
        private const string TintRoleField = "role";
        private const string TintTargetField = "target";
        private const float ExpectedScrollSensitivity = 20f;
        private const float Tolerance = 1e-4f;

        private const string LevelUiName = "Level UI";
        private const string LevelHudName = "Level HUD";
        private const string JokerBarName = "Joker Bar";
        private const string GoldPacksOverlayName = "Gold Packs Overlay";
        private const string JokerIconsPath = "Assets/Config/JokerIcons.asset";
        private const string HomeSpritePath = "Assets/ThirdParty/Kenney/GameIcons/home.png";
        private const string RestartSpritePath = "Assets/Art/Generated/Restart.png";

        // Module 50's level HUD pills, in units of the reference canvas.
        private const float TimerPillWidth = 336f;
        private const float TimerPillHeight = 104f;
        private const float GoldPillWidth = 190f;
        private const float GoldPillHeight = 60f;

        private const string ResultOverlayName = "Result Overlay";
        private const string ConfirmOverlayName = "Confirm Overlay";

        // Module 50's third pass: every popup a body 880 wide (Get Gold's
        // 1000) round a panel 800 wide (920) inside a deep line of 5; a body
        // is its panel, its buttons and 230 more (190 with no buttons: the
        // band, the line, the gap to the buttons and the foot); buttons 158
        // high, the red one 135; the small home button 134 wide beside a
        // button of 640, 26 apart; the X 92 by 90; titles from 60 down to 44;
        // Settings' rows 146; the large prize icon 215; End of Content's
        // trophy 140; the Win Streak panel at most 1100; the privacy text at
        // most 900; and Get Gold's cards at 0.86, their tags 58 high.
        private const float PopupWidth = 880f;
        private const float GoldPacksPopupWidth = 1000f;
        private const float PopupPanelWidth = 800f;
        private const float GoldPacksPanelWidth = 920f;
        private const float DeepLine = 5f;
        private const float ChromeWithButtons = 230f;
        private const float ChromeWithoutButtons = 190f;
        private const float PopupButtonHeight = 158f;
        private const float PopupRedButtonHeight = 135f;
        private const float HomeButtonWidth = 134f;
        private const float ButtonBesideHomeWidth = 640f;
        private const float PopupButtonGap = 26f;
        private const float CloseButtonWidth = 92f;
        private const float CloseButtonHeight = 90f;
        private const float PopupTitleFontSize = 72f;
        private const float PopupTitleMinFontSize = 44f;
        private const float SettingsRowHeight = 146f;
        private const float PrizeIconSize = 215f;
        private const float EndOfContentTrophySize = 140f;
        private const float WinStreakPanelMaxHeight = 1100f;
        private const float MessageLongTextHeight = 900f;
        private const float GoldPacksCardScale = 0.86f;
        private const float GoldTagHeight = 58f;
        private const string ConfirmActionName = "Action";
        private const string TrophySpritePath = "Assets/Art/Sprites/UI/trophy.png";

        // Module 50's last corrections, measured from the designs: titles at
        // 72 and popup button labels at 72, the red one's at 58; the rays twelve, gold #FFC93C, fading out 330
        // from the coin's centre and clipped by the panel; "+50" at 104;
        // Time's Up's hourglass 230 high beside the heart 150 high and "-1"
        // at 112, "You lost a life" at 46 under them; the confirmation's
        // heart 170 high and "-1" at 120; Settings' glyphs 60 percent of
        // their tile by their drawn shape and dividers 4 high in #DDE2F7; the
        // prize's name at 62 over its unlock line; Win Streak's rows flat
        // #E3E9FB, the next reward's in the tag's gold at 35 percent, and
        // its two counts at 52; secondary text at 4.5:1 on the panel as
        // drawn; and 24 clear between a title and its X.
        private const float PopupButtonLabelFontSize = 72f;
        private const float RedButtonLabelFontSize = 58f;
        private const int RaysCount = 12;
        private const float RaysRadius = 330f;
        private const string RaysColorHex = "#FFC93C";
        private const float GoldAmountFontSize = 104f;
        private const float LossHourglassHeight = 230f;
        private const float LossHeartHeight = 150f;
        private const float LossMinusFontSize = 112f;
        private const float LifeLineFontSize = 46f;
        private const float ConfirmHeartHeight = 170f;
        private const float ConfirmMinusFontSize = 120f;
        private const float SettingsGlyphShare = 0.6f;
        private const float SettingsDividerHeight = 4f;
        private const string SettingsDividerHex = "#DDE2F7";
        private const float PrizeNameFontSize = 62f;
        private const string LadderRowHex = "#E3E9FB";
        private const float NextRewardGoldAlpha = 0.35f;
        private const float WinStreakCountFontSize = 52f;
        private const float MinimumContrast = 4.5f;
        private const float TitleCloseClearance = 24f;

        // How near, per channel, a translucent colour drawn in linear light
        // must come to the sRGB mix the design states: one alpha cannot match
        // every channel's curve, so a few levels either way.
        private const float PerceivedMixTolerance = 12f / 255f;

        // ShowLong rounds the text's height up to a whole unit.
        private const float PrivacyHeightTolerance = 1f;

        // The muted texts the builder writes, so the contrast test cannot pass
        // on none: the test purchase note, the streak rule, the prize's unlock
        // line, the name hint and the statistics' labels, five kinds at least.
        private const int MutedTextFloor = 5;

        private const string CoinSpritePath = "Assets/Art/Sprites/UI/coin.png";
        private const string CoinsSpritePath = "Assets/Art/Sprites/UI/coins.png";

        private const string LockSpritePath = "Assets/Art/Sprites/UI/lock.png";

        // The UI polish pass: the marked glow is the generated round glow.
        private const string RoundGlowSpritePath = "Assets/Art/Generated/RoundGlow.png";

        // Module 45: the owner's interface art, drawn in its own colours.
        private const string InterfaceArtFolder = "Assets/Art/Sprites/UI/";
        private const string GoldMedalSpritePath = "Assets/Art/Sprites/UI/medal_gold.png";
        private const string SilverMedalSpritePath = "Assets/Art/Sprites/UI/medal_silver.png";
        private const string BronzeMedalSpritePath = "Assets/Art/Sprites/UI/medal_bronze.png";

        // Everything an image the builder itself draws may show since Module
        // 45: the game's own art — the generated avatars among it since the
        // follow-up — and the white Kenney glyphs kept on the new buttons.
        // Anything else is a replaced piece.
        private const string OwnArtFolder = "Assets/Art/";

        private static string[] KeptKenneyGlyphs => new[]
        {
            "Assets/ThirdParty/Kenney/GameIcons/home.png", "Assets/ThirdParty/Kenney/GameIcons/plus.png",
            "Assets/ThirdParty/Kenney/UIPack/Green/icon_checkmark.png"
        };

        // The Module 45 follow-up.
        private const string RuntimeConfigPath = "Assets/Config/RuntimeConfig.asset";
        private const string MetaConfigPath = "Assets/Config/MetaConfig.asset";
        private const string HourglassSpritePath = "Assets/Art/Sprites/UI/hourglass.png";
        private const string HeartSpritePath = "Assets/Art/Sprites/UI/heart.png";
        private const string RingSelectSpritePath = "Assets/Art/Sprites/UI/ring_select.png";

        // The Level scene's Canvas Scaler reference height, which the HUD's
        // row is laid out at.
        private const float ReferenceHeight = 1920f;

        // The Lives overlay's heart, about 150 tall, its count scaled as 48 was
        // in a 120 heart.
        private const float LivesHeartHeight = 150f;
        private const float LivesCountFontPerHeartHeight = 48f / 120f;

        // A scrolling list's soft edge: 40 units at the top and bottom.
        private const int SoftEdgeUnits = 40;

        // The outlined text on the painting: the material the build makes,
        // its shader, the theme's purple outline, the Store's test store line
        // at 28 on one line, and the Leaderboard's subtitle shrinking from 40
        // no lower than 32. TMP reads an atlas's padding as a range of 1, so
        // the outline (with face dilate and the bold weight) and the underlay
        // (offset, dilate and softness) each stay within it.
        private const string OutlinedTextMaterialPath = "Assets/Art/Fonts/Baloo2-ExtraBold SDF - Outline Underlay.mat";
        private const string DistanceFieldShaderName = "TextMeshPro/Distance Field";
        private const string OutlineColorHex = "#2A1650";
        private const string UnderlayColorHex = "#2A165099";
        private const string UnderlayColorProperty = "_UnderlayColor";

        // A colour read back from a material or a saved prefab may differ from
        // its constant in the last float digits: one step of an 8-bit channel.
        private const float ColourChannelTolerance = 1f / 255f;
        private const string UnderlayKeyword = "UNDERLAY_ON";
        private const string OutlineColorProperty = "_OutlineColor";
        private const string OutlineWidthProperty = "_OutlineWidth";
        private const string FaceDilateProperty = "_FaceDilate";
        private const string WeightBoldProperty = "_WeightBold";
        private const string UnderlayOffsetXProperty = "_UnderlayOffsetX";
        private const string UnderlayOffsetYProperty = "_UnderlayOffsetY";
        private const string UnderlayDilateProperty = "_UnderlayDilate";
        private const string UnderlaySoftnessProperty = "_UnderlaySoftness";
        private const float LeaderboardNoteMaxFontSize = 40f;
        private const float LeaderboardNoteMinFontSize = 32f;
        private const float PaddingRange = 1f;
        private const float BoldWeightShare = 0.25f;

        // Every overlay with a close button.
        private static string[] ClosedOverlayNames => new[]
        {
            "Settings Overlay", "Levels Overlay", "Lives Overlay", "Not Enough Gold Overlay", "Test Purchase Overlay",
            "Win Streak Overlay", ProfileOverlayName, GoldPacksOverlayName, EndOfContentOverlayName
        };

        // Module 49: the End of Content overlay, and the Message overlay's two
        // sizes, from the privacy text's measure: the tall text box holds its
        // 14 lines at 48, and the panel grows with it, so OK keeps its place
        // at the foot and the tall panel stays inside the reference screen.
        private const string EndOfContentOverlayName = "End of Content Overlay";
        private const string MessageOverlayName = "Message Overlay";
        private const string WinStreakOverlayName = "Win Streak Overlay";

        // The Win Streak rule: two lines, no smaller than 30, its text area
        // at least 24 from the panel's edge.
        private const int RuleLines = 2;
        private const float RuleMinFontSize = 30f;
        private const float RuleEdgeInset = 24f;

        // The popup texts known to wrap onto two lines: the Test Purchase
        // note, End of Content's line and the Win Streak rule.
        private const int MinimumWrappedPopupTexts = 3;
        private const float MessageTextMaxFontSize = 48f;
        private const float MessageTextMinFontSize = 40f;

        // The Store's Refill Lives card, and how far a text-only buy label is
        // raised onto the button's face above its lip.
        private const string LivesCardName = "Lives Card";
        private const float ButtonFaceRaise = 5f;

        // Every overlay the build draws over a scrim.
        private static string[] ScrimmedOverlayNames => new[]
        {
            "Settings Overlay", "Levels Overlay", "Lives Overlay", "Not Enough Gold Overlay", "Message Overlay",
            "Test Purchase Overlay", "Win Streak Overlay", "Streak Reward Overlay", ProfileOverlayName, GoldPacksOverlayName,
            ResultOverlayName, ConfirmOverlayName, EndOfContentOverlayName
        };

        // Module 50's joker bar: round buttons 296 apart, with a padlock small
        // enough to leave the icon readable. The face's centre stands half the
        // lip above the centre of the button's rect, which holds the sprite
        // whole. Positions on the rim are computed through a cosine, so they
        // are compared within a hundredth of a unit.
        private const float JokerPitch = 296f;

        // In pixels of a 1080 x 1920 screen: the joker row 278 high, drawn at
        // scale 1; faces 176 across with an 11 lip, their tops at about 1,694
        // from the screen's top; level 4's tray lip at 1,676, which the
        // selected ring's top stays below; the ring 12 out from the face and
        // raised 4; the caption's ink pill 48 high from 217 to 265 below the
        // row's top, its text 34; the HUD's hourglass 76 high and coin 44
        // high; the HUD buttons' faces from 52, their glyphs 55 percent of
        // the face's height without its lip.
        private const float JokerRowHeight = 278f;
        private const float JokerFaceDiameter = 176f;
        private const float JokerLip = 11f;
        private const float JokerFaceTopFromScreenTop = 1694f;
        private const float JokerFaceTopTolerance = 2f;
        private const float LevelFourTrayLipFromScreenTop = 1676f;
        private const float JokerRingOutset = 12f;
        private const float JokerSelectedRaise = 4f;
        private const float JokerCaptionHeight = 48f;
        private const float JokerCaptionTop = 217f;
        private const float JokerCaptionBottom = 265f;
        private const float JokerCaptionFontSize = 34f;
        private const float JokerIconShare = 0.64f;
        private const float JokerIconMaxShare = 0.67f;
        private const float JokerBadgeShare = 0.41f;
        private const float JokerLockShare = 0.385f;
        private const float JokerGlowShare = 1.5f;
        private const float JokerSelectedRingTopBelowRowTop = 36f;
        private const float LevelFourTrayLipBelowRowTop = 34f;
        private const float HourglassHeight = 76f;
        private const float HudCoinHeight = 44f;
        private const float HudFaceTop = 52f;
        private const float HudGlyphShare = 0.55f;
        private const float GlyphMeasureTolerance = 0.5f;
        private const float OutputReferenceWidth = 1080f;

        // A part's share of the face, as it was, within a fifth of a percent.
        private const float ShareTolerance = 0.002f;
        private const float SmallLockMaxShareOfIcon = 0.75f;
        private const float ShapeTolerance = 0.01f;
        private static Vector2 FaceCentre => new Vector2(0f, UiArtRecipe.JokerButtonLipPixels / 2f);

        private const string ThemeConfigPath = "Assets/Config/ThemeConfig.asset";

        // The corrections to pass 2, in pixels of a 1080 x 1920 screen: the
        // top bar's buttons wear the square icon button, 128 with a 9 lip in
        // a 160 rect holding its shadow margin, the avatar 112 inside; the
        // streak's markers at 400, 600 and 890 on the panel, never touching,
        // its track from 276, its flame 118 high, its count at 74, the rings
        // of the markers ahead and next 6 wide; the 4,000 pack's piles 10
        // clear of each other at least; the lives card's heart 116 high with
        // 24 before its name; the test store note at 28, 8 clear of the
        // selected tab's raised tile at least; the podium's rings 9 wide in
        // their places' colours and its medals 82 high; idle tabs at 80
        // percent.
        private const float HudButtonSize = 160f;
        private const float FaceWithoutLip = 128f - 9f;
        private const float BarAvatarSize = 112f;
        private static readonly float[] StreakMarkerCentres = { 400f, 600f, 890f };
        private const float StreakTrackLeft = 276f;
        private const float StreakFireHeight = 118f;
        private const float StreakCountFontSize = 74f;
        private const float MarkerRingWidth = 6f;
        private const float PileClearance = 10f;
        private const float LivesHeartHeightOnCard = 116f;
        private const float LivesNameGap = 24f;
        private const float StoreNoteTileClearance = 8f;
        private const float PodiumRingWidth = 9f;
        private const float PodiumMedalHeight = 82f;
        private const float IdleTabAlpha = 0.8f;
        private static readonly string[] PlaceRingHexes = { "#FFAE22", "#A9B6D4", "#CF7C3F" };
        private const string HighlightTopHex = "#FFE98F";
        private const string HighlightFootHex = "#FFC94A";

        // A laid-out prefab is rebuilt twice: a fitter's size settles in the
        // first pass, and the group that places it reads it in the second.
        private const int LayoutPasses = 2;

        // The sprites Module 50's first pass replaced on the level's
        // interface: the dark pill and the ribbon of the HUD, the square
        // joker faces and the back arrow that read as undo.
        private static string[] ReplacedLevelSprites => new[]
        {
            "Assets/Art/Sprites/UI/pill.png", "Assets/Art/Sprites/UI/ribbon.png", "Assets/Art/Sprites/UI/button_square_green.png",
            "Assets/Art/Sprites/UI/button_square_grey.png", "Assets/ThirdParty/Kenney/GameIcons/return.png"
        };

        // The sprites Module 50's second pass replaced on the pages and the
        // bars: the dark pill and the ribbon.
        private static string[] PageReplacedSprites => new[]
        {
            "Assets/Art/Sprites/UI/pill.png", "Assets/Art/Sprites/UI/ribbon.png"
        };

        private static string[] OutputNames => new[]
        {
            GoldPackCardName, StorePageName, LeaderboardRowName, LeaderboardPageName, "Settings Overlay", "Levels Overlay", "Lives Overlay",
            "Not Enough Gold Overlay", "Message Overlay", "Test Purchase Overlay", StreakMarkerName, StreakBarName,
            StreakLadderRowName, "Win Streak Overlay", StreakPrizeName, "Streak Reward Overlay", AvatarButtonName,
            ProfileOverlayName, FrontEndName, GoldPacksOverlayName, LevelHudName, JokerBarName, LevelUiName,
            ResultOverlayName, ConfirmOverlayName, EndOfContentOverlayName, TopBarName, TabBarName, HomePageName
        };

        private static (Type type, string prefabName)[] LevelOverlays => new[]
        {
            (typeof(NotEnoughGoldOverlay), "Not Enough Gold Overlay"), (typeof(GoldPacksOverlay), GoldPacksOverlayName),
            (typeof(TestPurchaseOverlay), "Test Purchase Overlay"), (typeof(MessageOverlay), "Message Overlay"),
            (typeof(ResultOverlay), ResultOverlayName), (typeof(ConfirmOverlay), ConfirmOverlayName)
        };

        private static string[] HandMadeNames => new[]
        {
            "Button Close", "Button Primary", "Button Round", "Button Secondary", "Level Button"
        };

        private static Type[] OverlayTypes => new[]
        {
            typeof(SettingsOverlay), typeof(LevelsOverlay), typeof(LivesOverlay),
            typeof(NotEnoughGoldOverlay), typeof(MessageOverlay), typeof(TestPurchaseOverlay),
            typeof(WinStreakOverlay), typeof(StreakRewardOverlay), typeof(ProfileOverlay), typeof(EndOfContentOverlay)
        };

        private string folder;
        private Dictionary<string, byte[]> handMadeBefore;

        [OneTimeSetUp]
        public void BuildOnce()
        {
            handMadeBefore = HandMadeNames.ToDictionary(name => name, name => File.ReadAllBytes(HandMadePath(name)));
            folder = AssetDatabase.GenerateUniqueAssetPath(TestFolder);
            var slash = folder.LastIndexOf('/');
            AssetDatabase.CreateFolder(folder.Substring(0, slash), folder.Substring(slash + 1));
            UiPrefabBuilder.Build(folder);
        }

        [OneTimeTearDown]
        public void DeleteFolder()
        {
            if (folder != null && AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void Build_IntoFolder_WritesExactlyTheTwentyNinePrefabs()
        {
            var names = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                .Select(guid => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)))
                .ToList();

            CollectionAssert.AreEquivalent(OutputNames, names);
        }

        [Test]
        public void ExistingOutputs_AfterBuild_NamesAllTwentyNine()
        {
            var existing = UiPrefabBuilder.ExistingOutputs(folder);

            CollectionAssert.AreEquivalent(OutputNames.Select(name => $"{folder}/{name}.prefab"), existing);
        }

        [Test]
        public void Build_HandMadePrefabs_StayUnwritten()
        {
            var changed = HandMadeNames
                .Where(name => !File.ReadAllBytes(HandMadePath(name)).SequenceEqual(handMadeBefore[name]))
                .ToList();

            CollectionAssert.IsEmpty(changed, "hand-made prefabs whose files the build changed");
        }

        [Test]
        public void Build_FrontEndUnderCanvas_MissingSetupReportsNothing()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                // FrontEnd requires a Canvas above it, which the prefab leaves
                // to the scene.
                var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                SceneManager.MoveGameObjectToScene(canvas, scene);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadBuilt(FrontEndName), canvas.transform);

                var problem = instance.GetComponent<FrontEnd>().MissingSetup();

                Assert.IsNull(problem, problem);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCase(typeof(SettingsOverlay), 11)]
        [TestCase(typeof(LevelsOverlay), 3)]
        [TestCase(typeof(LivesOverlay), 6)]
        [TestCase(typeof(NotEnoughGoldOverlay), 3)]
        [TestCase(typeof(MessageOverlay), 5)]
        [TestCase(typeof(EndOfContentOverlay), 4)]
        [TestCase(typeof(TestPurchaseOverlay), 6)]
        [TestCase(typeof(StoreScreen), 11)]
        [TestCase(typeof(WinStreakOverlay), 7)]
        [TestCase(typeof(StreakRewardOverlay), 4)]
        [TestCase(typeof(StreakBar), 5)]
        [TestCase(typeof(ProfileOverlay), 16)]
        [TestCase(typeof(LeaderboardScreen), 9)]
        [TestCase(typeof(LeaderboardPodium), 3)]
        [TestCase(typeof(TopBar), 8)]
        [TestCase(typeof(TabBar), 3)]
        [TestCase(typeof(HomeScreen), 2)]
        [TestCase(typeof(FrontEnd), 22)]
        public void Build_View_EverySerializedReferenceIsAssigned(Type viewType, int expectedFields)
        {
            var view = LoadBuilt(FrontEndName).GetComponentInChildren(viewType, true);
            Assert.IsNotNull(view, viewType.Name);

            AssertEveryReferenceAssigned(view, expectedFields);
        }

        [Test]
        public void Build_StoreItemCards_EveryReferenceIsAssigned()
        {
            var cards = LoadBuilt(FrontEndName).GetComponentsInChildren<StoreItemCard>(true);

            Assert.AreEqual(4, cards.Length, "the Clock, Rocket, Broom and Lives cards");
            foreach (var card in cards)
            {
                AssertEveryReferenceAssigned(card, 8);
            }
        }

        [Test]
        public void Build_TabButtons_EveryReferenceIsAssignedAndOnlyHomeIsSelected()
        {
            var tabs = LoadBuilt(FrontEndName).GetComponentsInChildren<TabButton>(true);

            Assert.AreEqual(3, tabs.Length, "the Store, Home and Ranks tabs");
            foreach (var tab in tabs)
            {
                AssertEveryReferenceAssigned(tab, 3);
                using (var serialized = new SerializedObject(tab))
                {
                    var isHome = tab.name == "Home Tab";
                    Assert.AreEqual(isHome, Reference<GameObject>(serialized, "selectedLook").activeSelf, $"{tab.name}: selected look");
                    Assert.AreEqual(!isHome, Reference<GameObject>(serialized, "idleLook").activeSelf, $"{tab.name}: idle look");
                }
            }
        }

        [Test]
        public void Build_LeaderboardPlaces_EveryReferenceIsAssigned()
        {
            var places = LoadBuilt(LeaderboardPageName).GetComponentsInChildren<LeaderboardPlace>(true);

            Assert.AreEqual(LeaderboardPodium.PlaceCount, places.Length);
            foreach (var place in places)
            {
                AssertEveryReferenceAssigned(place, 3);
            }
        }

        [Test]
        public void Build_StoreItemCards_LockIsTheLockedSpriteAtTheTopRightSavedHidden()
        {
            var cards = LoadBuilt(FrontEndName).GetComponentsInChildren<StoreItemCard>(true);
            Assert.AreEqual(4, cards.Length, "the Clock, Rocket, Broom and Lives cards");

            foreach (var card in cards)
            {
                using (var serialized = new SerializedObject(card))
                {
                    AssertAtTopRightSavedHidden(Reference<GameObject>(serialized, "lockIcon"), card.name);
                    Assert.AreEqual(
                        LockSpritePath, AssetDatabase.GetAssetPath(Reference<GameObject>(serialized, "lockIcon").GetComponent<Image>().sprite),
                        $"{card.name}'s lock");
                }
            }
        }

        [Test]
        public void Build_StoreItemCards_JokerCountBadgeIsAtTheTopRightAndTheLivesCardHasItHidden()
        {
            var cards = LoadBuilt(FrontEndName).GetComponentsInChildren<StoreItemCard>(true);
            Assert.AreEqual(4, cards.Length, "the Clock, Rocket, Broom and Lives cards");

            foreach (var card in cards)
            {
                using (var serialized = new SerializedObject(card))
                {
                    var badge = Reference<GameObject>(serialized, "countBadge");
                    var badgeRect = (RectTransform)badge.transform;
                    Assert.AreEqual(Vector2.one, badgeRect.anchorMin, $"{card.name}'s badge is anchored at the top right");
                    Assert.AreEqual(Vector2.one, badgeRect.pivot, $"{card.name}'s badge is pivoted at the top right");
                    Assert.AreEqual(card.name != LivesCardName, badge.activeSelf, $"{card.name}: only a joker card shows its count");
                }
            }
        }

        [Test]
        public void StoreItemCard_ShowLockedThenShow_HidesThenRestoresTheCountAndTheBuyButton()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var contents = PrefabUtility.LoadPrefabContents($"{folder}/{FrontEndName}.prefab");
            try
            {
                var card = contents.GetComponentsInChildren<StoreItemCard>(true).First(item => item.name != LivesCardName);
                var count = StoreTexts.JokerCount(3, config);
                var unlocksAt = StoreTexts.UnlocksAt(10, config);
                var price = StoreTexts.GoldPrice(100, config);

                card.ShowLocked(unlocksAt, config);
                var locked = LookOf(card);
                card.Show(count, price, config);
                var unlocked = LookOf(card);

                Assert.IsFalse(locked.isCountShown, "a locked card never shows the count held");
                Assert.AreEqual(unlocksAt, locked.statusText, "the pill says the level it unlocks at");
                Assert.IsTrue(locked.isStatusShown);
                Assert.IsFalse(locked.isBuyShown, "a locked card has no buy button, so no price and no press");
                Assert.IsTrue(locked.isLockShown);
                Assert.AreEqual(config.LockedIconAlpha, locked.iconAlpha, "the icon is dimmed");
                Assert.IsTrue(unlocked.isCountShown, "the count comes back once unlocked");
                Assert.AreEqual(count, unlocked.countText);
                Assert.IsFalse(unlocked.isStatusShown);
                Assert.IsTrue(unlocked.isBuyShown);
                Assert.IsFalse(unlocked.isLockShown);
                Assert.AreEqual(1f, unlocked.iconAlpha, "the icon is opaque again");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        [Test]
        public void StoreItemCard_ShowStatusThenShow_SwapsThePillAndTheButtonInTheSamePlace()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var contents = PrefabUtility.LoadPrefabContents($"{folder}/{FrontEndName}.prefab");
            try
            {
                var card = contents.GetComponentsInChildren<StoreItemCard>(true).Single(item => item.name == LivesCardName);
                var price = StoreTexts.GoldPrice(300, config);

                card.ShowStatus(config.LivesFullLabel, config);
                var full = LookOf(card);
                card.Show(null, price, config);
                var refill = LookOf(card);
                RectTransform pill;
                RectTransform button;
                using (var serialized = new SerializedObject(card))
                {
                    pill = (RectTransform)Reference<GameObject>(serialized, "statusPill").transform;
                    button = (RectTransform)Reference<Button>(serialized, "buyButton").transform;
                }

                Assert.IsTrue(full.isStatusShown, "full lives: the pill");
                Assert.AreEqual(config.LivesFullLabel, full.statusText);
                Assert.IsFalse(full.isBuyShown, "full lives: no button");
                Assert.IsFalse(full.isCountShown, "the lives card has no count");
                Assert.IsTrue(refill.isBuyShown, "lives to refill: the button");
                Assert.IsFalse(refill.isStatusShown);
                Assert.IsFalse(refill.isCountShown, "a null count shows no badge");
                Assert.AreEqual(button.anchoredPosition.x, pill.anchoredPosition.x, Tolerance, "the pill stands where the button does");
                Assert.AreEqual(button.sizeDelta.x, pill.sizeDelta.x, Tolerance, "the pill is as wide as the button");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        [Test]
        public void Build_GoldPackCard_EveryReferenceIsAssigned()
        {
            var card = LoadBuilt(GoldPackCardName).GetComponent<GoldPackCard>();
            Assert.IsNotNull(card, nameof(GoldPackCard));

            AssertEveryReferenceAssigned(card, 5);
        }

        [TestCase(StreakMarkerName, typeof(StreakMarker), 5)]
        [TestCase(StreakLadderRowName, typeof(StreakLadderRow), 5)]
        [TestCase(StreakPrizeName, typeof(StreakPrize), 3)]
        public void Build_StreakPartPrefab_EveryReferenceIsAssigned(string prefabName, Type viewType, int expectedFields)
        {
            var view = LoadBuilt(prefabName).GetComponent(viewType);
            Assert.IsNotNull(view, viewType.Name);

            AssertEveryReferenceAssigned(view, expectedFields);
        }

        [Test]
        public void Build_AvatarButton_EveryReferenceIsAssigned()
        {
            var cell = LoadBuilt(AvatarButtonName).GetComponent<AvatarButton>();
            Assert.IsNotNull(cell, nameof(AvatarButton));

            AssertEveryReferenceAssigned(cell, 3);
        }

        [Test]
        public void Build_LeaderboardRow_EveryReferenceIsAssigned()
        {
            var row = LoadBuilt(LeaderboardRowName).GetComponent<LeaderboardRow>();
            Assert.IsNotNull(row, nameof(LeaderboardRow));

            AssertEveryReferenceAssigned(row, 11);
        }

        [Test]
        public void Build_LeaderboardRow_MedalsAreTheThreeMedalSpritesInRankOrder()
        {
            var row = LoadBuilt(LeaderboardRowName).GetComponent<LeaderboardRow>();
            Assert.IsNotNull(row, nameof(LeaderboardRow));

            using (var serialized = new SerializedObject(row))
            {
                Assert.AreEqual(GoldMedalSpritePath, AssetDatabase.GetAssetPath(Reference<Sprite>(serialized, "goldMedal")));
                Assert.AreEqual(SilverMedalSpritePath, AssetDatabase.GetAssetPath(Reference<Sprite>(serialized, "silverMedal")));
                Assert.AreEqual(BronzeMedalSpritePath, AssetDatabase.GetAssetPath(Reference<Sprite>(serialized, "bronzeMedal")));
            }
        }

        [Test]
        public void Build_LeaderboardPage_CreatesItsRowsFromTheBuiltLeaderboardRow()
        {
            var screen = LoadBuilt(LeaderboardPageName).GetComponent<LeaderboardScreen>();
            Assert.IsNotNull(screen, nameof(LeaderboardScreen));

            LeaderboardRow prefab;
            using (var serialized = new SerializedObject(screen))
            {
                prefab = (LeaderboardRow)serialized.FindProperty("rowPrefab").objectReferenceValue;
            }

            Assert.AreEqual($"{folder}/{LeaderboardRowName}.prefab", AssetDatabase.GetAssetPath(prefab), "the built Leaderboard Row");
        }

        [Test]
        public void Build_ProfileOverlay_GridHasFiveColumnsOfTheBuiltAvatarButton()
        {
            var profile = LoadBuilt(ProfileOverlayName).GetComponent<ProfileOverlay>();
            Assert.IsNotNull(profile, nameof(ProfileOverlay));

            var grid = profile.GetComponentInChildren<GridLayoutGroup>(true);
            AvatarButton prefab;
            using (var serialized = new SerializedObject(profile))
            {
                prefab = (AvatarButton)serialized.FindProperty("avatarButtonPrefab").objectReferenceValue;
            }

            Assert.IsNotNull(grid, "the grid's layout group");
            Assert.AreEqual(GridLayoutGroup.Constraint.FixedColumnCount, grid.constraint);
            Assert.AreEqual(ProfileGridColumns, grid.constraintCount);
            Assert.AreEqual(((RectTransform)prefab.transform).sizeDelta, grid.cellSize, "cells at the Avatar Button's own size");
            Assert.AreEqual($"{folder}/{AvatarButtonName}.prefab", AssetDatabase.GetAssetPath(prefab), "the built Avatar Button");
        }

        [Test]
        public void Build_HomePage_StreakBarIsANestedInstanceOfTheBuiltStreakBarAtThePanelsPlace()
        {
            var home = LoadBuilt(HomePageName);
            var bar = home.GetComponentInChildren<StreakBar>(true);
            Assert.IsNotNull(bar, nameof(StreakBar));
            var barRect = (RectTransform)bar.transform;

            var source = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(bar.gameObject));

            Assert.AreEqual($"{folder}/{StreakBarName}.prefab", source, "a nested instance of the built Streak Bar");
            Assert.AreEqual(home.transform, barRect.parent.parent, "the panel is in the page's own column");
            Assert.AreEqual(StreakPanelSize, barRect.rect.size, "the panel's size on the reference column");
            Assert.AreEqual(StreakPanelTop, -barRect.offsetMax.y, Tolerance, "the panel's top under the top bar");
        }

        [Test]
        public void Build_TintedGraphics_CarryTheirUiConfigOrFirstThemeColour()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var theme = FirstTheme();
            var tints = LoadBuilt(FrontEndName).GetComponentsInChildren<UiTint>(true)
                .Concat(LoadBuilt(GoldPackCardName).GetComponentsInChildren<UiTint>(true))
                .Concat(LoadBuilt(LeaderboardRowName).GetComponentsInChildren<UiTint>(true))
                .Concat(LoadBuilt(LevelUiName).GetComponentsInChildren<UiTint>(true))
                .ToList();
            var wrong = new List<string>();

            foreach (var tint in tints)
            {
                using (var serialized = new SerializedObject(tint))
                {
                    var role = (UiColorRole)serialized.FindProperty(TintRoleField).intValue;
                    var target = (Graphic)serialized.FindProperty(TintTargetField).objectReferenceValue;
                    if (target == null || target.color != UiTint.ColorFor(role, config, theme))
                    {
                        wrong.Add($"{tint.name} ({role})");
                    }
                }
            }

            Assert.That(tints.Count, Is.GreaterThan(OverlayTypes.Length), "the white glyphs, the plain shapes and the background are tinted");
            CollectionAssert.IsEmpty(wrong, "tinted graphics without their UI Config or first theme colour");
        }

        [Test]
        public void Build_CoinGraphics_AreTheOwnersCoinSpritesDrawnWhite()
        {
            var coins = BuilderDrawnImages()
                .Where(image => image.name == "Coin" || image.name == "Coin Stack")
                .ToList();
            var paths = coins.Select(image => AssetDatabase.GetAssetPath(image.sprite)).ToList();
            var wrong = coins
                .Where(image => (AssetDatabase.GetAssetPath(image.sprite) != CoinSpritePath && AssetDatabase.GetAssetPath(image.sprite) != CoinsSpritePath)
                    || image.color != Color.white)
                .Select(image => $"{image.name}: {AssetDatabase.GetAssetPath(image.sprite)} in {image.color}")
                .ToList();

            CollectionAssert.Contains(paths, CoinSpritePath, "the single coin is drawn somewhere");
            CollectionAssert.Contains(paths, CoinsSpritePath, "the pile of coins is drawn somewhere");
            CollectionAssert.IsEmpty(wrong, "coins drawing another sprite, or not in their own colours");
        }

        [Test]
        public void Build_InterfaceArtTheBuildDraws_IsNeverTinted()
        {
            // The white shapes Build UI Art draws under Sprites/UI (the
            // rounded shape, the circle and the chevron) exist to be tinted,
            // and the idle tabs' icons are dimmed by design with the Idle Tab
            // Icon role, so exactly they are exempt.
            var shapes = WhiteShapePaths();
            var tinted = BuildTints()
                .Where(pair => pair.path.StartsWith(InterfaceArtFolder) && !shapes.Contains(pair.path))
                .Where(pair => RoleOf(pair.tint) != UiColorRole.IdleTabIcon)
                .Select(pair => $"{pair.tint.name} ({RoleOf(pair.tint)}): {pair.path}")
                .ToList();

            CollectionAssert.IsEmpty(tinted, "tints on sprites drawn in their own colours");
        }

        [Test]
        public void Build_ThemesBakedSurfaces_AreNeverTinted()
        {
            var paths = UiArtCommand.Paths(UiArtCommand.DefaultFolders);
            var baked = new HashSet<string>(
                paths.Trays.Concat(paths.IconButtons).Concat(paths.JokerButtons).Concat(paths.LevelButtons)
                    .Concat(paths.Cards.SelectMany(heights => heights)).Concat(paths.SecondaryButtons.SelectMany(heights => heights))
                    .Concat(paths.MainButtons)
                    .Concat(new[] { paths.RedButton, paths.CloseButton, paths.SwitchOnTrack, paths.SwitchOffTrack, paths.LevelButtonPlayed }));

            var tinted = BuildTints()
                .Where(pair => baked.Contains(pair.path))
                .Select(pair => $"{pair.tint.name} ({RoleOf(pair.tint)}): {pair.path}")
                .ToList();

            CollectionAssert.IsEmpty(tinted, "tints on the themes' trays, icon buttons and joker buttons, which carry their colours");
        }

        [Test]
        public void Build_WhiteShapes_AreTheOnlyInterfaceArtTheBuildTints()
        {
            var shapes = WhiteShapePaths();

            var tintedShapes = BuildTints().Select(pair => pair.path).Where(shapes.Contains).Distinct().ToList();

            Assert.That(tintedShapes, Is.Not.Empty, "the pills, the badge and the ring are white shapes tinted by the theme");
            Assert.That(shapes.All(path => path.StartsWith(InterfaceArtFolder)), Is.True, "the exemption names only the shapes under Sprites/UI");
            Assert.AreEqual(3, shapes.Count, "exactly the rounded shape, the circle and Settings' chevron, drawn in the theme's ink");
        }

        [Test]
        public void Build_BuilderDrawnImages_UseNoReplacedSprite()
        {
            var kept = KeptKenneyGlyphs;
            var replaced = BuilderDrawnImages()
                .Where(image => image.sprite != null)
                .Select(image => (image, path: AssetDatabase.GetAssetPath(image.sprite)))
                .Where(pair => !pair.path.StartsWith(OwnArtFolder) && !kept.Contains(pair.path))
                .Select(pair => $"{pair.image.name}: {pair.path}")
                .Distinct()
                .ToList();

            CollectionAssert.IsEmpty(replaced, "images still drawing a piece Module 45 replaced");
        }

        [Test]
        public void Build_ScrollRects_UseTheBuilderScrollSensitivity()
        {
            var scrollRects = LoadBuilt(FrontEndName).GetComponentsInChildren<ScrollRect>(true);

            Assert.AreEqual(
                6, scrollRects.Length,
                "the Store page's, the Leaderboard page's, the Levels overlay's, the Message overlay's, the Win Streak overlay's and Profile's");
            foreach (var scrollRect in scrollRects)
            {
                Assert.AreEqual(ExpectedScrollSensitivity, scrollRect.scrollSensitivity, $"'{scrollRect.name}' scroll sensitivity");
            }
        }

        [Test]
        public void Build_FrontEnd_BarsAndHomeAreNestedInstancesOfTheBuiltPrefabs()
        {
            var frontEnd = LoadBuilt(FrontEndName);

            var topBar = SourcePath(frontEnd.GetComponentInChildren<TopBar>(true));
            var tabBar = SourcePath(frontEnd.GetComponentInChildren<TabBar>(true));
            var home = SourcePath(frontEnd.GetComponentInChildren<HomeScreen>(true));

            Assert.AreEqual($"{folder}/{TopBarName}.prefab", topBar);
            Assert.AreEqual($"{folder}/{TabBarName}.prefab", tabBar);
            Assert.AreEqual($"{folder}/{HomePageName}.prefab", home);
        }

        [Test]
        public void Build_FrontEnd_HandMadeButtonsStayLinkedToTheirPrefabs()
        {
            var home = LoadBuilt(HomePageName);
            var topBar = LoadBuilt(TopBarName);

            var play = SourcePath(Named(home, "Play Button"));
            var settings = SourcePath(Named(topBar, "Settings"));

            Assert.AreEqual(HandMadePath("Button Primary"), play, "Play is a Button Primary");
            Assert.AreEqual(HandMadePath("Button Round"), settings, "the cog is a Button Round");
        }

        [Test]
        public void Build_FrontEnd_StartsOnHomeWithNoOverlay()
        {
            var root = LoadBuilt(FrontEndName).transform;

            var pages = root.Find("Safe/Pages");
            var overlays = root.Find("Overlays");

            Assert.IsFalse(root.gameObject.activeSelf, "the root is saved closed");
            Assert.IsNotNull(pages, "Safe/Pages");
            Assert.IsTrue(pages.Find("Home Page").gameObject.activeSelf, "Home Page");
            Assert.IsFalse(pages.Find("Store Page").gameObject.activeSelf, "Store Page");
            Assert.IsFalse(pages.Find("Leaderboard Page").gameObject.activeSelf, "Leaderboard Page");
            Assert.IsNotNull(overlays, "Overlays sits directly under the root, outside Safe");
            Assert.AreEqual(root, overlays.parent);
            foreach (var overlayType in OverlayTypes)
            {
                var overlay = root.GetComponentInChildren(overlayType, true);
                Assert.AreEqual(overlays, overlay.transform.parent, $"{overlayType.Name} is under Overlays");
                Assert.IsFalse(overlay.gameObject.activeSelf, $"{overlayType.Name} starts closed");
            }
        }

        [Test]
        public void Build_LevelUiUnderCanvas_MissingSetupReportsNothing()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                // LevelUi requires a Canvas above it, which the prefab leaves
                // to the scene.
                var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                SceneManager.MoveGameObjectToScene(canvas, scene);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadBuilt(LevelUiName), canvas.transform);

                var problem = instance.GetComponent<LevelUi>().MissingSetup();

                Assert.IsNull(problem, problem);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCase(typeof(LevelUi), 10)]
        [TestCase(typeof(LevelHud), 8)]
        [TestCase(typeof(CoinFlightView), 3)]
        [TestCase(typeof(JokerBarView), 3)]
        [TestCase(typeof(GoldPacksOverlay), 5)]
        [TestCase(typeof(NotEnoughGoldOverlay), 3)]
        [TestCase(typeof(TestPurchaseOverlay), 6)]
        [TestCase(typeof(MessageOverlay), 5)]
        [TestCase(typeof(ResultOverlay), 23)]
        [TestCase(typeof(ConfirmOverlay), 7)]
        public void Build_LevelUiView_EverySerializedReferenceIsAssigned(Type viewType, int expectedFields)
        {
            var view = LoadBuilt(LevelUiName).GetComponentInChildren(viewType, true);
            Assert.IsNotNull(view, viewType.Name);

            AssertEveryReferenceAssigned(view, expectedFields);
        }

        [Test]
        public void Build_JokerBarButtons_EveryReferenceIsAssignedAndTheyRiseWhenSelected()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);

            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");
            foreach (var button in buttons)
            {
                AssertEveryReferenceAssigned(button, 12);
                using (var serialized = new SerializedObject(button))
                {
                    Assert.That(serialized.FindProperty("selectedRaise").floatValue, Is.GreaterThan(0f), $"{button.name} rises when selected");
                }
            }
        }

        [Test]
        public void Build_JokerBar_IconsAreTheJokerIconsInClockRocketBroomOrder()
        {
            var icons = AssetDatabase.LoadAssetAtPath<JokerIcons>(JokerIconsPath);
            Assert.IsNotNull(icons, JokerIconsPath);
            var bar = LoadBuilt(JokerBarName).GetComponent<JokerBarView>();
            Assert.IsNotNull(bar, nameof(JokerBarView));

            using (var serialized = new SerializedObject(bar))
            {
                Assert.AreEqual(icons.IconOf(JokerKind.Clock), IconOf(serialized, "clock"));
                Assert.AreEqual(icons.IconOf(JokerKind.Rocket), IconOf(serialized, "rocket"));
                Assert.AreEqual(icons.IconOf(JokerKind.Broom), IconOf(serialized, "broom"));
            }
        }

        [Test]
        public void Build_JokerBarButtons_AreButtonPrimariesWearingTheThemesRoundButtonWhole()
        {
            var theme = FirstTheme();
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var button = Reference<Button>(serialized, "button");
                    var slot = ((RectTransform)view.transform).sizeDelta;
                    var themeSprite = button.image.GetComponent<UiThemeSprite>();

                    Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(button), view.name);
                    Assert.AreEqual(theme.JokerButton, button.image.sprite, $"{view.name}'s face is the first theme's round button");
                    Assert.AreEqual(Image.Type.Simple, button.image.type, $"{view.name}'s face is drawn whole");
                    Assert.AreEqual(button.image.sprite.rect.size, slot, $"{view.name} is as large as its sprite, so it draws at its painted size");
                    Assert.IsNull(button.spriteState.pressedSprite, $"{view.name} has no pressed sprite; the press scales it");
                    Assert.IsNull(button.spriteState.disabledSprite, $"{view.name} has no disabled sprite; its icon fades");
                    Assert.IsNotNull(themeSprite, $"{view.name}'s face takes each screen's theme");
                    AssertThemeSprite(themeSprite, ThemeSurface.JokerButton, button.image, view.name);
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_LockIsSmallAtTheFacesTopRightWhereTheBadgeStandsSavedHidden()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var button = Reference<Button>(serialized, "button").transform;
                    var icon = Reference<Image>(serialized, "icon").rectTransform;
                    var lockIcon = Reference<GameObject>(serialized, "lockIcon");
                    var lockRect = (RectTransform)lockIcon.transform;
                    var badge = (RectTransform)Reference<GameObject>(serialized, "countBadge").transform;

                    Assert.AreEqual(button, lockRect.parent, $"{view.name}'s lock is on the button, not on the icon it would cover");
                    Assert.AreEqual(LockSpritePath, AssetDatabase.GetAssetPath(lockIcon.GetComponent<Image>().sprite), $"{view.name}'s lock");
                    Assert.IsFalse(lockIcon.activeSelf, $"{view.name}'s lock is saved hidden");
                    Assert.AreEqual(badge.anchoredPosition, lockRect.anchoredPosition, $"{view.name}'s lock takes the badge's place");
                    Assert.That(lockRect.sizeDelta.x, Is.LessThan(icon.sizeDelta.x * SmallLockMaxShareOfIcon), $"{view.name}'s lock leaves the icon readable");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_CountBadgeIsAnInkDiscOnTheFacesRimAtTheTopRight()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var button = Reference<Button>(serialized, "button").transform;
                    var badge = (RectTransform)Reference<GameObject>(serialized, "countBadge").transform;
                    var label = Label(serialized, "countLabel");
                    var image = badge.GetComponent<Image>();
                    var tint = badge.GetComponent<UiTint>();
                    var fromFace = badge.anchoredPosition - FaceCentre;

                    Assert.AreEqual(button, badge.parent, $"{view.name}'s badge is on the button, so it presses and pulses with it");
                    Assert.IsNotNull(image, $"{view.name}'s badge has an Image");
                    Assert.AreEqual(themes.CircleShape, image.sprite, $"{view.name}'s badge is the disc");
                    Assert.IsNotNull(tint, $"{view.name}'s badge is tinted");
                    Assert.AreEqual(UiColorRole.Ink, RoleOf(tint), $"{view.name}'s badge is the theme's ink");
                    Assert.That(fromFace.x, Is.GreaterThan(0f), $"{view.name}'s badge is at the right");
                    Assert.AreEqual(fromFace.x, fromFace.y, Tolerance, $"{view.name}'s badge is at the top right, at 45 degrees");
                    Assert.AreEqual(UiArtRecipe.JokerButtonPixels / 2f, fromFace.magnitude, ShapeTolerance, $"{view.name}'s badge is centred on the face's rim");
                    Assert.AreEqual(badge, label.transform.parent, $"{view.name}'s count is on the badge");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_RingIsTheSelectedDiscCentredOnTheFaceAndLargerSavedHidden()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var ring = Reference<GameObject>(serialized, "ring");
                    var rect = (RectTransform)ring.transform;
                    var tint = ring.GetComponent<UiTint>();

                    Assert.AreEqual(themes.CircleShape, ring.GetComponent<Image>().sprite, $"{view.name}'s ring is round");
                    Assert.IsNotNull(tint, $"{view.name}'s ring is tinted");
                    Assert.AreEqual(UiColorRole.JokerSelected, RoleOf(tint), $"{view.name}'s ring is the selected colour");
                    Assert.AreEqual(FaceCentre, rect.anchoredPosition, $"{view.name}'s ring is centred on the face");
                    Assert.AreEqual(rect.sizeDelta.x, rect.sizeDelta.y, Tolerance, $"{view.name}'s ring is round");
                    Assert.That(rect.sizeDelta.x, Is.GreaterThan(UiArtRecipe.JokerButtonPixels), $"{view.name}'s ring shows round the face");
                    Assert.IsFalse(ring.activeSelf, $"{view.name}'s ring is saved hidden");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_GlowIsSavedHiddenBehindTheRingAndTheButton()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var glow = Reference<Image>(serialized, "glow").transform;
                    var lift = Reference<RectTransform>(serialized, "lift");
                    var ring = Reference<GameObject>(serialized, "ring").transform;
                    // The button sits in the pulse rect (Module 47), which is
                    // the lift's child the glow is drawn behind.
                    var pulse = Reference<RectTransform>(serialized, "pulse");

                    Assert.AreEqual(lift, glow.parent, $"{view.name}'s glow rises with the button");
                    Assert.IsFalse(glow.gameObject.activeSelf, $"{view.name}'s glow is saved hidden");
                    Assert.That(glow.GetSiblingIndex(), Is.LessThan(ring.GetSiblingIndex()), $"{view.name}'s glow draws behind the ring");
                    Assert.That(glow.GetSiblingIndex(), Is.LessThan(pulse.GetSiblingIndex()), $"{view.name}'s glow draws behind the button");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_GlowIsTheRoundGlowCentredOnTheFaceAndWiderThanIt()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var glow = Reference<Image>(serialized, "glow");
                    var rect = glow.rectTransform;
                    var centre = new Vector2(0.5f, 0.5f);

                    Assert.AreEqual(RoundGlowSpritePath, AssetDatabase.GetAssetPath(glow.sprite), $"{view.name}'s glow is the generated round glow");
                    Assert.AreEqual(Image.Type.Simple, glow.type, $"{view.name}'s glow is drawn whole, not sliced");
                    Assert.IsFalse(glow.raycastTarget, $"{view.name}'s glow, wider than its slot, takes no presses");
                    Assert.AreEqual(config.MarkedGlowColor, glow.color, $"{view.name}'s glow is the UI Config's colour");
                    Assert.AreEqual(centre, rect.anchorMin, $"{view.name}'s glow is anchored at the centre");
                    Assert.AreEqual(centre, rect.anchorMax, $"{view.name}'s glow is anchored at the centre");
                    Assert.AreEqual(centre, rect.pivot, $"{view.name}'s glow is pivoted at its centre");
                    Assert.AreEqual(FaceCentre, rect.anchoredPosition, $"{view.name}'s glow is centred on the face");
                    Assert.AreEqual(rect.sizeDelta.x, rect.sizeDelta.y, Tolerance, $"{view.name}'s glow is round");
                    Assert.That(rect.sizeDelta.x, Is.GreaterThan(UiArtRecipe.JokerButtonPixels), $"{view.name}'s glow reaches past the face");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_IconIsCentredOnTheFaceAboveTheLipAndInsideIt()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var button = Reference<Button>(serialized, "button");
                    var icon = Reference<Image>(serialized, "icon").rectTransform;
                    var centre = new Vector2(0.5f, 0.5f);

                    Assert.AreEqual(button.transform, icon.parent, $"{view.name}'s icon is on the face");
                    Assert.AreEqual(centre, icon.anchorMin, $"{view.name}'s icon is anchored at the centre");
                    Assert.AreEqual(centre, icon.anchorMax, $"{view.name}'s icon is anchored at the centre");
                    Assert.AreEqual(FaceCentre, icon.anchoredPosition, $"{view.name}'s icon is centred on the face, above the lip");
                    Assert.AreEqual(icon.sizeDelta.x, icon.sizeDelta.y, $"{view.name}'s icon is square");
                    Assert.That(
                        icon.sizeDelta.x * Mathf.Sqrt(2f), Is.LessThanOrEqualTo(UiArtRecipe.JokerButtonPixels),
                        $"{view.name}'s icon's corners stay inside the round face");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_CaptionIsAnInkPillOverTheButtonsFootInTheLiftSavedHidden()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var lift = Reference<RectTransform>(serialized, "lift");
                    var pulse = Reference<RectTransform>(serialized, "pulse");
                    var caption = (RectTransform)Reference<GameObject>(serialized, "caption").transform;
                    var label = Label(serialized, "captionLabel");
                    var coin = (RectTransform)Reference<GameObject>(serialized, "coin").transform;
                    var image = caption.GetComponent<Image>();
                    var tint = caption.GetComponent<UiTint>();
                    var slotHalf = ((RectTransform)view.transform).sizeDelta.y / 2f;
                    var lipFoot = -slotHalf + UiArtRecipe.ShadowPadPixels;
                    var captionTop = caption.anchoredPosition.y + caption.sizeDelta.y / 2f;

                    Assert.AreEqual(lift, caption.parent, $"{view.name}'s caption rises with the button but does not pulse with it");
                    Assert.That(caption.GetSiblingIndex(), Is.GreaterThan(pulse.GetSiblingIndex()), $"{view.name}'s caption draws over the button's foot");
                    Assert.IsFalse(caption.gameObject.activeSelf, $"{view.name}'s caption is saved hidden, for a price or a lock");
                    Assert.AreEqual(0f, caption.anchoredPosition.x, Tolerance, $"{view.name}'s caption is centred under the button");
                    Assert.AreEqual(JokerCaptionHeight, caption.sizeDelta.y, Tolerance, $"{view.name}'s caption is about 48 high");
                    Assert.That(caption.sizeDelta.x, Is.GreaterThanOrEqualTo(caption.sizeDelta.y), $"{view.name}'s caption is never narrower than it is high");
                    Assert.That(captionTop, Is.GreaterThan(lipFoot), $"{view.name}'s caption overlaps the button's foot");
                    Assert.That(captionTop, Is.LessThan(lipFoot + caption.sizeDelta.y / 2f), $"{view.name}'s caption overlaps the foot by less than half its height");
                    Assert.AreEqual(themes.RoundedShape, image.sprite, $"{view.name}'s caption is the rounded shape");
                    Assert.AreEqual(Image.Type.Sliced, image.type, $"{view.name}'s caption is sliced");
                    Assert.AreEqual(
                        caption.sizeDelta.y / 2f, image.sprite.border.x / image.pixelsPerUnitMultiplier, Tolerance,
                        $"{view.name}'s caption has half-height ends");
                    Assert.IsNotNull(tint, $"{view.name}'s caption is tinted");
                    Assert.AreEqual(UiColorRole.Ink, RoleOf(tint), $"{view.name}'s caption is the theme's ink");
                    Assert.AreEqual(caption, label.transform.parent, $"{view.name}'s caption holds its text");
                    Assert.AreEqual(caption, coin.parent, $"{view.name}'s coin is on the caption");
                    Assert.IsFalse(coin.gameObject.activeSelf, $"{view.name}'s coin is saved hidden, for a price");
                    AssertPillGroup(caption, coin, label, true, false, view.name);
                }
            }
        }

        [Test]
        public void Build_JokerBar_ButtonsAreTheSpecsPitchApartInTheCentre()
        {
            var bar = LoadBuilt(JokerBarName).GetComponent<JokerBarView>();
            Assert.IsNotNull(bar, nameof(JokerBarView));

            using (var serialized = new SerializedObject(bar))
            {
                var clock = (RectTransform)Reference<JokerBarButton>(serialized, "clock").transform;
                var rocket = (RectTransform)Reference<JokerBarButton>(serialized, "rocket").transform;
                var broom = (RectTransform)Reference<JokerBarButton>(serialized, "broom").transform;

                Assert.AreEqual(JokerPitch, rocket.anchoredPosition.x - clock.anchoredPosition.x, Tolerance, "296 apart");
                Assert.AreEqual(JokerPitch, broom.anchoredPosition.x - rocket.anchoredPosition.x, Tolerance, "evenly spaced");
                Assert.AreEqual(0f, rocket.anchoredPosition.x, Tolerance, "grouped in the centre");
            }
        }

        [Test]
        public void Build_JokerBar_RaisedButtonsAndCaptionsStayInsideTheRowClearOfItsFoot()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            var fit = LoadBuilt(JokerBarName).GetComponentInChildren<BandFit>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");
            Assert.IsNotNull(fit, nameof(BandFit));
            Vector2 design;
            using (var serialized = new SerializedObject(fit))
            {
                design = serialized.FindProperty("designSize").vector2Value;
            }

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var slot = (RectTransform)view.transform;
                    var caption = (RectTransform)Reference<GameObject>(serialized, "caption").transform;
                    var raise = serialized.FindProperty("selectedRaise").floatValue;
                    var half = slot.sizeDelta.y / 2f;

                    // The round glow is left out: its soft rim may reach past
                    // the row's top while it pulses (the UI polish pass). The
                    // shadow pad above the face is clear, so the face's top is
                    // measured.
                    var raisedFaceTop = slot.anchoredPosition.y + half - UiArtRecipe.ShadowPadPixels + raise;
                    var captionCentreY = slot.anchoredPosition.y + caption.anchoredPosition.y;
                    var captionFoot = captionCentreY - caption.sizeDelta.y / 2f;
                    var captionLeft = slot.anchoredPosition.x + caption.anchoredPosition.x - caption.sizeDelta.x / 2f;
                    var captionRight = slot.anchoredPosition.x + caption.anchoredPosition.x + caption.sizeDelta.x / 2f;

                    Assert.That(raisedFaceTop, Is.LessThanOrEqualTo(design.y / 2f), $"{view.name}'s raised face stays in the row");
                    Assert.That(captionFoot, Is.GreaterThan(-design.y / 2f), $"{view.name}'s caption stands off the row's foot");
                    Assert.That(captionLeft, Is.GreaterThanOrEqualTo(-design.x / 2f), $"{view.name}'s caption stays in the row");
                    Assert.That(captionRight, Is.LessThanOrEqualTo(design.x / 2f), $"{view.name}'s caption stays in the row");
                }
            }
        }

        [Test]
        public void Build_JokerBar_RowIs278HighAndDrawsAtScaleOneInTheBottomBand()
        {
            var runtime = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(RuntimeConfigPath);
            Assert.IsNotNull(runtime, RuntimeConfigPath);
            var design = JokerRowDesign();
            var band = new Vector2(OutputReferenceWidth, runtime.BottomBandScreenFraction * ReferenceHeight);

            var scale = ScreenBands.ContentScale(band, design);

            Assert.AreEqual(JokerRowHeight, design.y, Tolerance, "the row is designed to the band");
            Assert.AreEqual(1f, scale, Tolerance, "it draws at scale 1 at the reference");
        }

        [Test]
        public void Build_JokerBarButtons_FacesAre176AcrossWithAnElevenLipBelow()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                var slot = ((RectTransform)view.transform).sizeDelta;

                Assert.AreEqual(JokerFaceDiameter, slot.x - 2f * UiArtRecipe.ShadowPadPixels, Tolerance, $"{view.name}'s face is 176 across");
                Assert.AreEqual(
                    JokerFaceDiameter + JokerLip, slot.y - 2f * UiArtRecipe.ShadowPadPixels, Tolerance,
                    $"{view.name}'s 11 lip is below the face");
            }
        }

        [Test]
        public void Build_JokerBarButtons_SelectedRingTopsAt36BelowLevelFoursTrayLip()
        {
            var design = JokerRowDesign();
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var slot = (RectTransform)view.transform;
                    var raise = serialized.FindProperty("selectedRaise").floatValue;
                    var ring = (RectTransform)Reference<GameObject>(serialized, "ring").transform;
                    var slotCentreBelowRowTop = design.y / 2f - slot.anchoredPosition.y;
                    var selectedRingTop = slotCentreBelowRowTop - ring.anchoredPosition.y - ring.sizeDelta.y / 2f - raise;

                    Assert.AreEqual(JokerSelectedRaise, raise, Tolerance, $"{view.name} rises 4 when selected");
                    Assert.AreEqual(JokerSelectedRingTopBelowRowTop, selectedRingTop, Tolerance, $"{view.name}'s selected ring's top stands 36 below the row's top");
                    Assert.That(selectedRingTop, Is.GreaterThan(LevelFourTrayLipBelowRowTop), $"{view.name}'s selected ring stays below level 4's tray lip");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_CaptionsSpan217To265WithTheirTextAt34()
        {
            var design = JokerRowDesign();
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var slot = (RectTransform)view.transform;
                    var caption = (RectTransform)Reference<GameObject>(serialized, "caption").transform;
                    var label = Label(serialized, "captionLabel");
                    var captionCentreBelowRowTop = design.y / 2f - slot.anchoredPosition.y - caption.anchoredPosition.y;

                    Assert.AreEqual(JokerCaptionTop, captionCentreBelowRowTop - caption.sizeDelta.y / 2f, Tolerance, $"{view.name}'s caption's top");
                    Assert.AreEqual(JokerCaptionBottom, captionCentreBelowRowTop + caption.sizeDelta.y / 2f, Tolerance, $"{view.name}'s caption's foot");
                    Assert.AreEqual(JokerCaptionFontSize, label.fontSize, Tolerance, $"{view.name}'s caption text");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_FaceTopsStandAt1694AndClearOfLevelFoursTrayLipAtRestAndRaised()
        {
            var runtime = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(RuntimeConfigPath);
            Assert.IsNotNull(runtime, RuntimeConfigPath);
            var design = JokerRowDesign();
            var band = runtime.BottomBandScreenFraction * ReferenceHeight;
            var rowTop = ReferenceHeight - band + (band - design.y) / 2f;
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var slot = (RectTransform)view.transform;
                    var raise = serialized.FindProperty("selectedRaise").floatValue;
                    var ring = (RectTransform)Reference<GameObject>(serialized, "ring").transform;
                    var badge = (RectTransform)Reference<GameObject>(serialized, "countBadge").transform;
                    var slotTopBelowRowTop = design.y / 2f - (slot.anchoredPosition.y + slot.sizeDelta.y / 2f);
                    var faceTop = rowTop + slotTopBelowRowTop + UiArtRecipe.ShadowPadPixels;
                    var slotCentre = rowTop + design.y / 2f - slot.anchoredPosition.y;
                    var ringTop = slotCentre - ring.anchoredPosition.y - ring.sizeDelta.y / 2f;
                    var badgeTop = slotCentre - badge.anchoredPosition.y - badge.sizeDelta.y / 2f;

                    Assert.AreEqual(JokerFaceTopFromScreenTop, faceTop, JokerFaceTopTolerance, $"{view.name}'s face's top stands at about 1,694");
                    Assert.That(faceTop, Is.GreaterThan(LevelFourTrayLipFromScreenTop), $"{view.name}'s face is clear of level 4's tray lip at rest");
                    Assert.That(faceTop - raise, Is.GreaterThan(LevelFourTrayLipFromScreenTop), $"{view.name}'s raised face is clear of the lip");
                    Assert.That(ringTop - raise, Is.GreaterThan(LevelFourTrayLipFromScreenTop), $"{view.name}'s raised ring is clear of the lip");
                    Assert.That(badgeTop - raise, Is.GreaterThan(LevelFourTrayLipFromScreenTop), $"{view.name}'s raised badge is clear of the lip");
                }
            }
        }

        [Test]
        public void Build_JokerBarButtons_IconBadgeLockRingAndGlowKeepTheirShareOfTheFace()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var icon = Reference<Image>(serialized, "icon").rectTransform.sizeDelta.x;
                    var badge = ((RectTransform)Reference<GameObject>(serialized, "countBadge").transform).sizeDelta.x;
                    var lockSize = ((RectTransform)Reference<GameObject>(serialized, "lockIcon").transform).sizeDelta.x;
                    var ring = ((RectTransform)Reference<GameObject>(serialized, "ring").transform).sizeDelta.x;
                    var glow = Reference<Image>(serialized, "glow").rectTransform.sizeDelta.x;

                    Assert.That(icon / JokerFaceDiameter, Is.InRange(JokerIconShare - ShareTolerance, JokerIconMaxShare), $"{view.name}'s icon");
                    Assert.AreEqual(JokerBadgeShare, badge / JokerFaceDiameter, ShareTolerance, $"{view.name}'s badge");
                    Assert.AreEqual(JokerLockShare, lockSize / JokerFaceDiameter, ShareTolerance, $"{view.name}'s padlock");
                    Assert.AreEqual(JokerRingOutset, (ring - JokerFaceDiameter) / 2f, Tolerance, $"{view.name}'s ring stands 12 out");
                    Assert.AreEqual(JokerGlowShare, glow / JokerFaceDiameter, ShareTolerance, $"{view.name}'s glow scales with the face");
                }
            }
        }

        [Test]
        public void Build_FrontEnd_PaintingEnvelopesTheScreenBehindEverything()
        {
            var frontEnd = LoadBuilt(FrontEndName).GetComponent<FrontEnd>();
            var painting = frontEnd.transform.Find("Background/Painting");
            Assert.IsNotNull(painting, "Background/Painting");
            var image = painting.GetComponent<Image>();
            var fit = painting.GetComponent<AspectRatioFitter>();

            using (var serialized = new SerializedObject(frontEnd))
            {
                Assert.AreEqual(image, Reference<Image>(serialized, "painting"));
                Assert.AreEqual(fit, Reference<AspectRatioFitter>(serialized, "paintingFit"));
            }

            Assert.AreEqual(0, painting.parent.GetSiblingIndex(), "the Background, and so the painting, draws first");
            Assert.AreEqual(FirstTheme().Painting, image.sprite, "the first theme's painting, as a new save shows");
            Assert.IsFalse(image.raycastTarget);
            Assert.AreEqual(AspectRatioFitter.AspectMode.EnvelopeParent, fit.aspectMode, "covers the screen, cropped, never stretched");
            Assert.AreEqual(image.sprite.rect.width / image.sprite.rect.height, fit.aspectRatio, Tolerance, "at the painting's own ratio");
        }

        [Test]
        public void Build_LevelHud_TextsAndColoursComeFromTheConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));

            using (var serialized = new SerializedObject(hud))
            {
                var timer = Label(serialized, "timerLabel");
                var bonus = Label(serialized, "timeBonusLabel");
                var level = Label(serialized, "levelLabel");

                Assert.AreEqual(config.TimerColor, timer.color);
                Assert.AreEqual(config.TimeBonusColor, bonus.color);
                StringAssert.StartsWith(config.LevelLabelFormat.Split('{')[0], level.text, "the level label's own words");
            }
        }

        [Test]
        public void Build_LevelHud_TimeBonusIsOutlinedTextInItsOwnColour()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));

            using (var serialized = new SerializedObject(hud))
            {
                var bonus = Label(serialized, "timeBonusLabel");

                Assert.AreEqual(OutlinedTextMaterialPath, AssetDatabase.GetAssetPath(bonus.fontSharedMaterial), "outlined like the level label, to read on the sky");
                Assert.AreEqual(config.TimeBonusColor, bonus.color, "in the time bonus colour");
            }
        }

        [Test]
        public void Build_LevelHud_ButtonFacesStartAt52FromTheRowsTop()
        {
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));

            using (var serialized = new SerializedObject(hud))
            {
                foreach (var field in new[] { "menuButton", "restartButton" })
                {
                    var button = (RectTransform)Reference<Button>(serialized, field).transform;

                    Assert.AreEqual(HudFaceTop, ExtentBelowTop(button).top + UiArtRecipe.ShadowPadPixels, Tolerance, $"{field}'s face starts at 52");
                }
            }
        }

        [Test]
        public void Build_LevelHud_GlyphsAre55PercentOfTheFaceWithoutItsLipAndCentredOnIt()
        {
            var faceHeight = UiArtRecipe.IconButtonPixels - UiArtRecipe.IconButtonLipPixels;
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));

            using (var serialized = new SerializedObject(hud))
            {
                foreach (var field in new[] { "menuButton", "restartButton" })
                {
                    var button = (RectTransform)Reference<Button>(serialized, field).transform;
                    var icon = (RectTransform)button.Find("Icon");
                    var sprite = icon.GetComponent<Image>().sprite;
                    var bounds = GlyphBounds.Of(sprite);
                    var shapeCentre = icon.anchoredPosition
                                      + new Vector2((bounds.center.x - 0.5f) * icon.sizeDelta.x, (bounds.center.y - 0.5f) * icon.sizeDelta.y);
                    var faceCentreY = button.sizeDelta.y / 2f - UiArtRecipe.ShadowPadPixels - faceHeight / 2f;

                    Assert.AreEqual(new Vector2(0.5f, 0.5f), icon.anchorMin, $"{field}'s glyph is placed from the button's centre");
                    Assert.AreEqual(new Vector2(0.5f, 0.5f), icon.anchorMax, $"{field}'s glyph is placed from the button's centre");
                    Assert.AreEqual(
                        HudGlyphShare * faceHeight, bounds.height * icon.sizeDelta.y, GlyphMeasureTolerance,
                        $"{field}'s glyph is 55 percent of the face's height without its lip");
                    Assert.AreEqual(
                        sprite.rect.width / sprite.rect.height, icon.sizeDelta.x / icon.sizeDelta.y, Tolerance,
                        $"{field}'s glyph keeps its sprite's aspect");
                    Assert.AreEqual(0f, shapeCentre.x, GlyphMeasureTolerance, $"{field}'s glyph is centred across the face");
                    Assert.AreEqual(faceCentreY, shapeCentre.y, GlyphMeasureTolerance, $"{field}'s glyph is centred on the face without its lip");
                }
            }
        }

        [Test]
        public void Build_LevelHud_MenuAndRestartWearTheThemesIconButtonWithHomeAndTheRoundArrow()
        {
            var theme = FirstTheme();
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));

            using (var serialized = new SerializedObject(hud))
            {
                var menu = Reference<Button>(serialized, "menuButton");
                var restart = Reference<Button>(serialized, "restartButton");

                foreach (var button in new[] { menu, restart })
                {
                    Assert.AreEqual(HandMadePath("Button Round"), SourcePath(button), button.name);
                    Assert.AreEqual(theme.IconButton, button.image.sprite, $"{button.name} is the first theme's icon button");
                    Assert.AreEqual(Image.Type.Simple, button.image.type, $"{button.name} is drawn whole");
                    Assert.AreEqual(
                        button.image.sprite.rect.size, ((RectTransform)button.transform).sizeDelta,
                        $"{button.name} is as large as its sprite, so it draws at its painted size");
                    Assert.IsNull(button.spriteState.pressedSprite, $"{button.name} has no pressed sprite; the press scales it");
                    AssertThemeSprite(button.image.GetComponent<UiThemeSprite>(), ThemeSurface.IconButton, button.image, button.name);
                }

                Assert.AreEqual(HomeSpritePath, AssetDatabase.GetAssetPath(menu.transform.Find("Icon").GetComponent<Image>().sprite));
                Assert.AreEqual(RestartSpritePath, AssetDatabase.GetAssetPath(restart.transform.Find("Icon").GetComponent<Image>().sprite));
            }
        }

        [Test]
        public void Build_LevelHudAndJokerBar_UseNoSpriteTheRedesignReplaced()
        {
            var used = new[] { LevelHudName, JokerBarName }
                .SelectMany(name => LoadBuilt(name).GetComponentsInChildren<Image>(true))
                .Where(image => image.sprite != null)
                .Select(image => $"{image.name}: {AssetDatabase.GetAssetPath(image.sprite)}")
                .ToList();

            var replaced = used.Where(entry => ReplacedLevelSprites.Any(entry.EndsWith)).ToList();

            Assert.That(used.Count, Is.GreaterThan(0), "the HUD and the bar draw images");
            CollectionAssert.IsEmpty(replaced, "the level's interface draws only the theme's shapes and the kept art");
        }

        [Test]
        public void Build_FrontEndPagesAndBars_UseNeitherTheDarkPillNorTheRibbon()
        {
            var pages = new[]
            {
                TopBarName, TabBarName, HomePageName, StorePageName, LeaderboardPageName, StreakBarName, StreakMarkerName,
                GoldPackCardName, LeaderboardRowName, GoldPacksOverlayName
            };
            var used = pages
                .SelectMany(name => LoadBuilt(name).GetComponentsInChildren<Image>(true))
                .Where(image => image.sprite != null)
                .Select(image => $"{image.name}: {AssetDatabase.GetAssetPath(image.sprite)}")
                .ToList();

            var replaced = used.Where(entry => PageReplacedSprites.Any(entry.EndsWith)).ToList();

            Assert.That(used.Count, Is.GreaterThan(0), "the pages and bars draw images");
            CollectionAssert.IsEmpty(replaced, "Module 50's second pass replaced the pill and the ribbon on the pages");
        }

        [Test]
        public void Build_LevelHud_ShowsNoLivesAndNoRibbon()
        {
            ForEachLoaded(LevelHudName, contents =>
            {
                var names = contents.GetComponentsInChildren<RectTransform>(true).Select(rect => rect.name).ToList();

                CollectionAssert.DoesNotContain(names, "Lives Pill", "lives are not shown in a level");
                CollectionAssert.DoesNotContain(names, "Ribbon", "the level label is plain text");
            });
        }

        [Test]
        public void Build_LevelHud_TimerAndGoldPillsAreTheRoundedShapeInTheThemesDeepWithHalfHeightEnds()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);

            ForEachLoaded(LevelHudName, contents =>
            {
                foreach (var name in new[] { "Timer", "Gold Pill" })
                {
                    var pill = Named(contents, name);
                    var image = pill.GetComponent<Image>();
                    var tint = pill.GetComponent<UiTint>();
                    var drawnCorner = image.sprite.border.x / image.pixelsPerUnitMultiplier;

                    Assert.AreEqual(themes.RoundedShape, image.sprite, $"{name} is the rounded shape");
                    Assert.AreEqual(Image.Type.Sliced, image.type, $"{name} is 9-sliced");
                    Assert.IsNotNull(tint, $"{name} is tinted");
                    Assert.AreEqual(UiColorRole.Deep, RoleOf(tint), $"{name} is the theme's deep");
                    Assert.AreEqual(pill.sizeDelta.y / 2f, drawnCorner, ShapeTolerance, $"{name}'s ends are half its height round");
                }
            });
        }

        [Test]
        public void Build_LevelHud_PillsAreTheSpecsSizes()
        {
            ForEachLoaded(LevelHudName, contents =>
            {
                Assert.AreEqual(new Vector2(TimerPillWidth, TimerPillHeight), Named(contents, "Timer").sizeDelta, "the timer pill");
                Assert.AreEqual(new Vector2(GoldPillWidth, GoldPillHeight), Named(contents, "Gold Pill").sizeDelta, "the gold pill");
            });
        }

        [Test]
        public void Build_LevelHud_LevelLabelIsOutlinedTextAboveTheTimer()
        {
            ForEachLoaded(LevelHudName, contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<LevelHud>()))
                {
                    var label = Label(serialized, "levelLabel");
                    var level = (RectTransform)label.transform;
                    var timer = Named(contents, "Timer");

                    Assert.AreEqual(OutlinedTextMaterialPath, AssetDatabase.GetAssetPath(label.fontSharedMaterial), "outlined, to read on the sky");
                    Assert.IsNull(level.GetComponent<Image>(), "no ribbon or pill behind it");
                    Assert.That(ExtentBelowTop(level).bottom, Is.LessThanOrEqualTo(ExtentBelowTop(timer).top), "above the timer");
                }
            });
        }

        [Test]
        public void Build_LevelUi_OverlaysAreTheBuiltPrefabs()
        {
            var levelUi = LoadBuilt(LevelUiName);

            foreach (var (type, prefabName) in LevelOverlays)
            {
                var overlay = levelUi.GetComponentInChildren(type, true);
                Assert.IsNotNull(overlay, type.Name);
                Assert.AreEqual($"{folder}/{prefabName}.prefab", SourcePath(overlay), $"{type.Name} is the built {prefabName}");
            }
        }

        [Test]
        public void Build_LevelUi_StartsHiddenWithNoOverlay()
        {
            var root = LoadBuilt(LevelUiName).transform;

            var overlays = root.Find("Overlays");

            Assert.IsFalse(root.gameObject.activeSelf, "the root is saved closed");
            Assert.IsNotNull(overlays, "Overlays sits directly under the root");
            foreach (var (type, _) in LevelOverlays)
            {
                var overlay = root.GetComponentInChildren(type, true);
                Assert.AreEqual(overlays, overlay.transform.parent, $"{type.Name} is under Overlays");
                Assert.IsFalse(overlay.gameObject.activeSelf, $"{type.Name} starts closed");
            }

            Assert.IsTrue(root.GetComponentInChildren<LevelHud>(true).gameObject.activeSelf, "the HUD shows with the level");
            Assert.IsTrue(root.GetComponentInChildren<JokerBarView>(true).gameObject.activeSelf, "the bar shows with the level");
        }

        [Test]
        public void Build_ResultOverlay_ButtonsAreTheThemesPrefabsAndMenuIsTheSmallHomeButton()
        {
            var overlay = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();
            Assert.IsNotNull(overlay, nameof(ResultOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var next = Reference<Button>(serialized, "nextButton");
                var winRestart = Reference<Button>(serialized, "winRestartButton");
                var lossRestart = Reference<Button>(serialized, "lossRestartButton");
                var menu = Reference<Button>(serialized, "menuButton");
                var glyph = menu.transform.Find("Icon");

                Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(next), "Next is green");
                Assert.AreEqual(HandMadePath("Button Secondary"), SourcePath(winRestart), "Restart after a free-play win is the theme's");
                Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(lossRestart), "Restart after a loss is green");
                Assert.AreEqual(HandMadePath("Button Secondary"), SourcePath(menu), "Menu is the small secondary button");
                Assert.IsNotNull(glyph, "Menu's home glyph");
                Assert.AreEqual(HomeSpritePath, AssetDatabase.GetAssetPath(glyph.GetComponent<Image>().sprite));
                Assert.AreEqual(new Vector2(HomeButtonWidth, PopupButtonHeight), ((RectTransform)menu.transform).sizeDelta);
                Assert.AreEqual(new Vector2(ButtonBesideHomeWidth, PopupButtonHeight), ((RectTransform)next.transform).sizeDelta);
                Assert.AreEqual(ButtonBesideHomeWidth + PopupButtonGap + HomeButtonWidth, PopupPanelWidth, Tolerance, "Next and Menu span the panel");
            }
        }

        [Test]
        public void Build_ResultOverlay_WideHomeIsAGreenButtonAsWideAsThePanelSavedHidden()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var overlay = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();

            using (var serialized = new SerializedObject(overlay))
            {
                var home = Reference<Button>(serialized, "homeButton");
                var label = Label(serialized, "homeLabel");
                var next = Reference<Button>(serialized, "nextButton");

                Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(home), "a main button");
                Assert.AreEqual(new Vector2(PopupPanelWidth, PopupButtonHeight), ((RectTransform)home.transform).sizeDelta, "as wide as the panel");
                Assert.AreEqual(config.ResultHomeLabel, label.text);
                Assert.AreEqual("Home", config.ResultHomeLabel);
                Assert.AreEqual(PopupButtonLabelFontSize, label.fontSize, Tolerance);
                Assert.AreEqual(next.transform.parent, home.transform.parent, "in the first row");
                Assert.IsFalse(home.gameObject.activeSelf, "saved hidden: it shows only alone");
            }
        }

        [Test]
        public void Build_LivesOverlay_RefillDisabledIsTheGreyMainButtonBakedForItsHeight()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var buttons = LoadBuilt("Lives Overlay").GetComponentsInChildren<Button>(true)
                .Where(button => SourcePath(button) == HandMadePath("Button Primary"))
                .ToList();
            Assert.That(buttons, Is.Not.Empty, "the Lives overlay's green buttons");

            foreach (var button in buttons)
            {
                // The height its green face was baked for, so the grey one matches it.
                var face = themes.MainButtons.Single(sized => sized.Sprite == button.image.sprite);

                Assert.AreEqual(themes.DisabledMainButtonOf(face.Height), button.spriteState.disabledSprite, $"{button.name} when lives are full");
            }
        }

        [Test]
        public void Build_PopupButtons_LabelsAre72AndTheRedButtonsAre58()
        {
            foreach (var name in new[] { ResultOverlayName, ConfirmOverlayName, "Lives Overlay", "Not Enough Gold Overlay", MessageOverlayName })
            {
                var root = LoadBuilt(name);
                var buttons = root.GetComponentsInChildren<Button>(true)
                    .Where(button => SourcePath(button) == HandMadePath("Button Primary") || SourcePath(button) == HandMadePath("Button Secondary"))
                    .ToList();
                Assert.That(buttons, Is.Not.Empty, $"{name} has popup buttons");
                foreach (var button in buttons)
                {
                    var label = button.GetComponentInChildren<TMP_Text>(true);
                    var isRed = name == ConfirmOverlayName && button.name == ConfirmActionName;
                    Assert.AreEqual(isRed ? RedButtonLabelFontSize : PopupButtonLabelFontSize, label.fontSize, Tolerance, $"{name}'s {button.name}");
                }
            }
        }

        [Test]
        public void Build_ConfirmOverlay_KeepPlayingIsGreenFirstAndTheActionIsTheRedButtonUnderIt()
        {
            var overlay = LoadBuilt(ConfirmOverlayName).GetComponent<ConfirmOverlay>();
            Assert.IsNotNull(overlay, nameof(ConfirmOverlay));
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);

            using (var serialized = new SerializedObject(overlay))
            {
                var action = Reference<Button>(serialized, "loseLifeButton");
                var keep = Reference<Button>(serialized, "keepPlayingButton");
                var actionRect = (RectTransform)action.transform;
                var keepRect = (RectTransform)keep.transform;

                Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(action));
                Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(keep));
                Assert.AreEqual(themes.RedButton, action.image.sprite, "the action's face is the Theme Config's red button");
                Assert.IsNull(action.spriteState.pressedSprite, "no pressed look: the press scales it");
                Assert.AreEqual(themes.MainButtonOf(Mathf.RoundToInt(PopupButtonHeight)), keep.image.sprite, "Keep playing is green");
                Assert.AreEqual(new Vector2(PopupPanelWidth, PopupButtonHeight), keepRect.sizeDelta, "Keep playing as wide as the panel");
                Assert.AreEqual(new Vector2(PopupPanelWidth, PopupRedButtonHeight), actionRect.sizeDelta, "the red button as wide, lower");
                Assert.That(
                    keepRect.parent.GetSiblingIndex(), Is.LessThan(actionRect.parent.GetSiblingIndex()), "Keep playing first, the action under it");
            }
        }

        [Test]
        public void Build_LevelPanels_TextsComeFromTheConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var result = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();
            var confirm = LoadBuilt(ConfirmOverlayName).GetComponent<ConfirmOverlay>();
            Assert.IsNotNull(result, nameof(ResultOverlay));
            Assert.IsNotNull(confirm, nameof(ConfirmOverlay));

            using (var serialized = new SerializedObject(result))
            {
                Assert.AreEqual(config.LevelCompleteTitle, Label(serialized, "titleLabel").text);
                Assert.AreEqual(config.ClosingMessage, Label(serialized, "messageLabel").text);
                Assert.AreEqual(config.LifeLostLabel, Label(serialized, "lifeLostLabel").text);
                Assert.AreEqual(config.LifeLostLine, Label(serialized, "lifeLostLineLabel").text);
                Assert.AreEqual(config.NextButtonLabel, Label(serialized, "nextLabel").text);
                Assert.AreEqual(config.RestartButtonLabel, Label(serialized, "winRestartLabel").text);
                Assert.AreEqual(config.RestartButtonLabel, Label(serialized, "lossRestartLabel").text);
            }

            using (var serialized = new SerializedObject(confirm))
            {
                Assert.AreEqual(config.LeaveLevelTitle, Label(serialized, "titleLabel").text);
                Assert.AreEqual(config.LeaveLabel, Label(serialized, "loseLifeLabel").text, "written as Leave level");
                Assert.AreEqual(config.KeepPlayingLabel, Label(serialized, "keepPlayingLabel").text);
            }
        }

        [Test]
        public void Build_LevelPanels_HaveNoCloseButton()
        {
            var buttons = LoadBuilt(ResultOverlayName).GetComponentsInChildren<Button>(true)
                .Concat(LoadBuilt(ConfirmOverlayName).GetComponentsInChildren<Button>(true))
                .ToList();

            var closes = buttons.Where(button => SourcePath(button) == HandMadePath("Button Close")).Select(button => button.name).ToList();

            Assert.That(buttons.Count, Is.EqualTo(7), "Next, two Restarts, Menu and the wide Home; Keep playing and the red action");
            CollectionAssert.IsEmpty(closes, "the buttons are the way out");
        }

        [Test]
        public void Build_LevelHud_MenuAndRestartAreSquareButtonsAtButtonRoundsSizeMirroredAtTheSides()
        {
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));
            var roundSize = ((RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(HandMadePath("Button Round")).transform).sizeDelta;

            using (var serialized = new SerializedObject(hud))
            {
                var menu = (RectTransform)Reference<Button>(serialized, "menuButton").transform;
                var restart = (RectTransform)Reference<Button>(serialized, "restartButton").transform;

                Assert.AreEqual(menu.sizeDelta, restart.sizeDelta, "the same size");
                Assert.AreEqual(menu.sizeDelta.x, menu.sizeDelta.y, Tolerance, "square");
                Assert.AreEqual(roundSize, menu.sizeDelta, "Button Round's own size, which is the HUD's");
                Assert.AreEqual(new Vector2(0f, 1f), menu.anchorMin, "Menu at the top left");
                Assert.AreEqual(new Vector2(1f, 1f), restart.anchorMin, "Restart at the top right");
                Assert.AreEqual(-menu.anchoredPosition.x, restart.anchoredPosition.x, Tolerance, "mirrored across the row");
                Assert.AreEqual(menu.anchoredPosition.y, restart.anchoredPosition.y, Tolerance, "at one height");
            }
        }

        [Test]
        public void Build_LevelHud_LabelTimerAndGoldAreCentredOneUnderTheOther()
        {
            ForEachLoaded(LevelHudName, contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<LevelHud>()))
                {
                    var level = (RectTransform)Label(serialized, "levelLabel").transform;
                    var timer = Reference<RectTransform>(serialized, "timer");
                    var gold = Named(contents, "Gold Pill");

                    foreach (var part in new[] { level, timer, gold })
                    {
                        Assert.AreEqual(timer.parent, part.parent, $"{part.name} is in the row");
                        Assert.AreEqual(0f, part.anchoredPosition.x, Tolerance, $"{part.name} is centred");
                    }

                    Assert.That(ExtentBelowTop(level).bottom, Is.LessThanOrEqualTo(ExtentBelowTop(timer).top + Tolerance), "the timer is under the label");
                    Assert.That(ExtentBelowTop(timer).bottom, Is.LessThanOrEqualTo(ExtentBelowTop(gold).top + Tolerance), "the gold is under the timer");
                }
            });
        }

        [Test]
        public void Build_LevelHud_IconsSitInsideTheirPillsCentredWithTheirText()
        {
            var contents = PrefabUtility.LoadPrefabContents($"{folder}/{LevelHudName}.prefab");
            try
            {
                var hud = contents.GetComponent<LevelHud>();
                using (var serialized = new SerializedObject(hud))
                {
                    var cases = new[]
                    {
                        (pill: "Timer", icon: "Hourglass", sprite: HourglassSpritePath, height: HourglassHeight, label: Label(serialized, "timerLabel")),
                        (pill: "Gold Pill", icon: "Coin", sprite: CoinSpritePath, height: HudCoinHeight, label: Label(serialized, "goldLabel"))
                    };

                    foreach (var (pillName, iconName, sprite, height, label) in cases)
                    {
                        var pill = Named(contents, pillName);
                        var icon = Named(contents, iconName);
                        var text = label.rectTransform;
                        var groupLeft = icon.anchoredPosition.x;
                        var groupRight = text.anchoredPosition.x + text.sizeDelta.x;

                        Assert.AreEqual(pill, icon.parent, $"{iconName} is on {pillName}");
                        Assert.AreEqual(pill, text.parent, $"{pillName}'s text is on it");
                        Assert.AreEqual(sprite, AssetDatabase.GetAssetPath(icon.GetComponent<Image>().sprite), iconName);
                        Assert.AreEqual(height, icon.sizeDelta.y, Tolerance, $"{iconName} is {height} high");
                        Assert.That(height, Is.LessThan(pill.sizeDelta.y), $"{iconName} is shorter than {pillName}");
                        Assert.That(groupLeft, Is.GreaterThanOrEqualTo(-pill.sizeDelta.x / 2f), $"{iconName} sits inside {pillName}");
                        Assert.That(groupRight, Is.LessThanOrEqualTo(pill.sizeDelta.x / 2f), $"{pillName}'s text sits inside it");
                        Assert.That(text.anchoredPosition.x, Is.GreaterThanOrEqualTo(groupLeft + icon.sizeDelta.x), $"{pillName}'s text is beside {iconName}");
                        Assert.AreEqual(0f, groupLeft + groupRight, Tolerance, $"{iconName} and the text are centred together on {pillName}");
                        AssertPillGroup(pill, icon, label, false, true, LevelHudName);
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        [Test]
        public void Fit_TimerFromTheNarrowestToTheWidestDigits_HourglassAndTextStayStill()
        {
            var contents = PrefabUtility.LoadPrefabContents($"{folder}/{LevelHudName}.prefab");
            try
            {
                using (var serialized = new SerializedObject(contents.GetComponent<LevelHud>()))
                {
                    var label = Label(serialized, "timerLabel");
                    var group = Named(contents, "Timer").GetComponent<PillGroup>();
                    var hourglass = Named(contents, "Hourglass");
                    var digits = Digits.OrderBy(digit => AdvanceOf(label.font, digit)).ToList();
                    var narrowest = digits.First();
                    var widest = digits.Last();
                    label.text = $"{narrowest}:{narrowest}{narrowest}";
                    group.Fit();
                    var hourglassAt = hourglass.anchoredPosition.x;
                    var textAt = label.rectTransform.anchoredPosition.x;
                    var textWidth = label.rectTransform.sizeDelta.x;

                    label.text = $"{widest}:{widest}{widest}";
                    group.Fit();

                    Assert.That(AdvanceOf(label.font, widest), Is.GreaterThan(AdvanceOf(label.font, narrowest)), "the font's digits differ in width, so the test can fail");
                    Assert.AreEqual(hourglassAt, hourglass.anchoredPosition.x, Tolerance, "the hourglass stays still");
                    Assert.AreEqual(textAt, label.rectTransform.anchoredPosition.x, Tolerance, "the text starts where it did");
                    Assert.AreEqual(textWidth, label.rectTransform.sizeDelta.x, Tolerance, "the text's box keeps its width");
                    Assert.AreEqual(WidthAt(label, label.text, label.fontSize), textWidth, Tolerance, "which is the width of the widest digits");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        [Test]
        public void Build_LevelHud_EveryPartStaysInsideTheRow()
        {
            var contents = PrefabUtility.LoadPrefabContents($"{folder}/{LevelHudName}.prefab");
            try
            {
                var row = (RectTransform)contents.GetComponentInChildren<BandFit>(true).transform;
                var bounds = row.rect;
                var corners = new Vector3[4];
                var outside = new List<string>();

                foreach (var part in row.GetComponentsInChildren<RectTransform>(true).Where(part => part != row))
                {
                    part.GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var local = row.InverseTransformPoint(corner);
                        if (local.x < bounds.xMin - Tolerance || local.x > bounds.xMax + Tolerance
                            || local.y < bounds.yMin - Tolerance || local.y > bounds.yMax + Tolerance)
                        {
                            outside.Add($"{part.name} at {local}");
                            break;
                        }
                    }
                }

                CollectionAssert.IsEmpty(outside, $"parts outside the {bounds.size} row");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        [Test]
        public void Build_LevelHud_RowFitsTheTopBandAtTheReferenceUnscaled()
        {
            var runtimeConfig = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(RuntimeConfigPath);
            Assert.IsNotNull(runtimeConfig, RuntimeConfigPath);
            var fit = LoadBuilt(LevelHudName).GetComponentInChildren<BandFit>(true);
            Assert.IsNotNull(fit, nameof(BandFit));

            Vector2 designSize;
            using (var serialized = new SerializedObject(fit))
            {
                designSize = serialized.FindProperty("designSize").vector2Value;
            }

            Assert.AreEqual(designSize, ((RectTransform)fit.transform).sizeDelta, "the row is laid out at its design size");
            Assert.That(
                designSize.y, Is.LessThanOrEqualTo(runtimeConfig.TopBandScreenFraction * ReferenceHeight),
                "the top band holds the row without scaling it at the reference");
        }

        [Test]
        public void Build_Overlays_ScrimIsTheThemesInkAtTheConfigsAlpha()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var expected = UiTint.ColorFor(UiColorRole.Scrim, config, FirstTheme());
            var wrong = new List<string>();

            foreach (var name in ScrimmedOverlayNames)
            {
                var scrim = LoadBuilt(name).transform.Find("Scrim");
                var image = scrim == null ? null : scrim.GetComponent<Image>();
                var tint = scrim == null ? null : scrim.GetComponent<UiTint>();
                if (image == null || tint == null || RoleOf(tint) != UiColorRole.Scrim || TargetOf(tint) != image
                    || image.color != expected || !image.raycastTarget)
                {
                    wrong.Add(name);
                }
            }

            Assert.AreEqual(config.ScrimAlpha, expected.a, "the dim is the UI Config's alpha");
            CollectionAssert.IsEmpty(wrong, "overlays whose scrim is not the theme's ink at the UI Config's alpha, catching presses");
        }

        [Test]
        public void Build_ResultOverlay_LossArtIsTheHourglassBesideTheHeartOverTheLineSavedHidden()
        {
            var overlay = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();
            Assert.IsNotNull(overlay, nameof(ResultOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var lossArt = Reference<GameObject>(serialized, "lossArt").transform;
                var lifeLost = Reference<GameObject>(serialized, "lifeLost").transform;
                var lifeLostLine = Reference<GameObject>(serialized, "lifeLostLine").transform;
                var trophy = Reference<GameObject>(serialized, "trophy").transform;
                var label = Label(serialized, "lifeLostLabel");
                var line = Label(serialized, "lifeLostLineLabel");
                var heart = lifeLost.GetComponentsInChildren<Image>(true).Single();
                var hourglass = lossArt.GetComponentsInChildren<Image>(true).Single(image => !image.transform.IsChildOf(lifeLost));

                Assert.AreEqual(HourglassSpritePath, AssetDatabase.GetAssetPath(hourglass.sprite));
                Assert.AreEqual(HeartSpritePath, AssetDatabase.GetAssetPath(heart.sprite));
                Assert.AreEqual(LossHourglassHeight, hourglass.GetComponent<LayoutElement>().preferredHeight, Tolerance, "the hourglass 230 high");
                Assert.AreEqual(LossHeartHeight, heart.GetComponent<LayoutElement>().preferredHeight, Tolerance, "the heart 150 high");
                Assert.AreEqual(LossMinusFontSize, label.fontSize, Tolerance, "'-1' at 112");
                Assert.AreEqual(LifeLineFontSize, line.fontSize, Tolerance, "'You lost a life' at 46");
                Assert.IsTrue(label.transform.IsChildOf(lifeLost), "the '-1' is beside the heart");
                Assert.AreEqual(hourglass.transform.parent, lifeLost.parent, "the heart is beside the hourglass, in one row");
                Assert.IsNotNull(hourglass.transform.parent.GetComponent<HorizontalLayoutGroup>(), "the row centres what shows");
                Assert.IsTrue(line.transform.IsChildOf(lifeLostLine), "'You lost a life' is in its own row");
                Assert.That(lossArt.GetSiblingIndex(), Is.LessThan(lifeLostLine.GetSiblingIndex()), "under the hourglass and the heart");
                Assert.AreEqual(TrophySpritePath, AssetDatabase.GetAssetPath(trophy.GetComponentInChildren<Image>(true).sprite));
                Assert.IsFalse(lossArt.gameObject.activeSelf, "saved hidden: the panel is written as a campaign win");
                Assert.IsFalse(lifeLost.gameObject.activeSelf, "saved hidden");
                Assert.IsFalse(lifeLostLine.gameObject.activeSelf, "saved hidden");
                Assert.IsFalse(trophy.gameObject.activeSelf, "saved hidden: a campaign win shows its gold");
            }
        }

        [Test]
        public void Build_ConfirmOverlay_HeartIs170HighAndItsMinusAt120()
        {
            var overlay = LoadBuilt(ConfirmOverlayName);
            var group = overlay.GetComponentsInChildren<Image>(true)
                .Single(image => AssetDatabase.GetAssetPath(image.sprite) == HeartSpritePath);
            var minus = group.transform.parent.GetComponentInChildren<TMP_Text>(true);

            Assert.AreEqual(ConfirmHeartHeight, group.GetComponent<LayoutElement>().preferredHeight, Tolerance);
            Assert.AreEqual(ConfirmMinusFontSize, minus.fontSize, Tolerance);
            Assert.IsNotNull(group.transform.parent.GetComponent<HorizontalLayoutGroup>(), "side by side");
        }

        [Test]
        public void Build_ResultOverlay_GoldAt104AndTheRaysFadeOut330FromTheCoinClippedByThePanel()
        {
            var overlay = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);

            using (var serialized = new SerializedObject(overlay))
            {
                var coin = Reference<RectTransform>(serialized, "goldCoin");
                var gold = Label(serialized, "goldLabel");
                var rays = (RectTransform)coin.parent.Find("Rays");
                var panel = coin.parent.parent;

                Assert.AreEqual(GoldAmountFontSize, gold.fontSize, Tolerance, "'+50' at 104");
                Assert.AreEqual(themes.RaysGlyph, rays.GetComponent<Image>().sprite);
                Assert.AreEqual(new Vector2(2f * RaysRadius, 2f * RaysRadius), rays.sizeDelta, "fading out 330 from the centre");
                Assert.AreEqual(coin.anchoredPosition, rays.anchoredPosition, "centred on the coin");
                Assert.IsNotNull(panel.GetComponent<RectMask2D>(), "the panel clips the rays");
            }
        }

        // ----- Module 47, pass 2: gold flying to its counter --------------

        [Test]
        public void Build_LevelHud_GoldPillHasItsOwnCanvasSortingWithItsParent()
        {
            var hud = LoadBuilt(LevelHudName).GetComponent<LevelHud>();
            Assert.IsNotNull(hud, nameof(LevelHud));

            using (var serialized = new SerializedObject(hud))
            {
                var label = Label(serialized, "goldLabel");
                var canvas = label.GetComponentInParent<Canvas>(true);

                Assert.IsNotNull(canvas, "the gold label sits under a canvas of the pill's own");
                Assert.AreEqual("Gold Pill", canvas.name, "the pill's own canvas, not one further up");
                Assert.IsFalse(SerializedOverrideSorting(canvas), "at rest it sorts with the HUD");
                Assert.IsNull(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "the pill takes no input");
            }
        }

        /// <summary>
        /// The Override Sorting flag <paramref name="canvas"/> was saved with.
        /// A built prefab has no canvas above its own, so each of its canvases
        /// loads as a root canvas, whose <c>overrideSorting</c> getter reads
        /// false whatever was saved; the saved flag is what applies once the
        /// prefab sits under the screen's canvas.
        /// </summary>
        private static bool SerializedOverrideSorting(Canvas canvas)
        {
            using (var serialized = new SerializedObject(canvas))
            {
                return serialized.FindProperty("m_OverrideSorting").boolValue;
            }
        }

        /// <summary>The sorting order <paramref name="canvas"/> was saved with (see <see cref="SerializedOverrideSorting"/>).</summary>
        private static int SerializedSortingOrder(Canvas canvas)
        {
            using (var serialized = new SerializedObject(canvas))
            {
                return serialized.FindProperty("m_SortingOrder").intValue;
            }
        }

        [TestCase(LevelUiName)]
        [TestCase(FrontEndName)]
        public void Build_View_CoinFlightLayerIsLastStretchedOnItsOwnSortingCanvasWithNoRaycaster(string viewName)
        {
            var root = LoadBuilt(viewName);
            var views = root.GetComponentsInChildren<CoinFlightView>(true);
            Assert.AreEqual(1, views.Length, "one coin flight layer");
            var layer = (RectTransform)views[0].transform;
            var canvas = layer.GetComponent<Canvas>();

            Assert.AreEqual(root.transform, layer.parent, "directly under the view's root");
            Assert.AreEqual(root.transform.childCount - 1, layer.GetSiblingIndex(), "last, over every overlay");
            Assert.AreEqual(Vector2.zero, layer.anchorMin, "stretched");
            Assert.AreEqual(Vector2.one, layer.anchorMax, "stretched");
            Assert.IsNotNull(canvas, "a canvas of its own: moving coins rebuild only it");

            // The saved values, not the getters: loaded on its own, this is a
            // root canvas, whose overrideSorting getter always reads false.
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            Assert.IsTrue(SerializedOverrideSorting(canvas), "it sorts above every overlay once under the screen's canvas");
            Assert.AreEqual(config.CoinFlightSortingOffset, SerializedSortingOrder(canvas), "by the UI Config's offset");
            Assert.IsNull(layer.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "the coins take no input");
            Assert.AreEqual(0, layer.childCount, "the coins are made at runtime, once");
        }

        [Test]
        public void Build_ResultOverlay_GoldCoinIsTheGoldRowsCoin()
        {
            var overlay = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();
            Assert.IsNotNull(overlay, nameof(ResultOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var coin = Reference<RectTransform>(serialized, "goldCoin");
                var row = Reference<GameObject>(serialized, "goldRow").transform;

                Assert.AreEqual(row, coin.parent, "in the gold row");
                Assert.AreEqual(CoinSpritePath, AssetDatabase.GetAssetPath(coin.GetComponent<Image>().sprite));
            }
        }

        [Test]
        public void Build_ResultOverlay_SavesTheTwoNextWidthsAndTheRowsMenuMovesBetween()
        {
            var overlay = LoadBuilt(ResultOverlayName).GetComponent<ResultOverlay>();
            Assert.IsNotNull(overlay, nameof(ResultOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var firstRow = Reference<RectTransform>(serialized, "firstRow");
                var secondRow = Reference<RectTransform>(serialized, "secondRow");
                var menu = Reference<Button>(serialized, "menuButton").transform;

                Assert.AreEqual(PopupPanelWidth, serialized.FindProperty("nextWideWidth").floatValue, Tolerance, "Next alone in its row");
                Assert.AreEqual(ButtonBesideHomeWidth, serialized.FindProperty("nextNarrowWidth").floatValue, Tolerance, "Next beside Menu");
                Assert.AreEqual(firstRow, menu.parent, "saved as a campaign win: Menu beside Next");
                Assert.AreEqual(firstRow.parent, secondRow.parent, "both rows under the panel");
                Assert.IsFalse(secondRow.gameObject.activeSelf, "the Restarts' row saved hidden");
            }
        }

        [Test]
        public void Build_ProfileOverlay_NameFieldIsTheThemesDeepWithWhiteText()
        {
            var profile = LoadBuilt(ProfileOverlayName).GetComponent<ProfileOverlay>();
            Assert.IsNotNull(profile, nameof(ProfileOverlay));

            using (var serialized = new SerializedObject(profile))
            {
                var field = Reference<TMP_InputField>(serialized, "nameField");
                var box = (Image)field.targetGraphic;
                var tint = box.GetComponent<UiTint>();

                Assert.IsTrue(WhiteShapePaths().Contains(AssetDatabase.GetAssetPath(box.sprite)), "the white rounded shape");
                Assert.IsNotNull(tint, "tinted by the theme");
                Assert.AreEqual(UiColorRole.Deep, RoleOf(tint), "the theme's deep");
                Assert.AreEqual(FirstTheme().Deep, box.color, "saved in the first theme's deep");
                Assert.AreEqual(Color.white, field.textComponent.color, "white text");
                Assert.IsTrue(field.customCaretColor);
                Assert.AreEqual(Color.white, field.caretColor, "a white caret");
            }
        }

        [Test]
        public void Build_AvatarButton_SelectedMarkIsTheGoldRingOverTheDisc()
        {
            var cell = LoadBuilt(AvatarButtonName).GetComponent<AvatarButton>();
            Assert.IsNotNull(cell, nameof(AvatarButton));

            using (var serialized = new SerializedObject(cell))
            {
                var mark = (RectTransform)Reference<GameObject>(serialized, "selectedMark").transform;
                var icon = Reference<Image>(serialized, "icon");
                var ring = mark.GetComponent<Image>();

                Assert.AreEqual(RingSelectSpritePath, AssetDatabase.GetAssetPath(ring.sprite), "the gold ring");
                Assert.AreEqual(Color.white, ring.color, "drawn in its own colours");
                Assert.IsNull(mark.GetComponent<UiTint>(), "never tinted");
                Assert.IsFalse(ring.raycastTarget, "the disc takes the press");
                Assert.IsFalse(mark.gameObject.activeSelf, "saved hidden");
                Assert.AreEqual(icon.transform.parent, mark.parent);
                Assert.That(mark.GetSiblingIndex(), Is.GreaterThan(icon.transform.GetSiblingIndex()), "drawn over the disc");
                Assert.That(mark.offsetMin.x, Is.LessThan(0f), "around the disc, outside the cell");
            }
        }

        [Test]
        public void Build_LivesOverlay_NextLifeLabelSitsAboveTheWaitFromTheConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var overlay = LoadBuilt("Lives Overlay").GetComponent<LivesOverlay>();
            Assert.IsNotNull(overlay, nameof(LivesOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var nextLife = Label(serialized, "nextLifeLabel");
                var status = Label(serialized, "statusLabel");

                Assert.AreEqual(config.NextLifeLabel, nextLife.text);
                Assert.IsFalse(nextLife.gameObject.activeSelf, "saved hidden, with the lives full");
                Assert.AreEqual(nextLife.transform.parent, status.transform.parent, "rows of one panel");
                Assert.That(nextLife.transform.GetSiblingIndex(), Is.LessThan(status.transform.GetSiblingIndex()), "above the wait");
            }
        }

        [Test]
        public void Build_LivesOverlay_HeartNextLifeAndWaitAreRowsOfThePanelInThatOrder()
        {
            var overlay = LoadBuilt("Lives Overlay").GetComponent<LivesOverlay>();
            Assert.IsNotNull(overlay, nameof(LivesOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var count = (RectTransform)Label(serialized, "livesLabel").transform;
                var heart = (RectTransform)count.parent;
                var heartRow = heart.parent;
                var nextLife = Label(serialized, "nextLifeLabel").transform;
                var status = Label(serialized, "statusLabel").transform;
                var sprite = heart.GetComponent<Image>().sprite;

                Assert.AreEqual(HeartSpritePath, AssetDatabase.GetAssetPath(sprite));
                Assert.AreEqual(LivesHeartHeight, heart.sizeDelta.y, Tolerance, "about 150 tall");
                Assert.AreEqual(
                    LivesCountFontPerHeartHeight * heart.sizeDelta.y, count.GetComponent<TMP_Text>().fontSize, Tolerance, "the count scales with the heart");
                Assert.AreEqual(sprite.rect.width / sprite.rect.height, heart.sizeDelta.x / heart.sizeDelta.y, Tolerance, "at its sprite's own aspect");
                Assert.AreEqual(Vector2.zero, count.anchorMin, "the count is stretched in the heart, so centred");
                Assert.AreEqual(Vector2.one, count.anchorMax, "the count is stretched in the heart, so centred");
                Assert.AreEqual(heartRow.parent, nextLife.parent, "the heart's row is a row of the panel");
                Assert.That(heartRow.GetSiblingIndex(), Is.LessThan(nextLife.GetSiblingIndex()), "'Next life in' is under the heart");
                Assert.That(nextLife.GetSiblingIndex(), Is.LessThan(status.GetSiblingIndex()), "the wait is under 'Next life in'");
            }
        }

        [TestCase("Levels Overlay")]
        [TestCase(ProfileOverlayName)]
        public void Build_ScrollViews_FadeAtTheirTopAndBottomEdges(string prefabName)
        {
            var scrollRect = LoadBuilt(prefabName).GetComponentsInChildren<ScrollRect>(true).Single();
            var viewport = scrollRect.viewport;
            var mask = viewport.GetComponent<RectMask2D>();
            var layout = scrollRect.content.GetComponent<LayoutGroup>();

            Assert.IsNotNull(mask, $"{prefabName}'s viewport clips with RectMask2D");
            Assert.IsNull(viewport.GetComponent<Mask>(), $"{prefabName}'s viewport has no Mask");
            Assert.AreEqual(new Vector2Int(0, SoftEdgeUnits), mask.softness, $"{prefabName}: soft at the top and bottom only");
            Assert.IsNotNull(layout, $"{prefabName}'s list layout");
            Assert.That(layout.padding.top, Is.GreaterThanOrEqualTo(SoftEdgeUnits), $"{prefabName}: nothing is faded at rest at the top");
            Assert.That(layout.padding.bottom, Is.GreaterThanOrEqualTo(SoftEdgeUnits), $"{prefabName}: nothing is faded at rest at the bottom");
        }

        [Test]
        public void Build_StorePage_ContentFitsTheViewAtTheReferenceSoItNeverMoves()
        {
            var scrollRect = LoadBuilt(StorePageName).GetComponentsInChildren<ScrollRect>(true).Single();
            var mask = scrollRect.viewport.GetComponent<RectMask2D>();

            Assert.AreEqual(ScrollRect.MovementType.Clamped, scrollRect.movementType, "a content no taller than its view stays put");
            Assert.IsNotNull(mask);
            Assert.AreEqual(Vector2Int.zero, mask.softness, "nothing fades: the page fits");
            Assert.That(
                scrollRect.content.sizeDelta.y, Is.LessThanOrEqualTo(ReferenceHeight - TopBarHeight - TabBarHeight + Tolerance),
                "the content is no taller than the page at the reference, the smallest canvas");
        }

        [Test]
        public void Build_LeaderboardPage_ListFadesAtTheTraysInsetAndOpensClearOfIt()
        {
            var scrollRect = LoadBuilt(LeaderboardPageName).GetComponentsInChildren<ScrollRect>(true).Single();
            var mask = scrollRect.viewport.GetComponent<RectMask2D>();
            var layout = scrollRect.content.GetComponent<LayoutGroup>();

            Assert.IsNotNull(mask);
            Assert.AreEqual(0, mask.softness.x, "soft at the top and bottom only");
            Assert.That(mask.softness.y, Is.GreaterThan(0), "the rows fade under the tray's edge");
            Assert.IsNotNull(layout);
            Assert.That(layout.padding.top, Is.GreaterThanOrEqualTo(mask.softness.y), "nothing is faded at rest at the top");
            Assert.That(layout.padding.bottom, Is.GreaterThanOrEqualTo(mask.softness.y), "nothing is faded at rest at the bottom");
        }

        [Test]
        public void Build_WinStreakOverlay_LadderKeepsAHardEdge()
        {
            var scrollRect = LoadBuilt("Win Streak Overlay").GetComponentsInChildren<ScrollRect>(true).Single();
            var mask = scrollRect.viewport.GetComponent<RectMask2D>();

            Assert.IsNotNull(mask);
            Assert.AreEqual(Vector2Int.zero, mask.softness, "the ladder fits the shipped table and does not scroll, so no row fades");
        }

        [Test]
        public void Build_StorePage_TestStoreNoteIsOneOutlinedLineWithNoPill()
        {
            var screen = LoadBuilt("Store Page").GetComponent<StoreScreen>();
            Assert.IsNotNull(screen, nameof(StoreScreen));

            using (var serialized = new SerializedObject(screen))
            {
                var label = Label(serialized, "testStoreNote");

                Assert.IsNull(label.GetComponent<Image>(), "no pill behind the line");
                Assert.IsNull(label.transform.parent.GetComponent<Image>(), "no pill behind the line");
                Assert.AreEqual(OutlinedTextMaterialPath, AssetDatabase.GetAssetPath(label.fontSharedMaterial), "outlined, with the underlay");
                AssertColourNear(Color.white, label.color, "the text stays white");
                Assert.AreEqual(UiPrefabBuilder.StoreNoteFontSize, label.fontSize, Tolerance);
                Assert.IsTrue(label.enableAutoSizing, "a longer note shrinks before it would reach the tab's tile");
                Assert.AreEqual(UiPrefabBuilder.StoreNoteFontSize, label.fontSizeMax, Tolerance);
                Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode, "one line");
            }
        }

        [Test]
        public void Build_OutlinedTextMaterial_HasThePurpleOutlineAndASoftUnderlayWithinThePadding()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(OutlinedTextMaterialPath);
            Assert.IsNotNull(material, OutlinedTextMaterialPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(InterfaceFont.AssetPath);
            Assert.IsNotNull(font, InterfaceFont.AssetPath);
            var outline = material.GetFloat(OutlineWidthProperty) + material.GetFloat(FaceDilateProperty)
                          + font.material.GetFloat(WeightBoldProperty) * BoldWeightShare;
            var underlay = Mathf.Max(Mathf.Abs(material.GetFloat(UnderlayOffsetXProperty)), Mathf.Abs(material.GetFloat(UnderlayOffsetYProperty)))
                           + material.GetFloat(UnderlayDilateProperty) + material.GetFloat(UnderlaySoftnessProperty);

            Assert.AreEqual(DistanceFieldShaderName, material.shader.name);
            Assert.AreEqual(font.material.mainTexture, material.mainTexture, "it samples the interface font's atlas");
            AssertColourNear(ParseHex(OutlineColorHex), material.GetColor(OutlineColorProperty), "the theme's purple outline");
            AssertColourNear(ParseHex(UnderlayColorHex), material.GetColor(UnderlayColorProperty), "the soft dark underlay");
            Assert.That(material.GetFloat(OutlineWidthProperty), Is.GreaterThan(0f));
            Assert.IsTrue(material.IsKeywordEnabled(UnderlayKeyword), "the underlay is on");
            Assert.That(material.GetFloat(UnderlayOffsetYProperty), Is.LessThan(0f), "the shadow sits below the letters");
            Assert.That(material.GetFloat(UnderlaySoftnessProperty), Is.GreaterThan(0f), "a soft shadow");
            Assert.That(outline, Is.LessThanOrEqualTo(PaddingRange), "the outline stays within the atlas's padding");
            Assert.That(underlay, Is.LessThanOrEqualTo(PaddingRange), "the underlay stays within the atlas's padding");
        }

        [Test]
        public void Build_PageTextsOnThePainting_UseTheOutlinedMaterial()
        {
            var store = LoadBuilt("Store Page").GetComponent<StoreScreen>();
            var leaderboard = LoadBuilt(LeaderboardPageName).GetComponent<LeaderboardScreen>();
            var labels = new List<TMP_Text>();
            using (var serialized = new SerializedObject(store))
            {
                labels.Add(Label(serialized, "goldHeader"));
                labels.Add(Label(serialized, "jokersHeader"));
                labels.Add(Label(serialized, "livesHeader"));
            }

            TMP_Text note;
            using (var serialized = new SerializedObject(leaderboard))
            {
                note = Label(serialized, "noteLabel");
            }

            labels.Add(note);
            foreach (var label in labels)
            {
                Assert.AreEqual(OutlinedTextMaterialPath, AssetDatabase.GetAssetPath(label.fontSharedMaterial), $"{label.name}: outlined");
            }

            Assert.AreEqual(TextWrappingModes.NoWrap, note.textWrappingMode, "the subtitle is one line");
            Assert.IsTrue(note.enableAutoSizing, "it shrinks only as far as it needs");
            Assert.AreEqual(LeaderboardNoteMaxFontSize, note.fontSizeMax, Tolerance);
            Assert.AreEqual(LeaderboardNoteMinFontSize, note.fontSizeMin, Tolerance, "never below 32");
        }

        [TestCaseSource(nameof(ClosedOverlayNames))]
        public void Build_Overlays_CloseButtonSitsInTheBandsCornerAndTheTitleStaysCentredClearOfIt(string overlayName)
        {
            var body = LoadBuilt(overlayName).transform.Find("Body");
            Assert.IsNotNull(body, $"{overlayName}'s body");
            var close = body.GetComponentsInChildren<Button>(true).Single(button => SourcePath(button) == HandMadePath("Button Close"));
            var rect = (RectTransform)close.transform;
            var title = (RectTransform)body.Find("Title");
            var titleLabel = title.GetComponent<TMP_Text>();
            var corner = new Vector2(1f, 1f);

            Assert.AreEqual(body, rect.parent, "in the band, over the tray");
            Assert.AreEqual(corner, rect.anchorMin, "anchored to the body's top-right corner");
            Assert.AreEqual(corner, rect.anchorMax, "anchored to the body's top-right corner");
            Assert.AreEqual(corner, rect.pivot, "by its own top-right corner, so it is fully inside");
            Assert.AreEqual(new Vector2(CloseButtonWidth, CloseButtonHeight), rect.sizeDelta);
            Assert.That(-title.offsetMax.x, Is.GreaterThan(-rect.anchoredPosition.x + rect.sizeDelta.x), "the title keeps clear of the button");
            Assert.AreEqual(title.offsetMin.x, -title.offsetMax.x, Tolerance, "and stays centred in the body");
            Assert.IsTrue(titleLabel.enableAutoSizing, "a long title shrinks to fit");
            Assert.AreEqual(TextWrappingModes.NoWrap, titleLabel.textWrappingMode, "one line");
            Assert.AreEqual(PopupTitleFontSize, titleLabel.fontSizeMax, Tolerance);
            Assert.AreEqual(PopupTitleMinFontSize, titleLabel.fontSizeMin, Tolerance);
        }

        [TestCaseSource(nameof(ClosedOverlayNames))]
        public void Build_Overlays_LongestTitleKeepsClearOfTheCloseButton(string overlayName)
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var titles = ClosedOverlayNames
                .Select(name => LoadBuilt(name).transform.Find("Body/Title").GetComponent<TMP_Text>().text)
                .Append(config.EndOfContentTitle)
                .ToList();

            // The X is found in the built prefab, where SourcePath reaches
            // Button Close; on a scene instance it reaches only the overlay's
            // own prefab. The instance's X is the object at the same path.
            var built = LoadBuilt(overlayName).transform;
            var closes = built.GetComponentsInChildren<Button>(true)
                .Where(button => SourcePath(button) == HandMadePath("Button Close"))
                .ToList();
            Assert.AreEqual(1, closes.Count, $"{overlayName} has one X");
            var closePath = PathUnder(built, closes[0].transform);

            // Under a canvas, so TextMeshPro generates the title and its
            // bounds are the drawn text's, not empty.
            ForEachShownUnderCanvas(overlayName, ReferenceCanvas, null, contents =>
            {
                var body = (RectTransform)contents.transform.Find("Body");
                var title = body.Find("Title").GetComponent<TMP_Text>();
                var close = (RectTransform)contents.transform.Find(closePath);
                Assert.IsNotNull(close, $"the instance's X at {closePath}");
                Assert.IsNotNull(close.GetComponent<Button>(), $"{closePath} is a button");
                var longest = titles.OrderByDescending(text => WidthAt(title, text, PopupTitleFontSize)).First();
                title.text = longest;
                title.ForceMeshUpdate(true, true);
                var textRight = body.InverseTransformPoint(title.rectTransform.TransformPoint(title.textBounds.max)).x;
                var closeLeft = body.InverseTransformPoint(close.TransformPoint(close.rect.min)).x;

                Assert.AreEqual(longest.Length, title.textInfo.characterCount, $"'{longest}' is generated, so its bounds are measured");
                Assert.That(
                    WidthAt(title, longest, PopupTitleMinFontSize), Is.LessThanOrEqualTo(title.rectTransform.rect.width),
                    $"'{longest}' fits on one line at {PopupTitleMinFontSize} at least");
                Assert.That(closeLeft - textRight, Is.GreaterThanOrEqualTo(TitleCloseClearance - Tolerance), $"'{longest}' keeps clear of the X");
            });
        }

        [Test]
        public void Build_WinStreakOverlay_RuleIsTwoLinesAtLeast30AndAtLeast24FromThePanelsEdge()
        {
            ForEachShownUnderCanvas(WinStreakOverlayName, ReferenceCanvas, null, contents =>
            {
                TMP_Text rule;
                using (var serialized = new SerializedObject(contents.GetComponent<WinStreakOverlay>()))
                {
                    rule = Label(serialized, "ruleLabel");
                }

                var panel = (RectTransform)rule.transform.parent;
                rule.ForceMeshUpdate(true, true);
                var box = BoxIn(rule.rectTransform, panel);
                var areaLeft = box.x + rule.margin.x;
                var areaRight = box.xMax - rule.margin.z;

                Assert.AreEqual(rule.text.Length, rule.textInfo.characterCount, "the rule is generated, so its lines are counted");
                Assert.AreEqual(RuleLines, rule.textInfo.lineCount, $"'{rule.text}' in two lines");
                Assert.That(rule.fontSize, Is.GreaterThanOrEqualTo(RuleMinFontSize), "no smaller than 30");
                Assert.That(areaLeft, Is.GreaterThanOrEqualTo(RuleEdgeInset - Tolerance), "24 from the panel's left edge at least");
                Assert.That(panel.rect.width - areaRight, Is.GreaterThanOrEqualTo(RuleEdgeInset - Tolerance), "and from its right edge");
            });
        }

        [Test]
        public void Build_PopupWrappedCentredTexts_LastLineHoldsMoreThanOneWord()
        {
            var checkedTexts = new List<string>();
            var orphans = new List<string>();

            // The Message Overlay is left out: its text is the privacy
            // paragraph or a message the game passes at runtime.
            foreach (var overlayName in ScrimmedOverlayNames.Where(name => name != MessageOverlayName))
            {
                ForEachShownUnderCanvas(overlayName, ReferenceCanvas, null, contents =>
                {
                    foreach (var label in contents.GetComponentsInChildren<TMP_Text>(false))
                    {
                        if (label.textWrappingMode == TextWrappingModes.NoWrap || label.horizontalAlignment != HorizontalAlignmentOptions.Center
                            || string.IsNullOrWhiteSpace(label.text))
                        {
                            continue;
                        }

                        label.ForceMeshUpdate(true, true);
                        var info = label.textInfo;
                        if (info.lineCount < 2)
                        {
                            continue;
                        }

                        var last = info.lineInfo[info.lineCount - 1];
                        var lastLine = new string(Enumerable.Range(last.firstCharacterIndex, last.lastCharacterIndex - last.firstCharacterIndex + 1)
                            .Select(index => info.characterInfo[index].character)
                            .ToArray());
                        var words = lastLine.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;

                        checkedTexts.Add($"{overlayName}: '{label.text}'");
                        if (words < 2)
                        {
                            orphans.Add($"{overlayName}: '{label.text}' ends with '{lastLine.Trim()}' alone");
                        }
                    }
                });
            }

            Assert.That(checkedTexts.Count, Is.GreaterThanOrEqualTo(MinimumWrappedPopupTexts), string.Join(" | ", checkedTexts));
            Assert.IsEmpty(orphans);
        }

        [Test]
        public void Build_StreakPrize_IconIsLargeOverItsNameAt62AndTheUnlockLineSmallerAndLighterUnderIt()
        {
            var prize = LoadBuilt(StreakPrizeName);

            using (var serialized = new SerializedObject(prize.GetComponent<StreakPrize>()))
            {
                var icon = (RectTransform)Reference<Image>(serialized, "icon").transform;
                var name = Label(serialized, "label");
                var unlock = Label(serialized, "unlockLabel");
                var column = prize.GetComponent<VerticalLayoutGroup>();
                var slots = Enumerable.Range(0, prize.transform.childCount).Select(prize.transform.GetChild).ToList();
                var unlockGroup = unlock.GetComponent<CanvasGroup>();

                Assert.AreEqual(new Vector2(PrizeIconSize, PrizeIconSize), icon.sizeDelta, "the joker's icon, large");
                Assert.IsNotNull(column, "the prize is a column, so it closes up without the unlock line");
                CollectionAssert.AreEqual(new[] { icon.parent, name.transform, unlock.transform }, slots, "the icon, the name under it, the unlock line under that");
                Assert.AreEqual(PrizeNameFontSize, name.fontSize, Tolerance, "the name at 62");
                Assert.That(unlock.fontSize, Is.LessThan(name.fontSize), "the unlock line smaller");
                Assert.IsNotNull(unlockGroup, "the unlock line lighter: muted");
                Assert.That(unlockGroup.alpha, Is.LessThan(1f), "the unlock line lighter");
                Assert.IsFalse(unlock.gameObject.activeSelf, "saved hidden: shown only for a joker still locked");
            }
        }

        [Test]
        public void Build_StreakPrizeShown_UnlockLineOnlyForALockedJokerUnderTheName()
        {
            var prize = Object.Instantiate(LoadBuilt(StreakPrizeName)).GetComponent<StreakPrize>();
            try
            {
                using (var serialized = new SerializedObject(prize))
                {
                    var name = Label(serialized, "label");
                    var unlock = Label(serialized, "unlockLabel");

                    prize.Show(null, "+1 Clock", null);
                    var isShownUnlocked = unlock.gameObject.activeSelf;
                    prize.Show(null, "+1 Clock", "Opens at Level 5");

                    Assert.IsFalse(isShownUnlocked, "no line for an unlocked joker");
                    Assert.IsTrue(unlock.gameObject.activeSelf, "the line for a locked one");
                    Assert.AreEqual("+1 Clock", name.text, "the name alone on its line");
                    Assert.AreEqual("Opens at Level 5", unlock.text, "the level on its own line");
                }
            }
            finally
            {
                Object.DestroyImmediate(prize.gameObject);
            }
        }

        [Test]
        public void Build_StreakLadderRow_FlatRoundedRowAndTheNextRewardsInTheTagsGoldAtAboutAThird()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var rowColor = ParseHex(LadderRowHex);
            var row = Object.Instantiate(LoadBuilt(StreakLadderRowName)).GetComponent<StreakLadderRow>();
            try
            {
                using (var serialized = new SerializedObject(row))
                {
                    var background = Reference<Image>(serialized, "background");
                    var next = serialized.FindProperty("nextRowColor").colorValue;
                    var savedColor = background.color;
                    var savedSprite = background.sprite;
                    var savedType = background.type;

                    row.Show(null, "3 wins", "Clock x1", "Next", true);
                    var nextShown = background.color;
                    row.Show(null, "5 wins", "Rocket x1", string.Empty, false);
                    var otherShown = background.color;

                    Assert.AreEqual(themes.RoundedShape, savedSprite, "the flat rounded shape, no lip");
                    Assert.AreEqual(Image.Type.Sliced, savedType);
                    AssertColourNear(rowColor, savedColor, $"the row in {LadderRowHex}");
                    AssertColourNear(rowColor, otherShown, "any other row stays the light blue");
                    Assert.AreEqual(next, nextShown, "the next reward's row in its own colour");
                    Assert.AreEqual((Vector3)(Vector4)themes.GoldTop, (Vector3)(Vector4)next, "the tag's gold");
                    var drawn = DrawnOver(next, next.a, themes.PanelTop);
                    var mixed = Color.Lerp(themes.PanelTop, themes.GoldTop, NextRewardGoldAlpha);
                    var what = $"drawn over the panel it reads as the gold at {NextRewardGoldAlpha:P0}";
                    Assert.AreEqual(mixed.r, drawn.r, PerceivedMixTolerance, $"{what}: red");
                    Assert.AreEqual(mixed.g, drawn.g, PerceivedMixTolerance, $"{what}: green");
                    Assert.AreEqual(mixed.b, drawn.b, PerceivedMixTolerance, $"{what}: blue");
                }
            }
            finally
            {
                Object.DestroyImmediate(row.gameObject);
            }
        }

        [Test]
        public void Build_WinStreakOverlay_TheTwoCountsAt52()
        {
            var overlay = LoadBuilt("Win Streak Overlay").GetComponent<WinStreakOverlay>();
            Assert.IsNotNull(overlay, nameof(WinStreakOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var streak = Label(serialized, "streakLabel");
                var best = Label(serialized, "bestLabel");

                Assert.AreEqual(WinStreakCountFontSize, streak.fontSize, Tolerance, "the streak");
                Assert.AreEqual(WinStreakCountFontSize, best.fontSize, Tolerance, "the best");
            }
        }

        [Test]
        public void Build_EveryMutedText_ReachesFourAndAHalfToOneOnThePanelAsDrawnInLinearLight()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var muted = new List<string>();

            foreach (var prefabName in OutputNames)
            {
                ForEachLoaded(prefabName, contents =>
                {
                    foreach (var label in contents.GetComponentsInChildren<TMP_Text>(true))
                    {
                        var group = label.GetComponent<CanvasGroup>();
                        var tint = label.GetComponent<UiTint>();
                        if (group == null || tint == null || RoleOf(tint) != UiColorRole.Ink)
                        {
                            continue;
                        }

                        muted.Add($"{prefabName}/{label.name}");
                        foreach (var theme in themes.Themes)
                        {
                            foreach (var panel in new[] { themes.PanelTop, themes.PanelFoot })
                            {
                                var drawn = DrawnOver(theme.Ink, group.alpha, panel);
                                Assert.That(
                                    ContrastRatio(drawn, panel), Is.GreaterThanOrEqualTo(MinimumContrast),
                                    $"{prefabName}/{label.name}: {theme.Ink} at {group.alpha} on {panel}");
                            }
                        }
                    }
                });
            }

            Assert.That(muted.Count, Is.GreaterThanOrEqualTo(MutedTextFloor), string.Join(", ", muted));
        }

        [Test]
        public void Build_StreakMarker_ThreeLooksUnderTheIconSavedAsTheNext()
        {
            var marker = LoadBuilt(StreakMarkerName).GetComponent<StreakMarker>();
            Assert.IsNotNull(marker, nameof(StreakMarker));
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);

            using (var serialized = new SerializedObject(marker))
            {
                var collected = Reference<GameObject>(serialized, "collectedLook").transform;
                var next = Reference<GameObject>(serialized, "nextLook").transform;
                var ahead = Reference<GameObject>(serialized, "aheadLook").transform;
                var icon = Reference<Image>(serialized, "icon").transform;
                var nextDisc = (RectTransform)next.Find("Disc");
                var ring = (RectTransform)next.Find("Ring");
                var tick = (RectTransform)collected.Find("Tick");
                var aheadDisc = ahead.Find("Disc");

                Assert.IsFalse(collected.gameObject.activeSelf, "saved in the next reward's look");
                Assert.IsTrue(next.gameObject.activeSelf, "saved in the next reward's look");
                Assert.IsFalse(ahead.gameObject.activeSelf, "saved in the next reward's look");
                foreach (var look in new[] { collected, next, ahead })
                {
                    Assert.That(look.GetSiblingIndex(), Is.LessThan(icon.GetSiblingIndex()), $"{look.name} is under the icon");
                }

                AssertColourNear(themes.GreenTop, collected.Find("Disc").GetComponent<Image>().color, "collected: the green disc");
                AssertColourNear(themes.GoldTop, nextDisc.GetComponent<Image>().color, "next: the gold disc");
                Assert.That(ring.sizeDelta.x, Is.GreaterThan(nextDisc.sizeDelta.x), "next: the white ring around the disc");
                Assert.That(ring.GetSiblingIndex(), Is.LessThan(nextDisc.GetSiblingIndex()), "next: the ring behind the disc");
                Assert.That(tick.anchoredPosition.x, Is.GreaterThan(0f), "collected: the tick at the top right");
                Assert.That(tick.anchoredPosition.y, Is.GreaterThan(0f), "collected: the tick at the top right");
                Assert.AreEqual(UiColorRole.Deep, RoleOf(aheadDisc.GetComponent<UiTint>()), "ahead: the theme's deep disc");
            }
        }

        [Test]
        public void Build_WinStreakOverlay_LadderSlotHoldsTheShippedTableAndTheRuleFollowsIt()
        {
            var metaConfig = AssetDatabase.LoadAssetAtPath<MetaConfig>(MetaConfigPath);
            Assert.IsNotNull(metaConfig, MetaConfigPath);
            var rewards = metaConfig.ToRules().StreakRewards.Count;
            var overlay = LoadBuilt("Win Streak Overlay").GetComponent<WinStreakOverlay>();
            Assert.IsNotNull(overlay, nameof(WinStreakOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var rows = Reference<RectTransform>(serialized, "rows");
                var rowHeight = Reference<StreakLadderRow>(serialized, "rowPrefab").GetComponent<LayoutElement>().preferredHeight;
                var slot = Reference<LayoutElement>(serialized, "ladderSlot");
                var rule = Label(serialized, "ruleLabel").transform;
                var spacing = rows.GetComponent<VerticalLayoutGroup>().spacing;
                var maxLadder = serialized.FindProperty("maxLadderHeight").floatValue;

                Assert.AreEqual(rewards * rowHeight + (rewards - 1) * spacing, slot.preferredHeight, Tolerance, "the ladder shows the shipped table's rows, no more");
                Assert.That(rows.IsChildOf(slot.transform), Is.True, "the rows scroll inside the slot");
                Assert.AreEqual(slot.transform.parent, rule.parent, "the rule is the panel's next row");
                Assert.AreEqual(slot.transform.GetSiblingIndex() + 1, rule.GetSiblingIndex(), "right under the ladder");
                Assert.That(maxLadder, Is.GreaterThanOrEqualTo(slot.preferredHeight), "the shipped table does not scroll");
            }
        }

        [Test]
        public void Build_WinStreakOverlay_PanelAtTheTallestLadderIsTheSpecsTallest()
        {
            ForEachLaidOut("Win Streak Overlay", ReferenceCanvas, contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<WinStreakOverlay>()))
                {
                    var slot = Reference<LayoutElement>(serialized, "ladderSlot");
                    var panel = (RectTransform)slot.transform.parent;
                    var shipped = panel.rect.height;

                    // The body's layout sets the panel's height, so the body is rebuilt.
                    slot.preferredHeight = serialized.FindProperty("maxLadderHeight").floatValue;
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)contents.transform.Find("Body"));

                    Assert.AreEqual(WinStreakPanelMaxHeight, panel.rect.height, Tolerance, "a longer table scrolls past this");
                    Assert.That(shipped, Is.LessThanOrEqualTo(WinStreakPanelMaxHeight), "the shipped table is within it");
                }
            });
        }

        // ----- Module 47, pass 3: presses, overlay motion, page fades --------

        [TestCaseSource(nameof(OutputNames))]
        public void Build_EveryButton_HasAPressOnItsOwnObjectReadingTheUiConfig(string name)
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            var prefab = LoadBuilt(name);

            foreach (var button in prefab.GetComponentsInChildren<Button>(true))
            {
                var press = button.GetComponent<PressFeedback>();

                Assert.IsNotNull(press, $"{name}: '{button.name}' answers a press");
                Assert.AreEqual(config, press.Config, $"{name}: '{button.name}''s press reads the UI Config");
            }
        }

        [Test]
        public void Build_StreakBarAndAvatarButton_CarryTheirOwnPress()
        {
            foreach (var name in new[] { StreakBarName, AvatarButtonName })
            {
                var root = LoadBuilt(name);

                Assert.IsNotNull(root.GetComponent<Button>(), $"{name} is a button on its root");
                Assert.IsNotNull(root.GetComponent<PressFeedback>(), $"{name}'s root answers a press");
            }
        }

        [TestCaseSource(nameof(ScrimmedOverlayNames))]
        public void Build_Overlay_HasAMotionWiredToItsRootGroupAndBody(string name)
        {
            var root = LoadBuilt(name);
            var motion = root.GetComponent<OverlayMotion>();
            Assert.IsNotNull(motion, $"{name} has an OverlayMotion on its root");

            using (var serialized = new SerializedObject(motion))
            {
                var group = Reference<CanvasGroup>(serialized, "group");
                var body = Reference<RectTransform>(serialized, "panel");

                Assert.AreEqual(root, group.gameObject, $"{name}: the group is the root's, so the whole overlay fades");
                Assert.AreEqual(root.transform, body.parent, $"{name}: the body is the root's child");
                Assert.AreEqual("Body", body.name, $"{name}: the body scales with its band, panel and buttons");
            }
        }

        // ----- Module 50, pass 3: the popups ---------------------------------

        [TestCaseSource(nameof(ScrimmedOverlayNames))]
        public void Build_Popup_BodyIsTheTrayWithTheTitleTheDeepLineAndTheLightPanel(string name)
        {
            var body = LoadBuilt(name).transform.Find("Body") as RectTransform;
            Assert.IsNotNull(body, $"{name}'s body");
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var surface = body.GetChild(0);
            var frame = body.Find("Frame") as RectTransform;
            var panel = frame == null ? null : frame.Find("Panel") as RectTransform;
            var width = name == GoldPacksOverlayName ? GoldPacksPopupWidth : PopupWidth;
            var panelWidth = name == GoldPacksOverlayName ? GoldPacksPanelWidth : PopupPanelWidth;

            AssertThemeSprite(surface.GetComponent<UiThemeSprite>(), ThemeSurface.Tray, surface.GetComponent<Image>(), $"{name}'s body");
            Assert.IsNotNull(body.Find("Title"), $"{name}'s title in the band");
            Assert.IsNotNull(panel, $"{name}'s light panel inside the deep line");
            Assert.AreEqual(width, body.sizeDelta.x, Tolerance, $"{name}'s body width");
            Assert.AreEqual(panelWidth, panel.sizeDelta.x, Tolerance, $"{name}'s panel width");
            Assert.AreEqual(panelWidth + 2f * DeepLine, frame.sizeDelta.x, Tolerance, $"{name}'s deep line round the panel");
            Assert.AreEqual(UiColorRole.Deep, RoleOf(frame.GetComponent<UiTint>()), $"{name}: the line is the theme's deep");
            Assert.AreEqual(themes.LightPanel, panel.GetComponent<Image>().sprite, $"{name}: the light panel");
            Assert.IsTrue(panel.GetComponent<Image>().raycastTarget, $"{name}: a tap on the panel stops there");
        }

        [TestCaseSource(nameof(ScrimmedOverlayNames))]
        public void Build_Popup_BodyIsItsPanelItsButtonsAndTheBandAndFoot(string name)
        {
            ForEachLaidOut(name, ReferenceCanvas, contents =>
            {
                var body = (RectTransform)contents.transform.Find("Body");
                var frame = (RectTransform)body.Find("Frame");
                var panel = (RectTransform)frame.Find("Panel");
                var buttons = (RectTransform)body.Find("Buttons");
                var hasButtons = buttons.gameObject.activeSelf;

                var expected = panel.rect.height + (hasButtons ? buttons.rect.height + ChromeWithButtons : ChromeWithoutButtons);

                Assert.AreEqual(expected, body.rect.height, Tolerance, $"{name}: the body follows its panel and its buttons");
                Assert.AreEqual(frame.rect.height, panel.rect.height + 2f * DeepLine, Tolerance, $"{name}: the deep line round the panel");
                Assert.That(body.rect.height, Is.LessThanOrEqualTo(ReferenceCanvas.y), $"{name} fits the smallest canvas");
                Assert.AreEqual(hasButtons, buttons.childCount > 0, $"{name}: the buttons' column shows only with buttons");
            });
        }

        [TestCaseSource(nameof(ScrimmedOverlayNames))]
        public void Build_Popup_EveryPopupButtonIsTheSpecsHeight(string name)
        {
            ForEachLoaded(name, contents =>
            {
                var buttons = contents.transform.Find("Body/Buttons");
                Assert.IsNotNull(buttons, $"{name}'s buttons");

                foreach (var button in buttons.GetComponentsInChildren<Button>(true))
                {
                    var height = ((RectTransform)button.transform).sizeDelta.y;
                    var isRed = button.name == ConfirmActionName;

                    Assert.AreEqual(isRed ? PopupRedButtonHeight : PopupButtonHeight, height, Tolerance, $"{name}'s {button.name}");
                }
            });
        }

        [TestCase(ResultOverlayName, typeof(ResultOverlay), "lifeLost")]
        [TestCase(ResultOverlayName, typeof(ResultOverlay), "trophy")]
        [TestCase("Lives Overlay", typeof(LivesOverlay), "nextLifeLabel")]
        public void Build_Popup_HiddenRowTakesNoRoomSoTheRestStaysCentred(string name, Type viewType, string field)
        {
            ForEachLaidOut(name, ReferenceCanvas, contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent(viewType)))
                {
                    var row = RowOf(serialized.FindProperty(field).objectReferenceValue);
                    var panel = (RectTransform)row.parent;
                    var body = (RectTransform)contents.transform.Find("Body");
                    var layout = panel.GetComponent<VerticalLayoutGroup>();
                    var hidden = panel.rect.height;
                    Assert.IsFalse(row.gameObject.activeSelf, $"{name}'s {field} is saved hidden");

                    // The body's layout sets the panel's height, so the body is rebuilt.
                    row.gameObject.SetActive(true);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(body);
                    var shown = panel.rect.height;

                    Assert.AreEqual(hidden + row.rect.height + layout.spacing, shown, Tolerance, $"{name}: a hidden {field} takes no room");
                    Assert.AreEqual(layout.padding.top, layout.padding.bottom, $"{name}: what shows stays centred in the panel");
                }
            });
        }

        [Test]
        public void Build_SettingsOverlay_ThreeRowsWithTilesSwitchesAndTheChevron()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);

            ForEachLoaded("Settings Overlay", contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<SettingsOverlay>()))
                {
                    var sound = Reference<Button>(serialized, "soundButton");
                    var haptics = Reference<Button>(serialized, "hapticsButton");
                    var privacy = Reference<Button>(serialized, "privacyButton");
                    var soundOn = Reference<GameObject>(serialized, "soundOnLook");
                    var soundOff = Reference<GameObject>(serialized, "soundOffLook");
                    var panel = sound.transform.parent;

                    foreach (var row in new[] { sound, haptics, privacy })
                    {
                        Assert.AreEqual(panel, row.transform.parent, $"{row.name} is a row of the panel");
                        Assert.AreEqual(SettingsRowHeight, row.GetComponent<LayoutElement>().preferredHeight, Tolerance, $"{row.name}'s height");
                        Assert.AreEqual(Selectable.Transition.None, row.transition, $"{row.name}: the whole row is its button, its press scales it");
                        Assert.IsNotNull(row.GetComponent<PressFeedback>(), $"{row.name} answers a press");
                        AssertThemeSprite(
                            row.transform.Find("Tile/Surface").GetComponent<UiThemeSprite>(), ThemeSurface.IconButton,
                            row.transform.Find("Tile/Surface").GetComponent<Image>(), $"{row.name}'s tile");
                    }

                    Assert.AreEqual(themes.SwitchOnTrack, soundOn.GetComponent<Image>().sprite, "on is the green track");
                    Assert.AreEqual(themes.SwitchOffTrack, soundOff.GetComponent<Image>().sprite, "off is the grey track");
                    Assert.IsTrue(soundOn.activeSelf, "saved on");
                    Assert.IsFalse(soundOff.activeSelf, "saved on");
                    Assert.That(soundOn.transform.Find("Knob").GetComponent<RectTransform>().anchorMin.x, Is.EqualTo(1f), "on: the knob at the right");
                    Assert.That(soundOff.transform.Find("Knob").GetComponent<RectTransform>().anchorMin.x, Is.EqualTo(0f), "off: the knob at the left");
                    Assert.AreEqual(themes.ChevronGlyph, privacy.transform.Find("Chevron").GetComponent<Image>().sprite, "Privacy opens a text");
                    Assert.AreEqual(themes.SpeakerGlyph, sound.transform.Find("Tile/Icon").GetComponent<Image>().sprite, "Sound: the speaker");
                    Assert.AreEqual(themes.PhoneGlyph, haptics.transform.Find("Tile/Icon").GetComponent<Image>().sprite, "Haptics: the phone");
                    Assert.AreEqual(themes.ShieldGlyph, privacy.transform.Find("Tile/Icon").GetComponent<Image>().sprite, "Privacy: the shield");
                    Assert.IsNull(privacy.transform.Find("Divider"), "no line under the last row");
                }
            });
        }

        [Test]
        public void Build_SettingsOverlay_EachGlyphsShapeFillsSixtyPercentOfItsTileInWhiteOverFourHighDividers()
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(SettingsDividerHex, out var dividerColor), SettingsDividerHex);

            ForEachLoaded("Settings Overlay", contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<SettingsOverlay>()))
                {
                    var rows = new[] { "soundButton", "hapticsButton", "privacyButton" }.Select(field => Reference<Button>(serialized, field).transform).ToList();

                    foreach (var row in rows)
                    {
                        var tile = (RectTransform)row.Find("Tile");
                        var icon = row.Find("Tile/Icon").GetComponent<Image>();
                        var box = icon.rectTransform.rect;

                        var shape = Mathf.Max(box.width, box.height) * GlyphBounds.Fraction(icon.sprite);

                        Assert.AreEqual(SettingsGlyphShare * tile.rect.width, shape, 1f, $"{row.name}'s glyph, by its drawn shape");
                        Assert.AreEqual(Color.white, icon.color, $"{row.name}'s glyph is white");
                        Assert.IsTrue(icon.preserveAspect, $"{row.name}'s glyph keeps its shape");
                    }

                    foreach (var row in rows.Take(2))
                    {
                        var divider = row.Find("Divider").GetComponent<Image>();

                        Assert.AreEqual(SettingsDividerHeight, divider.rectTransform.rect.height, Tolerance, $"{row.name}'s divider");
                        Assert.AreEqual(dividerColor, divider.color, $"{row.name}'s divider is {SettingsDividerHex}");
                    }
                }
            });
        }

        [Test]
        public void Build_LevelsOverlay_GridHoldsFourLevelButtonsInARow()
        {
            var overlay = LoadBuilt("Levels Overlay").GetComponent<LevelsOverlay>();
            Assert.IsNotNull(overlay, nameof(LevelsOverlay));

            using (var serialized = new SerializedObject(overlay))
            {
                var grid = Reference<RectTransform>(serialized, "grid").GetComponent<GridLayoutGroup>();
                var cell = ((RectTransform)Reference<LevelButton>(serialized, "levelButtonPrefab").transform).sizeDelta;

                Assert.AreEqual(4, grid.constraintCount);
                Assert.AreEqual(new Vector2(HandMadePrefabSettings.LevelButtonSize, HandMadePrefabSettings.LevelButtonSize), cell);
                Assert.AreEqual(cell, grid.cellSize, "cells at the Level Button's own size");
            }
        }

        [Test]
        public void Build_LevelsOverlay_FirstRowIsAsFarFromThePanelsTopAsTheFirstColumnFromItsSide()
        {
            ForEachLaidOut("Levels Overlay", ReferenceCanvas, contents =>
            {
                var panel = (RectTransform)contents.transform.Find("Body/Frame/Panel");
                using (var serialized = new SerializedObject(contents.GetComponent<LevelsOverlay>()))
                {
                    var content = Reference<RectTransform>(serialized, "grid");
                    var grid = content.GetComponent<GridLayoutGroup>();
                    var panelCorners = new Vector3[4];
                    var contentCorners = new Vector3[4];
                    panel.GetWorldCorners(panelCorners);
                    content.GetWorldCorners(contentCorners);

                    var side = contentCorners[0].x - panelCorners[0].x + grid.padding.left;
                    var top = panelCorners[1].y - contentCorners[1].y + grid.padding.top;

                    Assert.That(side, Is.GreaterThan(0f), "the first column stands inside the panel");
                    Assert.AreEqual(side, top, Tolerance, "the first row's top inset is the first column's side inset");
                }
            });
        }

        [Test]
        public void Build_GoldPacksOverlay_CardsAndTheirTagsStayInsideThePanel()
        {
            ForEachLaidOut(GoldPacksOverlayName, ReferenceCanvas, contents =>
            {
                var panel = (RectTransform)contents.transform.Find("Body/Frame/Panel");
                var packs = Named(contents, "Packs");
                var row = BoxIn(packs, panel);
                var tagAbove = GoldTagHeight / 2f * packs.localScale.y;

                Assert.AreEqual(GoldPacksCardScale, packs.localScale.x, Tolerance, "the Store's cards at the spec's scale");
                Assert.AreEqual(GoldPacksPanelWidth, panel.rect.width, Tolerance);
                Assert.That(row.x, Is.GreaterThanOrEqualTo(0f), "the row starts inside the panel");
                Assert.That(row.xMax, Is.LessThanOrEqualTo(panel.rect.width), "and ends inside it");
                Assert.That(row.y - tagAbove, Is.GreaterThanOrEqualTo(0f), "the tags stay inside the panel, clear of its top edge");
                Assert.That(row.yMax, Is.LessThanOrEqualTo(panel.rect.height), "the cards stay above the panel's foot");
            });
        }

        /// <summary>The panel row that holds <paramref name="part"/>: the part itself, or its nearest parent whose parent is the panel.</summary>
        private static RectTransform RowOf(Object part)
        {
            var transform = part is Component component ? component.transform : ((GameObject)part).transform;
            while (transform.parent != null && transform.parent.name != "Panel")
            {
                transform = transform.parent;
            }

            return (RectTransform)transform;
        }

        [TestCase(ResultOverlayName)]
        [TestCase(ConfirmOverlayName)]
        public void Build_LevelPanel_OpensAndClosesThroughItsRootsMotion(string name)
        {
            var root = LoadBuilt(name);
            var view = name == ResultOverlayName ? (Component)root.GetComponent<ResultOverlay>() : root.GetComponent<ConfirmOverlay>();
            Assert.IsNotNull(view, name);

            using (var serialized = new SerializedObject(view))
            {
                Assert.AreEqual(root.GetComponent<OverlayMotion>(), Reference<OverlayMotion>(serialized, "motion"), name);
            }

            Assert.AreEqual(1, root.GetComponents<CanvasGroup>().Length, $"{name}: one group, the motion's");
        }

        [Test]
        public void Build_FrontEnd_EveryPageInstanceHasAGroupForItsFade()
        {
            var frontEnd = LoadBuilt(FrontEndName).GetComponent<FrontEnd>();
            Assert.IsNotNull(frontEnd, nameof(FrontEnd));

            using (var serialized = new SerializedObject(frontEnd))
            {
                foreach (var field in new[] { "store", "home", "leaderboard" })
                {
                    var page = Reference<Component>(serialized, field);

                    Assert.IsNotNull(page.GetComponent<CanvasGroup>(), $"the {field} page fades in through a group on its root");
                }
            }
        }

        [Test]
        public void Build_FrontEnd_ReportsNoMissingPart()
        {
            var frontEnd = LoadBuilt(FrontEndName).GetComponent<FrontEnd>();
            Assert.IsNotNull(frontEnd, nameof(FrontEnd));

            var missing = frontEnd.MissingSetup();

            Assert.That(missing ?? string.Empty, Does.Not.Contain("OverlayMotion").And.Not.Contain("CanvasGroup"), missing);
        }

        [Test]
        public void Build_JokerBarButtons_ButtonSitsInThePulseRectStretchedInTheLift()
        {
            var buttons = LoadBuilt(JokerBarName).GetComponentsInChildren<JokerBarButton>(true);
            Assert.AreEqual(3, buttons.Length, "the Clock, Rocket and Broom buttons");

            foreach (var view in buttons)
            {
                using (var serialized = new SerializedObject(view))
                {
                    var lift = Reference<RectTransform>(serialized, "lift");
                    var pulse = Reference<RectTransform>(serialized, "pulse");
                    var button = (RectTransform)Reference<Button>(serialized, "button").transform;

                    Assert.AreEqual(lift, pulse.parent, $"{view.name}'s pulse rises with the lift");
                    Assert.AreEqual(pulse, button.parent, $"{view.name}'s button pulses with the pulse rect");
                    Assert.AreNotEqual(button, pulse, $"{view.name}'s press and pulse scale different transforms");
                    Assert.AreEqual(Vector2.zero, pulse.anchorMin, $"{view.name}'s pulse is stretched over the slot");
                    Assert.AreEqual(Vector2.one, pulse.anchorMax, $"{view.name}'s pulse is stretched over the slot");
                    Assert.AreEqual(Vector2.zero, pulse.offsetMin, $"{view.name}'s pulse has no offsets");
                    Assert.AreEqual(Vector2.zero, pulse.offsetMax, $"{view.name}'s pulse has no offsets");
                    Assert.AreEqual(new Vector2(0.5f, 0.5f), pulse.pivot, $"{view.name}'s pulse scales about the slot's centre, as the button did");
                    Assert.AreEqual(Vector3.one, pulse.localScale, $"{view.name}'s pulse is saved at rest");
                    Assert.IsNotNull(button.GetComponent<PressFeedback>(), $"{view.name}'s face answers a press");
                }
            }
        }

        [Test]
        public void ButtonsWithoutPress_ButtonWithNoPress_NamesItsPath()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            try
            {
                var child = new GameObject("Row", typeof(RectTransform));
                child.transform.SetParent(root.transform, false);
                var bare = new GameObject("Bare", typeof(RectTransform), typeof(Image), typeof(Button));
                bare.transform.SetParent(child.transform, false);

                var missing = UiPrefabBuilder.ButtonsWithoutPress(root);

                CollectionAssert.AreEqual(new[] { "Root/Row/Bare" }, missing);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ----- Module 49: privacy text and the end of content ----------------

        [Test]
        public void Build_SettingsOverlay_PrivacyRowCarriesTheConfigsTitleUnderHaptics()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);

            ForEachLoaded("Settings Overlay", contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<SettingsOverlay>()))
                {
                    var label = Label(serialized, "privacyLabel");
                    var button = Reference<Button>(serialized, "privacyButton");
                    var privacyRow = Named(contents, "Privacy Row");
                    var hapticsRow = Named(contents, "Haptics Row");

                    Assert.AreEqual(config.PrivacyTitle, label.text, "the row's label is the UI Config's");
                    Assert.AreSame(privacyRow, label.transform.parent, "the label sits in the row");
                    Assert.AreSame(privacyRow, button.transform, "the whole row is the button");
                    Assert.AreEqual(hapticsRow.parent, privacyRow.parent, "rows of one panel");
                    Assert.AreEqual(hapticsRow.GetSiblingIndex() + 1, privacyRow.GetSiblingIndex(), "under Haptics");
                }
            });
        }

        [Test]
        public void Build_EndOfContentOverlay_TrophyOverTheLineAndRestartAsWideAsThePanel()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);

            ForEachLoaded(EndOfContentOverlayName, contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<EndOfContentOverlay>()))
                {
                    var title = Label(serialized, "titleLabel");
                    var restart = (RectTransform)Reference<Button>(serialized, "restartButton").transform;
                    var close = Reference<Button>(serialized, "closeButton");
                    var trophy = Named(contents, "Trophy Row");
                    var line = contents.GetComponentsInChildren<TMP_Text>(true).Single(text => text.text == config.EndOfContentLine);

                    Assert.AreEqual(config.EndOfContentTitle, title.text);
                    Assert.AreEqual(config.EndOfContentRestartLabel, Label(serialized, "restartLabel").text);
                    Assert.AreEqual(HandMadePath("Button Primary"), SourcePath(restart), "Restart is the primary button");
                    Assert.AreEqual(HandMadePath("Button Close"), SourcePath(close), "the close button of every overlay");
                    Assert.AreEqual(new Vector2(PopupPanelWidth, PopupButtonHeight), restart.sizeDelta, "Restart as wide as the panel");
                    Assert.AreEqual(EndOfContentTrophySize, trophy.GetComponent<LayoutElement>().preferredHeight, Tolerance, "the trophy at 140");
                    Assert.That(trophy.GetSiblingIndex(), Is.LessThan(line.transform.GetSiblingIndex()), "the line under the trophy");
                }
            });
        }

        [Test]
        public void Build_MessageOverlay_ShortSlotSavedAndTheLongSlotFitsTheSmallestCanvas()
        {
            ForEachLaidOut(MessageOverlayName, ReferenceCanvas, contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<MessageOverlay>()))
                {
                    var text = Label(serialized, "textLabel");
                    var slot = Reference<LayoutElement>(serialized, "textSlot");
                    var scroll = Reference<ScrollRect>(serialized, "scroll");
                    var body = (RectTransform)contents.transform.Find("Body");
                    var shortText = serialized.FindProperty("shortTextHeight").floatValue;
                    var longText = serialized.FindProperty("longTextHeight").floatValue;

                    Assert.AreEqual(shortText, slot.preferredHeight, Tolerance, "saved at the short height, as a failed purchase shows");
                    Assert.AreEqual(MessageLongTextHeight, longText, Tolerance, "the privacy text is as tall as it needs up to 900");
                    Assert.AreEqual(text.rectTransform, scroll.content, "the text scrolls past the long height");
                    Assert.IsTrue(scroll.transform.IsChildOf(slot.transform), "inside the slot");

                    slot.preferredHeight = longText;
                    LayoutRebuilder.ForceRebuildLayoutImmediate(body);

                    Assert.That(body.rect.height, Is.LessThanOrEqualTo(ReferenceCanvas.y), "the tallest message fits 1080 by 1920");
                }
            });

            using (var serialized = new SerializedObject(LoadBuilt(MessageOverlayName).GetComponent<MessageOverlay>()))
            {
                var text = Label(serialized, "textLabel");

                Assert.IsTrue(text.enableAutoSizing, "a short text too long for its slot shrinks");
                Assert.AreEqual(MessageTextMaxFontSize, text.fontSizeMax, Tolerance);
                Assert.AreEqual(MessageTextMinFontSize, text.fontSizeMin, Tolerance, "never below 40");
            }
        }

        [Test]
        public void ShowLong_PrivacyTextWhileHidden_HasVisibleReadableCharactersInsideTheViewport()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);

            // Filled while hidden, before any layout, as the front end fills
            // it; then shown and laid out under a canvas, where TextMeshPro
            // generates the text that is measured.
            ForEachShownUnderCanvas(
                MessageOverlayName, ReferenceCanvas,
                hidden => hidden.GetComponent<MessageOverlay>().ShowLong(config.PrivacyTitle, config.PrivacyText),
                contents =>
            {
                using (var serialized = new SerializedObject(contents.GetComponent<MessageOverlay>()))
                {
                    var text = Label(serialized, "textLabel");
                    var viewport = Reference<ScrollRect>(serialized, "scroll").viewport;
                    var laidOutWidth = text.rectTransform.rect.width;
                    var preferredHeight = text.GetPreferredValues(config.PrivacyText, laidOutWidth, 0f).y;
                    text.ForceMeshUpdate(true, true);
                    var info = text.textInfo;
                    var visible = Enumerable.Range(0, info.characterCount).Where(i => info.characterInfo[i].isVisible).ToList();
                    var view = new Vector3[4];
                    viewport.GetWorldCorners(view);

                    // Measured at no width, as before the fix, the text's
                    // rect was thousands of units tall and its middle-aligned
                    // lines lay below the viewport's foot.
                    Assert.That(laidOutWidth, Is.GreaterThan(0f), "the text is laid out at a width");
                    Assert.AreEqual(preferredHeight, text.rectTransform.rect.height, PrivacyHeightTolerance, "the text's rect is as tall as the text at its laid-out width");
                    Assert.That(visible.Count, Is.GreaterThan(0), "the privacy text has visible characters");
                    var first = info.characterInfo[visible[0]];
                    var topLeft = text.rectTransform.TransformPoint(first.topLeft);
                    var bottomRight = text.rectTransform.TransformPoint(first.bottomRight);
                    Assert.That(topLeft.y, Is.LessThanOrEqualTo(view[1].y + Tolerance), "its first line opens inside the viewport's top");
                    Assert.That(bottomRight.y, Is.GreaterThanOrEqualTo(view[0].y - Tolerance), "and above its foot");
                    Assert.That(topLeft.x, Is.GreaterThanOrEqualTo(view[0].x - Tolerance), "inside its left edge");
                    Assert.That(bottomRight.x, Is.LessThanOrEqualTo(view[2].x + Tolerance), "inside its right edge");
                    Assert.AreEqual(UiColorRole.Ink, RoleOf(text.GetComponent<UiTint>()), "drawn in the theme's ink");
                    Assert.IsNull(text.GetComponent<CanvasGroup>(), "at full strength, not muted");
                    foreach (var theme in themes.Themes)
                    {
                        foreach (var panel in new[] { themes.PanelTop, themes.PanelFoot })
                        {
                            Assert.That(ContrastRatio(theme.Ink, panel), Is.GreaterThanOrEqualTo(MinimumContrast), $"{theme.Ink} reads on {panel}");
                        }
                    }
                }
            });
        }

        // ----- Module 50, pass 2: the bars, Home, the Store and Ranks --------

        [Test]
        public void Build_TopBar_ButtonsAndPillsAreTheSpecsMeasuresOnTheColumn()
        {
            ForEachLaidOut(TopBarName, new Vector2(ColumnWidth, TopBarHeight), contents =>
            {
                var column = Named(contents, "Column");
                var avatar = FaceIn(Named(contents, "Profile Button"), column);
                var cog = FaceIn(Named(contents, "Settings"), column);
                var gold = BoxIn(Named(contents, "Gold"), column);
                var lives = BoxIn(Named(contents, "Lives"), column);

                Assert.AreEqual(new Vector2(BarButtonSize, BarButtonSize), avatar.size, "the avatar's face, the square icon button's");
                Assert.AreEqual(BarSideInset, avatar.x, Tolerance, "the avatar's face 36 from the left");
                Assert.AreEqual(new Vector2(BarButtonSize, BarButtonSize), cog.size, "the cog's face, the square icon button's");
                Assert.AreEqual(ColumnWidth - BarSideInset, cog.xMax, Tolerance, "the cog's face 36 from the right");
                AssertBoxNear(new Rect(BarGoldPillLeft, BarPillTop, BarGoldPillWidth, BarPillHeight), gold, "the gold pill");
                AssertBoxNear(new Rect(BarLivesPillLeft, BarPillTop, BarLivesPillWidth, BarPillHeight), lives, "the lives pill");
            });
        }

        [Test]
        public void Build_TopBar_IconsHangOverThePillsLeftEndsAndThePlusDiscsSitInsideTheRightEnds()
        {
            ForEachLaidOut(TopBarName, new Vector2(ColumnWidth, TopBarHeight), contents =>
            {
                var column = Named(contents, "Column");
                var gold = BoxIn(Named(contents, "Gold"), column);
                var lives = BoxIn(Named(contents, "Lives"), column);
                var coin = BoxIn(Named(contents, "Coin"), column);
                var heart = BoxIn(Named(contents, "Heart"), column);
                var goldPlus = BoxIn(Named(contents, "Gold Plus"), column);
                var livesPlus = BoxIn(Named(contents, "Lives Plus"), column);

                Assert.AreEqual(BarIconHeight, coin.height, Tolerance, "the coin's height");
                Assert.AreEqual(gold.x - CoinOverhang, coin.x, Tolerance, "the coin starts 20 left of its pill");
                Assert.AreEqual(BarIconHeight, heart.height, Tolerance, "the heart's height");
                Assert.AreEqual(lives.x - HeartOverhang, heart.x, Tolerance, "the heart starts 22 left of its pill");
                foreach (var (plus, pill, what) in new[] { (goldPlus, gold, "gold"), (livesPlus, lives, "lives") })
                {
                    Assert.AreEqual(PlusDiscSize, plus.width, Tolerance, $"the {what} plus is 60 across");
                    Assert.AreEqual(pill.xMax - PlusDiscInset, plus.xMax, Tolerance, $"the {what} plus is 12 from its pill's right end");
                    Assert.AreEqual(pill.center.y, plus.center.y, Tolerance, $"the {what} plus is centred on its pill");
                }
            });
        }

        [Test]
        public void Build_TopBar_FiveDigitGoldAndTheLongestWaitFitAtFullSizeAtTheSameSize()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var gold = HomeTexts.Gold(LargestShownGold, config);
            var wait = HomeTexts.LivesStatus(LongestWait, config);

            ForEachLaidOut(TopBarName, new Vector2(ColumnWidth, TopBarHeight), contents =>
            {
                TMP_Text goldLabel;
                TMP_Text statusLabel;
                using (var serialized = new SerializedObject(contents.GetComponent<TopBar>()))
                {
                    goldLabel = Label(serialized, "goldLabel");
                    statusLabel = Label(serialized, "livesStatusLabel");
                }

                Assert.IsTrue(goldLabel.enableAutoSizing, "the gold shrinks to fit");
                Assert.AreEqual(TextOverflowModes.Overflow, goldLabel.overflowMode, "never an ellipsis");
                Assert.That(WidthAt(goldLabel, gold, goldLabel.fontSizeMax), Is.LessThanOrEqualTo(goldLabel.rectTransform.rect.width), $"'{gold}' at full size");
                Assert.That(WidthAt(statusLabel, wait, statusLabel.fontSizeMax), Is.LessThanOrEqualTo(statusLabel.rectTransform.rect.width), $"'{wait}' at full size");
                Assert.AreEqual(goldLabel.fontSizeMax, statusLabel.fontSizeMax, "both pills' numbers at one size, as drawn");
            });
        }

        [Test]
        public void Build_TopBar_GoldHasItsOwnCanvasSortingWithItsParentAndARaycasterForItsPlus()
        {
            var gold = Named(LoadBuilt(TopBarName), "Gold");
            var canvas = gold.GetComponent<Canvas>();

            Assert.IsNotNull(canvas, "a coin flight lifts the gold pill on its own canvas");
            Assert.IsFalse(canvas.overrideSorting, "it sorts with its parent until a flight lifts it");
            Assert.IsNotNull(gold.GetComponent<GraphicRaycaster>(), "the plus on it stays pressable");
        }

        [TestCase("Profile Button")]
        [TestCase("Settings")]
        public void Build_TopBar_ButtonWearsTheThemesSquareIconButton(string name)
        {
            var theme = FirstTheme();
            var button = Named(LoadBuilt(TopBarName), name);
            var face = button.GetComponent<Image>();

            Assert.AreEqual(theme.SurfaceOf(ThemeSurface.IconButton), face.sprite, $"{name}: the square icon button's face");
            AssertThemeSprite(button.GetComponent<UiThemeSprite>(), ThemeSurface.IconButton, face, name);
            Assert.AreEqual(new Vector2(HudButtonSize, HudButtonSize), button.rect.size, $"{name}: the face and its shadow margin");
        }

        [Test]
        public void Build_TopBar_AvatarIs112SquareCentredOnTheFaceWithoutItsLip()
        {
            var button = Named(LoadBuilt(TopBarName), "Profile Button");
            var avatar = (RectTransform)button.Find("Icon");
            var faceCentreY = button.rect.height / 2f - UiArtRecipe.ShadowPadPixels - FaceWithoutLip / 2f;

            Assert.AreEqual(new Vector2(BarAvatarSize, BarAvatarSize), avatar.rect.size, "the avatar inside the face");
            Assert.AreEqual(0f, avatar.anchoredPosition.x, Tolerance, "centred across the face");
            Assert.AreEqual(faceCentreY, avatar.anchoredPosition.y, Tolerance, "centred on the face without its lip");
            Assert.That(BarAvatarSize, Is.LessThan(FaceWithoutLip), "inside the face, clear of the lip");
        }

        [Test]
        public void Build_TopBar_CogIsAWhiteGlyph55PercentOfTheFaceByItsDrawnShape()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var button = Named(LoadBuilt(TopBarName), "Settings");
            var icon = (RectTransform)button.Find("Icon");
            var image = icon.GetComponent<Image>();
            var bounds = GlyphBounds.Of(image.sprite);
            var shapeCentre = icon.anchoredPosition + new Vector2((bounds.center.x - 0.5f) * icon.sizeDelta.x, (bounds.center.y - 0.5f) * icon.sizeDelta.y);
            var faceCentreY = button.rect.height / 2f - UiArtRecipe.ShadowPadPixels - FaceWithoutLip / 2f;

            Assert.AreEqual(themes.CogGlyph, image.sprite, "the cog Build UI Art draws");
            Assert.AreEqual(Color.white, image.color, "white");
            Assert.IsTrue(image.gameObject.activeSelf, "shown on the face");
            Assert.AreEqual(HudGlyphShare * FaceWithoutLip, bounds.height * icon.sizeDelta.y, GlyphMeasureTolerance, "55 percent of the face by its drawn shape");
            Assert.AreEqual(0f, shapeCentre.x, GlyphMeasureTolerance, "centred across the face");
            Assert.AreEqual(faceCentreY, shapeCentre.y, GlyphMeasureTolerance, "centred on the face without its lip");
        }

        [Test]
        public void Build_TabBar_BandTakesTheFullWidthAndTheThreeTabsKeepToTheColumn()
        {
            ForEachLaidOut(TabBarName, new Vector2(WideCanvas.x, TabBarHeight), contents =>
            {
                var root = (RectTransform)contents.transform;
                var band = BoxIn(Named(contents, "Band"), root);
                var tabs = BoxIn(Named(contents, "Tabs"), root);
                var each = contents.GetComponentsInChildren<TabButton>(true).Select(tab => BoxIn((RectTransform)tab.transform, root)).ToList();

                Assert.AreEqual(WideCanvas.x, band.width, Tolerance, "the band spans the window");
                Assert.AreEqual(ColumnWidth, tabs.width, Tolerance, "the tabs keep to the column");
                Assert.AreEqual(WideCanvas.x / 2f, tabs.center.x, Tolerance, "centred");
                Assert.AreEqual(3, each.Count);
                Assert.IsTrue(each.All(tab => tab.x >= tabs.x - Tolerance && tab.xMax <= tabs.xMax + Tolerance), "every tab inside the column");
            });
        }

        [Test]
        public void Build_TabBar_EveryNameFitsItsTabAndTheSelectedTileRises()
        {
            ForEachLaidOut(TabBarName, new Vector2(ColumnWidth, TabBarHeight), contents =>
            {
                var root = (RectTransform)contents.transform;
                foreach (var tab in contents.GetComponentsInChildren<TabButton>(true))
                {
                    foreach (var label in tab.GetComponentsInChildren<TMP_Text>(true))
                    {
                        Assert.That(
                            WidthAt(label, label.text, label.fontSize), Is.LessThanOrEqualTo(label.rectTransform.rect.width),
                            $"{tab.name}: '{label.text}' fits");
                    }
                }

                var selected = BoxIn(Named(contents.transform.Find("Tabs/Home Tab").gameObject, "Selected"), root);
                Assert.That(selected.y, Is.LessThan(0f), "the selected tile rises above the band");
            });
        }

        [Test]
        public void Build_HomePage_LogoIsTwoLinesInTheLogoFontWithItsOwnMaterialAndGradients()
        {
            var logo = Named(LoadBuilt(HomePageName), "Logo");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LogoFont.AssetPath);
            Assert.IsNotNull(font, LogoFont.AssetPath);

            var lines = logo.GetComponentsInChildren<TMP_Text>(true);

            CollectionAssert.AreEqual(LogoFont.Lines, lines.Select(line => line.text), "GATE over RUSH");
            foreach (var line in lines)
            {
                Assert.AreEqual(font, line.font, $"{line.text}: the logo font");
                Assert.AreEqual(font.material, line.fontSharedMaterial, $"{line.text}: the logo font's own material, one for both lines");
                Assert.IsTrue(line.enableVertexGradient, $"{line.text}: its two-colour gradient");
            }

            Assert.That(lines[0].rectTransform.anchoredPosition.y, Is.GreaterThan(lines[1].rectTransform.anchoredPosition.y), "GATE is above RUSH");
        }

        [Test]
        public void Build_HomePage_PlayIsTheButtonPrimaryAtItsPlaceAboveTheTabBar()
        {
            ForEachLaidOut(HomePageName, ReferencePage, contents =>
            {
                var root = (RectTransform)contents.transform;
                var play = BoxIn(Named(contents, "Play Button"), root);

                Assert.AreEqual(new Vector2(PlayWidth, PlayHeight), play.size, "Play's size");
                Assert.AreEqual(ReferencePage.y - PlayBottom, play.yMax, Tolerance, "Play's foot above the tab bar");
                Assert.AreEqual(ReferencePage.x / 2f, play.center.x, Tolerance, "centred");
            });
        }

        [Test]
        public void Build_HomePage_TallScreenGivesTheExtraHeightHalfAboveAndHalfBelowTheLogo()
        {
            var reference = HomeGaps(ReferencePage);
            var tall = HomeGaps(TallPage);
            var extra = TallPage.y - ReferencePage.y;

            Assert.AreEqual(reference.panelTop, tall.panelTop, Tolerance, "the streak panel stays under the top bar");
            Assert.AreEqual(reference.playFoot, tall.playFoot, Tolerance, "Play stays above the tab bar");
            Assert.AreEqual(extra / 2f, tall.aboveLogo - reference.aboveLogo, Tolerance, "half the extra height between the panel and the logo");
            Assert.AreEqual(extra / 2f, tall.belowLogo - reference.belowLogo, Tolerance, "half between the logo and Play");
            Assert.That(reference.aboveLogo, Is.GreaterThan(0f), "the logo clears the panel at the reference");
            Assert.That(reference.belowLogo, Is.GreaterThan(0f), "the logo clears Play at the reference");
        }

        [TestCase(HomePageName)]
        [TestCase(StorePageName)]
        [TestCase(LeaderboardPageName)]
        [TestCase(TopBarName)]
        public void Build_Page_OnAWideWindowKeepsToOneCentredColumn(string name)
        {
            var height = name == TopBarName ? TopBarHeight : WidePage.y;

            ForEachLaidOut(name, new Vector2(WideCanvas.x, height), contents =>
            {
                var root = (RectTransform)contents.transform;
                var column = BoxIn(Named(contents, "Column"), root);
                var outside = contents.GetComponentsInChildren<Graphic>(true)
                    .Where(graphic => !graphic.transform.IsChildOf(Named(contents, "Column")))
                    .Select(graphic => graphic.name)
                    .ToList();

                Assert.AreEqual(ColumnWidth, column.width, Tolerance, $"{name}: the column stays 1080 wide");
                Assert.AreEqual(WideCanvas.x / 2f, column.center.x, Tolerance, $"{name}: centred");
                CollectionAssert.IsEmpty(outside, $"{name}: everything it draws is in the column");
            });
        }

        [Test]
        public void Build_StorePage_CardsAreTheSpecsSizeInRowsOfThreeAndTheLivesCardRunsTheColumn()
        {
            ForEachLaidOut(StorePageName, ReferencePage, contents =>
            {
                var root = (RectTransform)contents.transform;
                var jokers = contents.GetComponentsInChildren<StoreItemCard>(true)
                    .Where(card => card.name != LivesCardName)
                    .Select(card => BoxIn((RectTransform)card.transform, root))
                    .OrderBy(box => box.x)
                    .ToList();
                var lives = BoxIn((RectTransform)contents.GetComponentsInChildren<StoreItemCard>(true).Single(card => card.name == LivesCardName).transform, root);

                Assert.AreEqual(3, jokers.Count);
                foreach (var card in jokers)
                {
                    Assert.AreEqual(new Vector2(StoreCardWidth, StoreCardHeight), card.size, "a joker card's size");
                    Assert.AreEqual(jokers[0].y, card.y, Tolerance, "one row");
                }

                Assert.AreEqual(StoreCardWidth + StoreCardGap, jokers[1].x - jokers[0].x, Tolerance, "the gap between cards");
                Assert.AreEqual(StoreCardWidth + StoreCardGap, jokers[2].x - jokers[1].x, Tolerance, "the gap between cards");
                Assert.AreEqual(ReferencePage.x / 2f, jokers[1].center.x, Tolerance, "the row is centred");
                Assert.AreEqual(StreakPanelSize.x, lives.width, Tolerance, "the lives card runs the column less its sides");
            });
        }

        [Test]
        public void Build_GoldPackCard_TagSitsOnTheTopEdgeClearOfEveryPicture()
        {
            ForEachLaidOut(GoldPackCardName, new Vector2(StoreCardWidth, StoreCardHeight), contents =>
            {
                var root = (RectTransform)contents.transform;
                GameObject ribbon;
                using (var serialized = new SerializedObject(contents.GetComponent<GoldPackCard>()))
                {
                    ribbon = Reference<GameObject>(serialized, "ribbon");
                }

                var tag = BoxIn((RectTransform)ribbon.transform, root);
                var pictures = contents.GetComponentsInChildren<Image>(true)
                    .Where(image => image.name == "Picture")
                    .Select(image => BoxIn(image.rectTransform, root))
                    .ToList();

                Assert.AreEqual(0f, tag.center.y, Tolerance, "the tag is centred on the card's top edge");
                Assert.AreEqual(StoreCardWidth / 2f, tag.center.x, Tolerance, "and on its middle");
                Assert.That(pictures.Count, Is.GreaterThanOrEqualTo(3), "the coin, the pile and the three piles");
                Assert.IsTrue(pictures.All(picture => picture.y >= tag.yMax), "every picture is clear under the tag");
            });
        }

        [Test]
        public void Build_LeaderboardPage_PodiumIsSecondFirstThirdAndTheListEndsAboveTheFixedRow()
        {
            ForEachLaidOut(LeaderboardPageName, ReferencePage, contents =>
            {
                // The places stretch over the podium; their blocks show where each stands.
                var root = (RectTransform)contents.transform;
                var first = BoxIn(PodiumBlock(contents, "First"), root);
                var second = BoxIn(PodiumBlock(contents, "Second"), root);
                var third = BoxIn(PodiumBlock(contents, "Third"), root);
                var scrollRect = contents.GetComponentInChildren<ScrollRect>(true);
                var viewport = BoxIn(scrollRect.viewport, root);
                var playerRow = BoxIn(Named(contents, "Player Row"), root);
                var tray = BoxIn(Named(contents, "Tray"), root);

                Assert.That(second.center.x, Is.LessThan(first.center.x), "the second on the left");
                Assert.That(third.center.x, Is.GreaterThan(first.center.x), "the third on the right");
                Assert.That(first.y, Is.LessThan(second.y), "the first stands highest");
                Assert.That(second.y, Is.LessThan(third.y), "the second over the third");
                Assert.That(viewport.yMax, Is.LessThanOrEqualTo(playerRow.y), "the list ends above the fixed row");
                Assert.AreEqual(RanksRowHeight, playerRow.height, Tolerance, "the fixed row is a row's height");
                Assert.That(playerRow.yMax, Is.LessThan(tray.yMax), "the fixed row sits on the tray, above its foot");
            });
        }

        [Test]
        public void Build_LeaderboardPage_TallScreenGivesTheExtraHeightToTheList()
        {
            float ViewportHeight(Vector2 page)
            {
                var height = 0f;
                ForEachLaidOut(LeaderboardPageName, page, contents =>
                {
                    height = contents.GetComponentInChildren<ScrollRect>(true).viewport.rect.height;
                });
                return height;
            }

            var reference = ViewportHeight(ReferencePage);
            var tall = ViewportHeight(TallPage);

            Assert.AreEqual(TallPage.y - ReferencePage.y, tall - reference, Tolerance);
        }

        [TestCase("Hızlı Kaplumbağa", true)]
        [TestCase("WWWWWWWWWWWWWWWW", false)]
        public void Build_LeaderboardNames_FitOrEndInAnEllipsisAndNeverOverflow(string name, bool mustFit)
        {
            var labels = new List<TMP_Text>();
            labels.AddRange(LoadBuilt(LeaderboardPageName).GetComponentsInChildren<LeaderboardPlace>(true).Select(place => NameOf(place)));
            labels.Add(NameOf(LoadBuilt(LeaderboardRowName).GetComponent<LeaderboardRow>()));

            Assert.That(name.Length, Is.LessThanOrEqualTo(PlayerProfile.MaxNameLength), "a name the profile accepts");
            Assert.AreEqual(LeaderboardPodium.PlaceCount + 1, labels.Count, "the three places and the row");
            foreach (var label in labels)
            {
                var fitsAtMinimum = WidthAt(label, name, label.fontSizeMin) <= label.rectTransform.rect.width;

                Assert.IsTrue(label.enableAutoSizing, $"{label.name}: shrinks first");
                Assert.AreEqual(TextOverflowModes.Ellipsis, label.overflowMode, $"{label.name}: then ends in an ellipsis, never overflowing");
                Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode, $"{label.name}: one line");
                if (mustFit)
                {
                    Assert.IsTrue(fitsAtMinimum, $"{label.name}: '{name}' fits without an ellipsis");
                }
            }
        }

        [Test]
        public void Build_LeaderboardRow_ScoreHasItsOwnColumnAndShrinksToFit()
        {
            var row = LoadBuilt(LeaderboardRowName).GetComponent<LeaderboardRow>();
            TMP_Text nameLabel;
            TMP_Text scoreLabel;
            using (var serialized = new SerializedObject(row))
            {
                nameLabel = Label(serialized, "nameLabel");
                scoreLabel = Label(serialized, "scoreLabel");
            }

            Assert.IsTrue(scoreLabel.enableAutoSizing, "a long score shrinks");
            Assert.AreNotEqual(TextOverflowModes.Ellipsis, scoreLabel.overflowMode, "the score is never cut");
            Assert.AreNotEqual(nameLabel.rectTransform, scoreLabel.rectTransform.parent, "the score is not inside the name's area");
        }

        [Test]
        public void Build_StreakBar_TrackStartsAt276AndRunsOnPastTheLastMarkerUnderIt()
        {
            ForEachLaidOut(StreakBarName, StreakPanelSize, contents =>
            {
                var root = (RectTransform)contents.transform;
                var track = BoxIn(Named(contents, "Track"), root);
                var markers = Named(contents, "Markers");
                var fillArea = Named(contents, "Fill Area");
                var marker = (RectTransform)LoadBuilt(StreakMarkerName).transform;
                var lastCentre = BoxIn(markers, root).xMax;

                Assert.AreEqual(StreakTrackLeft, BarSideInset + track.x, Tolerance, "the track from 276 on the screen");
                Assert.AreEqual(Named(contents, "Track"), markers.parent, "the markers ride the track");
                Assert.AreEqual(StreakMarkerCentres[StreakMarkerCentres.Length - 1], lastCentre, Tolerance, "the markers' layer ends at the last marker's centre");
                Assert.That(track.xMax, Is.GreaterThan(lastCentre), "the track runs on under the last marker");
                Assert.That(track.xMax, Is.LessThanOrEqualTo(lastCentre + marker.sizeDelta.x / 2f), "and ends under it, hidden");
                Assert.AreEqual(markers.offsetMax, fillArea.offsetMax, "the fill and the markers span the same length");
            });
        }

        [Test]
        public void Build_StreakBar_DesignsThreeMarkersStandAt400600And890AndNeverTouch()
        {
            var ring = Named(LoadBuilt(StreakMarkerName), "Next").Find("Ring").GetComponent<RectTransform>();

            ForEachLaidOut(StreakBarName, StreakPanelSize, contents =>
            {
                var root = (RectTransform)contents.transform;
                var markers = BoxIn(Named(contents, "Markers"), root);
                float first, pitch, clearance;
                using (var serialized = new SerializedObject(contents.GetComponent<StreakBar>()))
                {
                    first = serialized.FindProperty("firstMarkerPlace").floatValue;
                    pitch = serialized.FindProperty("markerPitch").floatValue;
                    clearance = serialized.FindProperty("markerClearance").floatValue;
                }

                var places = StreakProgress.Places(StreakMarkerCentres.Length, markers.width, first, pitch, clearance);
                var centres = places.Select(place => markers.x + place).ToArray();

                Assert.That(centres, Is.EqualTo(StreakMarkerCentres).Within(Tolerance), "the markers' centres on the panel");
                for (var i = 1; i < centres.Length; i++)
                {
                    Assert.That(centres[i] - centres[i - 1], Is.GreaterThan(ring.rect.width), $"markers {i - 1} and {i}: their rings never touch");
                }

                Assert.That(clearance, Is.GreaterThan(ring.rect.width), "the clearance keeps any number of markers apart while the track has room");
            });
        }

        [Test]
        public void Build_StreakBar_FireIs118HighAndTheCountIs74WithNoOutlinedFill()
        {
            var bar = LoadBuilt(StreakBarName);
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            TMP_Text count;
            RectTransform fill;
            using (var serialized = new SerializedObject(bar.GetComponent<StreakBar>()))
            {
                count = Label(serialized, "streakLabel");
                fill = Reference<RectTransform>(serialized, "fill");
            }

            var fillImage = fill.GetComponent<Image>();

            Assert.AreEqual(StreakFireHeight, Named(bar, "Fire").rect.height, Tolerance, "the flame's height");
            Assert.AreEqual(StreakCountFontSize, count.fontSize, Tolerance, "the count's size");
            Assert.AreEqual(StreakCountFontSize, count.fontSizeMax, Tolerance, "the count shrinks only for a longer streak");
            Assert.AreEqual(themes.GoldFill, fillImage.sprite, "the tag's gold gradient, baked with no outline");
            Assert.AreEqual(Color.white, fillImage.color, "in its own colours");
            Assert.AreEqual(UiPrefabBuilder.GoldFillHeight, Mathf.RoundToInt(fillImage.sprite.rect.height), "baked at the track's height");
            Assert.AreEqual(Named(bar, "Track").rect.height, fill.rect.height, Tolerance, "the fill is the track's height");
        }

        [Test]
        public void Build_StreakMarker_RingsOfTheNextAndAheadAre6WideWhiteAndTheThemesHigh()
        {
            var marker = LoadBuilt(StreakMarkerName);
            var next = Named(marker, "Next");
            var ahead = Named(marker, "Ahead");

            foreach (var look in new[] { next, ahead })
            {
                var ring = (RectTransform)look.Find("Ring");
                var disc = (RectTransform)look.Find("Disc");

                Assert.AreEqual(MarkerRingWidth, (ring.rect.width - disc.rect.width) / 2f, Tolerance, $"{look.name}: the ring's width");
                Assert.That(ring.GetSiblingIndex(), Is.LessThan(disc.GetSiblingIndex()), $"{look.name}: the ring under the disc");
            }

            Assert.AreEqual(Color.white, next.Find("Ring").GetComponent<Image>().color, "the next one's ring is white");
            var aheadTint = ahead.Find("Ring").GetComponent<UiTint>();
            Assert.IsNotNull(aheadTint, "the ring ahead takes the theme's colour");
            Assert.AreEqual(UiColorRole.High, RoleOf(aheadTint), "the theme's high colour");
        }

        [Test]
        public void Build_GoldPackCard_ThreePilesAreAPyramidTenClearOfThePanelsSides()
        {
            ForEachLaidOut(GoldPackCardName, new Vector2(StoreCardWidth, StoreCardHeight), contents =>
            {
                var piles = contents.GetComponentsInChildren<RectTransform>(true)
                    .Where(rect => rect.name == "Picture" && rect.parent.name == "Picture")
                    .ToList();
                Assert.AreEqual(3, piles.Count, "three piles");
                var group = (RectTransform)piles[0].parent;
                var panel = (RectTransform)group.parent;
                var boxes = piles.Select(pile => BoxIn(pile, panel)).ToList();
                var middle = boxes[2];

                Assert.AreEqual(panel.rect.width / 2f, middle.center.x, Tolerance, "the last pile drawn, in front, is the middle one");
                Assert.That(middle.y, Is.LessThan(boxes[0].y), "the middle stands higher than the left");
                Assert.That(middle.y, Is.LessThan(boxes[1].y), "and than the right");
                Assert.That(middle.yMax, Is.GreaterThan(boxes[0].yMax), "its foot in front of the others'");
                foreach (var box in boxes)
                {
                    Assert.That(box.x, Is.GreaterThanOrEqualTo(PileClearance), "10 clear of the panel's left");
                    Assert.That(panel.rect.width - box.xMax, Is.GreaterThanOrEqualTo(PileClearance), "10 clear of the panel's right");
                }
            });
        }

        [Test]
        public void Build_StorePage_LivesHeartIs116HighWith24BeforeTheName()
        {
            ForEachLaidOut(StorePageName, ReferencePage, contents =>
            {
                var card = contents.GetComponentsInChildren<StoreItemCard>(true).Single(item => item.name == LivesCardName);
                var cardRect = (RectTransform)card.transform;
                var heart = (RectTransform)cardRect.Find("Icon");
                var name = (RectTransform)cardRect.Find("Name");
                var heartBox = BoxIn(heart, cardRect);
                var drawnRight = heartBox.x + GlyphBounds.Of(heart.GetComponent<Image>().sprite).xMax * heartBox.width;

                Assert.AreEqual(LivesHeartHeightOnCard, heartBox.height, Tolerance, "the heart's height");
                Assert.AreEqual(LivesNameGap, BoxIn(name, cardRect).x - drawnRight, GlyphMeasureTolerance, "24 from the heart's drawn shape to the name");
            });
        }

        [Test]
        public void Build_StorePage_TestStoreNoteAtFullSizeClearsTheSelectedTabsTileBy8()
        {
            Rect tile = default;
            ForEachLaidOut(TabBarName, new Vector2(ColumnWidth, TabBarHeight), tabBar =>
            {
                tile = BoxIn(Named(tabBar, "Store Tab").Find("Selected").GetComponent<RectTransform>(), (RectTransform)tabBar.transform);
            });

            ForEachLaidOut(StorePageName, ReferencePage, contents =>
            {
                TMP_Text note;
                using (var serialized = new SerializedObject(contents.GetComponent<StoreScreen>()))
                {
                    note = Label(serialized, "testStoreNote");
                }

                var box = BoxIn(note.rectTransform, Named(contents, "Column"));
                var textWidth = WidthAt(note, note.text, UiPrefabBuilder.StoreNoteFontSize);
                var textLeft = box.center.x - textWidth / 2f;
                var textRight = box.center.x + textWidth / 2f;
                var mirrorTileLeft = ColumnWidth - tile.xMax;

                Assert.That(textWidth, Is.LessThanOrEqualTo(box.width), "the note fits its box at its full size");
                Assert.That(textLeft - tile.xMax, Is.GreaterThanOrEqualTo(StoreNoteTileClearance), "8 clear of the Store tab's raised tile");
                Assert.That(mirrorTileLeft - textRight, Is.GreaterThanOrEqualTo(StoreNoteTileClearance), "and of the same place on the right");
                Assert.That(box.x - tile.xMax, Is.GreaterThanOrEqualTo(StoreNoteTileClearance), "its box, so a shrunk note too");
            });
        }

        [Test]
        public void Build_LeaderboardPage_PodiumBlocksRunUnderTheTrayAndMeetItsTopWithStraightSides()
        {
            ForEachLaidOut(LeaderboardPageName, ReferencePage, contents =>
            {
                var root = (RectTransform)contents.transform;
                var tray = Named(contents, "Tray");
                var trayBox = BoxIn(tray, root);
                float corner = UiArtRecipe.TrayCornerPixels;
                foreach (var place in new[] { "First", "Second", "Third" })
                {
                    var block = PodiumBlock(contents, place);
                    var box = BoxIn(block, root);
                    var inset = Mathf.Min(box.x - trayBox.x, trayBox.xMax - box.xMax);
                    var across = Mathf.Max(0f, corner - inset);
                    var trayEdgeAtSides = trayBox.y + corner - Mathf.Sqrt(corner * corner - across * across);
                    var straightFoot = box.yMax - UiArtRecipe.CardCornerPixels - UiArtRecipe.CardLipPixels;

                    Assert.That(straightFoot, Is.GreaterThanOrEqualTo(trayEdgeAtSides - Tolerance), $"{place}: its sides run straight to below the tray's edge");
                    Assert.That(IsDrawnBefore(block, tray), Is.True, $"{place}: the tray is drawn over its foot");
                }
            });
        }

        [Test]
        public void Build_LeaderboardPage_RingsAre9WideInThePlacesColoursAndMedals82High()
        {
            var page = LoadBuilt(LeaderboardPageName);
            var places = new[] { "First", "Second", "Third" };

            for (var i = 0; i < places.Length; i++)
            {
                var place = Named(page, places[i]);
                var ring = (RectTransform)place.Find("Ring");
                var avatar = (RectTransform)place.Find("Avatar");
                var medal = (RectTransform)place.Find("Medal");

                Assert.AreEqual(PodiumRingWidth, (ring.rect.width - avatar.rect.width) / 2f, Tolerance, $"{places[i]}: the ring's width");
                AssertColourNear(ParseHex(PlaceRingHexes[i]), ring.GetComponent<Image>().color, $"{places[i]}: the ring's colour");
                Assert.AreEqual(PodiumMedalHeight, medal.rect.height, Tolerance, $"{places[i]}: the medal's height");
            }
        }

        [Test]
        public void Build_LeaderboardRow_FixedRowIsTheHighlightsGradientFromTheThemeConfig()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            Sprite highlight;
            using (var serialized = new SerializedObject(LoadBuilt(LeaderboardRowName).GetComponent<LeaderboardRow>()))
            {
                highlight = Reference<Sprite>(serialized, "highlightSprite");
            }

            Assert.AreEqual(themes.HighlightRow, highlight, "the row baked by Build UI Art");
            Assert.AreEqual(RanksRowHeight, highlight.rect.height, Tolerance, "baked at a row's height");
            AssertColourNear(ParseHex(HighlightTopHex), themes.HighlightTop, "the gradient's top");
            AssertColourNear(ParseHex(HighlightFootHex), themes.HighlightFoot, "the gradient's foot");
        }

        [Test]
        public void Build_TabBar_IdleIconsAndNamesAreWhiteAt80Percent()
        {
            var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            Assert.IsNotNull(config, UiConfigPath);
            var bar = LoadBuilt(TabBarName);
            var idleGraphics = bar.GetComponentsInChildren<RectTransform>(true)
                .Where(rect => rect.name == "Idle")
                .SelectMany(idle => idle.GetComponentsInChildren<Graphic>(true))
                .ToList();

            AssertColourNear(new Color(1f, 1f, 1f, IdleTabAlpha), config.IdleTabIconColor, "white at 80 percent");
            Assert.AreEqual(6, idleGraphics.Count, "the three idle icons and names");
            foreach (var graphic in idleGraphics)
            {
                var tint = graphic.GetComponent<UiTint>();
                Assert.IsNotNull(tint, $"{graphic.name}: dimmed by its tint");
                Assert.AreEqual(UiColorRole.IdleTabIcon, RoleOf(tint), $"{graphic.name}: the idle role");
                AssertColourNear(config.IdleTabIconColor, graphic.color, $"{graphic.name}: saved at the idle colour");
            }
        }

        [Test]
        public void Build_BakedShapes_EveryOneIsDrawnAtTheHeightItsSpriteIsBakedFor()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            var theme = FirstTheme();
            var mainButtons = new HashSet<Sprite>(themes.MainButtons.Select(sized => sized.Sprite));
            var wrong = new List<string>();
            var count = 0;

            foreach (var name in OutputNames)
            {
                var built = LoadBuilt(name);
                foreach (var themeSprite in built.GetComponentsInChildren<UiThemeSprite>(true).Where(sprite => Theme.IsSized(sprite.Surface)))
                {
                    var target = themeSprite.GetComponent<Image>();
                    count++;
                    if (target.sprite != theme.SurfaceOf(themeSprite.Surface, themeSprite.Height)
                        || !Mathf.Approximately(target.rectTransform.rect.height, themeSprite.Height)
                        || !Mathf.Approximately(target.sprite.rect.height, themeSprite.Height))
                    {
                        wrong.Add($"{name}/{themeSprite.name}: {themeSprite.Surface} at {target.rectTransform.rect.height}, baked {target.sprite.rect.height}");
                    }
                }

                foreach (var image in built.GetComponentsInChildren<Image>(true).Where(image => mainButtons.Contains(image.sprite)))
                {
                    count++;
                    if (!Mathf.Approximately(image.rectTransform.rect.height, image.sprite.rect.height))
                    {
                        wrong.Add($"{name}/{image.name}: main button at {image.rectTransform.rect.height}, baked {image.sprite.rect.height}");
                    }
                }
            }

            Assert.That(count, Is.GreaterThan(OutputNames.Length), "the cards, the tiles, the podium and the buttons are checked");
            CollectionAssert.IsEmpty(wrong, "a baked shape stretched to a height it is not baked for");
        }

        /// <summary>The block of the podium's <paramref name="place"/>, which shows where the place stands; the place itself stretches over the podium.</summary>
        private static RectTransform PodiumBlock(GameObject page, string place) => (RectTransform)Named(page, place).Find("Block");

        /// <summary>True when <paramref name="first"/> is drawn before <paramref name="second"/> in the hierarchy's order.</summary>
        private static bool IsDrawnBefore(Transform first, Transform second)
        {
            var all = first.root.GetComponentsInChildren<Transform>(true).ToList();
            return all.IndexOf(first) < all.IndexOf(second);
        }

        /// <summary>The streak panel's top, the gaps above and below the logo, and Play's foot, on a Home page laid out at <paramref name="page"/>.</summary>
        private (float panelTop, float aboveLogo, float belowLogo, float playFoot) HomeGaps(Vector2 page)
        {
            var result = default((float, float, float, float));
            ForEachLaidOut(HomePageName, page, contents =>
            {
                var root = (RectTransform)contents.transform;
                var panel = BoxIn((RectTransform)contents.GetComponentInChildren<StreakBar>(true).transform, root);
                var logo = BoxIn(Named(contents, "Logo"), root);
                var play = BoxIn(Named(contents, "Play Button"), root);
                result = (panel.y, logo.y - panel.yMax, play.y - logo.yMax, page.y - play.yMax);
            });
            return result;
        }

        private static void AssertBoxNear(Rect expected, Rect actual, string what)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, $"{what}: left");
            Assert.AreEqual(expected.y, actual.y, Tolerance, $"{what}: top");
            Assert.AreEqual(expected.width, actual.width, Tolerance, $"{what}: width");
            Assert.AreEqual(expected.height, actual.height, Tolerance, $"{what}: height");
        }

        private static TMP_Text NameOf(Component view)
        {
            using (var serialized = new SerializedObject(view))
            {
                return Label(serialized, "nameLabel");
            }
        }

        /// <summary>How far <paramref name="font"/> advances for <paramref name="character"/>, at its sampling size.</summary>
        private static float AdvanceOf(TMP_FontAsset font, char character)
        {
            Assert.IsTrue(font.characterLookupTable.TryGetValue(character, out var held), $"{font.name} holds '{character}'");
            return held.glyph.metrics.horizontalAdvance;
        }

        /// <summary>The width <paramref name="label"/> needs for <paramref name="text"/> at <paramref name="fontSize"/>, its own settings left as they were.</summary>
        private static float WidthAt(TMP_Text label, string text, float fontSize)
        {
            var isAutoSizing = label.enableAutoSizing;
            var size = label.fontSize;
            label.enableAutoSizing = false;
            label.fontSize = fontSize;
            var width = label.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;
            label.fontSize = size;
            label.enableAutoSizing = isAutoSizing;
            return width;
        }

        /// <summary>
        /// The face of the square icon button <paramref name="button"/>, its
        /// lip included and its shadow margin left out, measured as
        /// <see cref="BoxIn"/> does.
        /// </summary>
        private static Rect FaceIn(RectTransform button, RectTransform frame)
        {
            var box = BoxIn(button, frame);
            float pad = UiArtRecipe.ShadowPadPixels;
            return new Rect(box.x + pad, box.y + pad, box.width - 2f * pad, box.height - 2f * pad);
        }

        /// <summary>
        /// <paramref name="rect"/>'s box measured from <paramref name="frame"/>'s
        /// top-left, x to the right and y down, in canvas units.
        /// </summary>
        private static Rect BoxIn(RectTransform rect, RectTransform frame)
        {
            var corners = new Vector3[4];
            var frameCorners = new Vector3[4];
            rect.GetWorldCorners(corners);
            frame.GetWorldCorners(frameCorners);
            var frameTopLeft = frameCorners[1];
            return new Rect(corners[1].x - frameTopLeft.x, frameTopLeft.y - corners[1].y, corners[2].x - corners[1].x, corners[1].y - corners[0].y);
        }

        /// <summary>
        /// Runs <paramref name="check"/> on the loaded contents of the built
        /// <paramref name="name"/>, its root given <paramref name="size"/> as a
        /// screen of that size gives it, and every layout group and fitter in
        /// it laid out. The root is made active first, as it is when shown: a
        /// layout group on an inactive object does not lay out, and overlays
        /// are saved hidden.
        /// </summary>
        /// <remarks>
        /// A rebuild from the root alone stops at the first rect with no
        /// layout controller of its own, so a group nested under plain rects
        /// — the Store's row of cards — would keep its children where they
        /// were saved. Each rect holding a controller is rebuilt in turn,
        /// parents first, as the canvas does when each is marked dirty; twice,
        /// so a size a child's fitter settles reaches the group that places it.
        /// </remarks>
        private void ForEachLaidOut(string name, Vector2 size, Action<GameObject> check)
        {
            ForEachLoaded(name, contents =>
            {
                LayOut(contents, size);
                check(contents);
            });
        }

        /// <summary>
        /// Runs <paramref name="check"/> on an instance of the built
        /// <paramref name="name"/> under a world-space canvas
        /// <paramref name="size"/> large in the open scene: first
        /// <paramref name="whileHidden"/>, with the instance hidden as it is
        /// saved, then the instance shown and laid out as
        /// <see cref="ForEachLaidOut"/> lays it out. The instance is
        /// destroyed after.
        /// </summary>
        /// <remarks>
        /// For a test that reads the text TextMeshPro generates — its
        /// characters, lines or bounds. Loaded prefab contents have no canvas
        /// above them, and TextMeshPro generates nothing without one: its
        /// text info stays empty, so such a test would find no characters,
        /// or measure nothing and pass on any text. Here the text is awake
        /// and under a canvas when the check forces its mesh.
        /// </remarks>
        private void ForEachShownUnderCanvas(string name, Vector2 size, Action<GameObject> whileHidden, Action<GameObject> check)
        {
            var canvasObject = new GameObject("Test Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)canvasObject.transform).sizeDelta = size;
                // A prefab instance, so its nested prefabs still name their sources.
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadBuilt(name), canvasObject.transform);
                instance.SetActive(false);
                whileHidden?.Invoke(instance);
                LayOut(instance, size);
                check(instance);
            }
            finally
            {
                Object.DestroyImmediate(canvasObject);
            }
        }

        /// <summary>Shows <paramref name="contents"/> at <paramref name="size"/> and lays it out, as <see cref="ForEachLaidOut"/> does.</summary>
        private static void LayOut(GameObject contents, Vector2 size)
        {
            contents.SetActive(true);
            var root = (RectTransform)contents.transform;
            var centre = new Vector2(0.5f, 0.5f);
            root.anchorMin = centre;
            root.anchorMax = centre;
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = size;
            var controlled = root.GetComponentsInChildren<RectTransform>(false)
                .Where(rect => rect.GetComponents<ILayoutController>().OfType<Behaviour>().Any(controller => controller.isActiveAndEnabled))
                .OrderBy(Depth)
                .ToList();
            for (var pass = 0; pass < LayoutPasses; pass++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);
                foreach (var rect in controlled)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                }
            }
        }

        /// <summary>The contrast ratio of two colours by their relative luminance (WCAG), each given in the colour it is drawn in.</summary>
        private static float ContrastRatio(Color first, Color second)
        {
            var a = Luminance(first.linear);
            var b = Luminance(second.linear);
            return (Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f);
        }

        /// <summary>
        /// The colour <paramref name="top"/> at <paramref name="alpha"/> is
        /// seen in over <paramref name="under"/> on this project's canvases,
        /// which blend in linear light: both colours given and returned as
        /// they are written, in sRGB.
        /// </summary>
        private static Color DrawnOver(Color top, float alpha, Color under)
        {
            var blended = Color.Lerp(under.linear, top.linear, alpha).gamma;
            blended.a = 1f;
            return blended;
        }

        /// <summary>The relative luminance of a colour in linear light.</summary>
        private static float Luminance(Color linear) => 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;

        /// <summary>How many parents <paramref name="rect"/> has.</summary>
        private static int Depth(Transform rect)
        {
            var depth = 0;
            for (var parent = rect.parent; parent != null; parent = parent.parent)
            {
                depth++;
            }

            return depth;
        }

        private static T Reference<T>(SerializedObject serialized, string field) where T : Object
        {
            var value = (T)serialized.FindProperty(field).objectReferenceValue;
            Assert.IsNotNull(value, field);
            return value;
        }

        private static Sprite IconOf(SerializedObject bar, string field)
        {
            var button = (JokerBarButton)bar.FindProperty(field).objectReferenceValue;
            Assert.IsNotNull(button, field);
            using (var serialized = new SerializedObject(button))
            {
                return ((Image)serialized.FindProperty("icon").objectReferenceValue).sprite;
            }
        }

        /// <summary>The theme the prefabs are saved in: the Theme Config's first.</summary>
        private static Theme FirstTheme()
        {
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            Assert.IsNotNull(themes, ThemeConfigPath);
            Assert.That(themes.Themes.Count, Is.GreaterThan(0), "the Theme Config has a theme");
            return themes.Themes[0];
        }

        /// <summary>
        /// <paramref name="themeSprite"/> swaps <paramref name="target"/>'s
        /// sprite for the screen's theme's <paramref name="surface"/>.
        /// </summary>
        private static void AssertThemeSprite(UiThemeSprite themeSprite, ThemeSurface surface, Image target, string owner)
        {
            Assert.IsNotNull(themeSprite, $"{owner} takes each screen's theme");
            using (var serialized = new SerializedObject(themeSprite))
            {
                Assert.AreEqual((int)surface, serialized.FindProperty("surface").intValue, $"{owner}'s themed surface");
                Assert.AreEqual(target, serialized.FindProperty("target").objectReferenceValue, $"{owner}'s themed image");
            }
        }

        private static TMP_Text Label(SerializedObject serialized, string field)
        {
            var label = (TMP_Text)serialized.FindProperty(field).objectReferenceValue;
            Assert.IsNotNull(label, field);
            return label;
        }

        private static string HandMadePath(string name) => $"{HandMadeFolder}/{name}.prefab";

        private static Color ParseHex(string hex)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var color), hex);
            return color;
        }

        /// <summary><paramref name="actual"/> matches <paramref name="expected"/> channel by channel within <see cref="ColourChannelTolerance"/>.</summary>
        private static void AssertColourNear(Color expected, Color actual, string message)
        {
            Assert.AreEqual(expected.r, actual.r, ColourChannelTolerance, $"{message}: red");
            Assert.AreEqual(expected.g, actual.g, ColourChannelTolerance, $"{message}: green");
            Assert.AreEqual(expected.b, actual.b, ColourChannelTolerance, $"{message}: blue");
            Assert.AreEqual(expected.a, actual.a, ColourChannelTolerance, $"{message}: alpha");
        }

        /// <summary>
        /// Where <paramref name="rect"/> reaches, measured down from its
        /// parent's top edge, for a rect anchored to that edge.
        /// </summary>
        private static (float top, float bottom) ExtentBelowTop(RectTransform rect)
        {
            Assert.AreEqual(1f, rect.anchorMin.y, $"{rect.name} is anchored to its parent's top");
            Assert.AreEqual(1f, rect.anchorMax.y, $"{rect.name} is anchored to its parent's top");
            var top = -(rect.anchoredPosition.y + (1f - rect.pivot.y) * rect.sizeDelta.y);
            return (top, top + rect.sizeDelta.y);
        }

        /// <summary>The one RectTransform named <paramref name="name"/> under <paramref name="root"/>.</summary>
        private static RectTransform Named(GameObject root, string name)
        {
            var found = root.GetComponentsInChildren<RectTransform>(true).Where(rect => rect.name == name).ToList();
            Assert.AreEqual(1, found.Count, $"exactly one '{name}' under {root.name}");
            return found[0];
        }

        /// <summary>Runs <paramref name="check"/> on the loaded contents of the built <paramref name="name"/>, so its rects are laid out.</summary>
        private void ForEachLoaded(string name, Action<GameObject> check)
        {
            var contents = PrefabUtility.LoadPrefabContents($"{folder}/{name}.prefab");
            try
            {
                check(contents);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>Each icon is anchored to Button Round's glyph box with no offsets, so it scales with its button.</summary>
        private static void AssertGlyphBoxes(IEnumerable<RectTransform> icons)
        {
            foreach (var icon in icons)
            {
                AssertGlyphBox(icon, 0f);
            }
        }

        /// <summary>
        /// The icon is anchored to Button Round's glyph box moved right by
        /// <paramref name="shift"/> of its button's width, with no offsets.
        /// </summary>
        private static void AssertGlyphBox(RectTransform icon, float shift)
        {
            Assert.IsNotNull(icon, "a round button's icon");
            var offset = new Vector2(shift, 0f);
            Assert.AreEqual(HandMadePrefabSettings.GlyphAnchorMin + offset, icon.anchorMin, $"{icon.name} on {icon.parent.name}");
            Assert.AreEqual(HandMadePrefabSettings.GlyphAnchorMax + offset, icon.anchorMax, $"{icon.name} on {icon.parent.name}");
            Assert.AreEqual(Vector2.zero, icon.anchoredPosition, $"{icon.name} on {icon.parent.name}: no offset");
            Assert.AreEqual(Vector2.zero, icon.sizeDelta, $"{icon.name} on {icon.parent.name}: no offset");
        }

        private static Graphic TargetOf(UiTint tint)
        {
            using (var serialized = new SerializedObject(tint))
            {
                return serialized.FindProperty(TintTargetField).objectReferenceValue as Graphic;
            }
        }

        /// <summary>
        /// Every image the build itself draws in every built prefab: the
        /// prefab's own objects, those it added to nested instances included,
        /// but not the objects nested prefabs bring, which their own prefab
        /// draws.
        /// </summary>
        private IEnumerable<Image> BuilderDrawnImages() =>
            OutputNames
                .SelectMany(name => LoadBuilt(name).GetComponentsInChildren<Image>(true))
                .Where(image => PrefabUtility.GetCorrespondingObjectFromSource(image) == null);

        private static UiColorRole RoleOf(UiTint tint)
        {
            using (var serialized = new SerializedObject(tint))
            {
                return (UiColorRole)serialized.FindProperty(TintRoleField).intValue;
            }
        }

        /// <summary>
        /// Every tint the build itself adds, in every built prefab, with the
        /// path of the sprite its target image draws: each tint once, in the
        /// prefab that adds it, not again in the prefabs that nest it.
        /// </summary>
        private List<(UiTint tint, string path)> BuildTints() =>
            OutputNames
                .SelectMany(name => LoadBuilt(name).GetComponentsInChildren<UiTint>(true))
                .Where(tint => PrefabUtility.GetCorrespondingObjectFromSource(tint) == null)
                .Select(tint => (tint, image: TargetOf(tint) as Image))
                .Where(pair => pair.image != null && pair.image.sprite != null)
                .Select(pair => (pair.tint, AssetDatabase.GetAssetPath(pair.image.sprite)))
                .ToList();

        /// <summary>The size the Joker Bar's row is designed at, as its BandFit holds it.</summary>
        private Vector2 JokerRowDesign()
        {
            var fit = LoadBuilt(JokerBarName).GetComponentInChildren<BandFit>(true);
            Assert.IsNotNull(fit, nameof(BandFit));
            using (var serialized = new SerializedObject(fit))
            {
                return serialized.FindProperty("designSize").vector2Value;
            }
        }

        /// <summary>
        /// <paramref name="pill"/>'s <see cref="PillGroup"/> holds
        /// <paramref name="icon"/> and <paramref name="label"/>, the label
        /// left aligned, and fits the pill and holds the widest digits as
        /// given.
        /// </summary>
        private static void AssertPillGroup(RectTransform pill, RectTransform icon, TMP_Text label, bool fitsPill, bool holdsWidestDigits, string owner)
        {
            var group = pill.GetComponent<PillGroup>();
            Assert.IsNotNull(group, $"{owner}: {pill.name} centres its icon and text as one group");
            using (var serialized = new SerializedObject(group))
            {
                Assert.AreEqual(icon, serialized.FindProperty("icon").objectReferenceValue, $"{owner}: {pill.name}'s group icon");
                Assert.AreEqual(label, serialized.FindProperty("label").objectReferenceValue, $"{owner}: {pill.name}'s group label");
                Assert.AreEqual(fitsPill, serialized.FindProperty("fitsPill").boolValue, $"{owner}: {pill.name} fits its pill");
                Assert.AreEqual(holdsWidestDigits, serialized.FindProperty("holdsWidestDigits").boolValue, $"{owner}: {pill.name} holds the widest digits");
            }

            Assert.AreEqual(TextAlignmentOptions.MidlineLeft, label.alignment, $"{owner}: {pill.name}'s text starts where the group puts it");
            Assert.AreEqual(new Vector2(0.5f, 0.5f), icon.anchorMin, $"{owner}: {pill.name}'s icon is anchored at the pill's centre");
            Assert.AreEqual(new Vector2(0f, 0.5f), icon.pivot, $"{owner}: {pill.name}'s icon is pivoted at its left");
            Assert.AreEqual(new Vector2(0f, 0.5f), label.rectTransform.pivot, $"{owner}: {pill.name}'s text is pivoted at its left");
        }

        /// <summary>The white rounded shape and the white disc Build UI Art draws, which the theme tints.</summary>
        private static HashSet<string> WhiteShapePaths()
        {
            var paths = UiArtCommand.Paths(UiArtCommand.DefaultFolders);
            return new HashSet<string> { paths.RoundedShape, paths.CircleShape, paths.ChevronGlyph };
        }

        /// <summary>
        /// Module 50's corner part: <paramref name="part"/> is anchored and
        /// pivoted at its parent's top right, inside it, and saved hidden.
        /// </summary>
        private static void AssertAtTopRightSavedHidden(GameObject part, string owner)
        {
            var rect = (RectTransform)part.transform;

            Assert.AreEqual(Vector2.one, rect.anchorMin, $"{owner}'s {part.name} is anchored at the top right");
            Assert.AreEqual(Vector2.one, rect.anchorMax, $"{owner}'s {part.name} is anchored at the top right");
            Assert.AreEqual(Vector2.one, rect.pivot, $"{owner}'s {part.name} is pivoted at the top right");
            Assert.That(rect.anchoredPosition.x, Is.LessThanOrEqualTo(0f), $"{owner}'s {part.name} stays inside on the right");
            Assert.That(rect.anchoredPosition.y, Is.LessThanOrEqualTo(0f), $"{owner}'s {part.name} stays inside at the top");
            Assert.IsFalse(part.activeSelf, $"{owner}'s {part.name} is saved hidden");
        }

        /// <summary>What a Store card shows: the badge and its count, the pill and its text, whether the buy button and the lock show, and the icon's opacity.</summary>
        private static (bool isCountShown, string countText, bool isStatusShown, string statusText, bool isBuyShown, bool isLockShown, float iconAlpha)
            LookOf(StoreItemCard card)
        {
            using (var serialized = new SerializedObject(card))
            {
                return (
                    Reference<GameObject>(serialized, "countBadge").activeSelf,
                    Label(serialized, "countLabel").text,
                    Reference<GameObject>(serialized, "statusPill").activeSelf,
                    Label(serialized, "statusLabel").text,
                    Reference<Button>(serialized, "buyButton").gameObject.activeSelf,
                    Reference<GameObject>(serialized, "lockIcon").activeSelf,
                    Reference<Image>(serialized, "icon").color.a);
            }
        }

        private static void AssertEveryReferenceAssigned(Object component, int expectedFields)
        {
            var checkedFields = 0;
            var unassigned = new List<string>();

            using (var serialized = new SerializedObject(component))
            {
                var property = serialized.GetIterator();
                for (var enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script")
                    {
                        continue;
                    }

                    checkedFields++;
                    if (property.objectReferenceValue == null)
                    {
                        unassigned.Add(property.name);
                    }
                }
            }

            var label = $"{component.GetType().Name} on '{component.name}'";
            CollectionAssert.IsEmpty(unassigned, $"{label}: unassigned fields");
            Assert.AreEqual(expectedFields, checkedFields, $"{label}: every reference field is checked");
        }

        private GameObject LoadBuilt(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{name}.prefab");
            Assert.IsNotNull(prefab, $"the built {name}");
            return prefab;
        }

        /// <summary>The path of <paramref name="child"/> under <paramref name="root"/>, as <see cref="Transform.Find"/> takes it.</summary>
        private static string PathUnder(Transform root, Transform child)
        {
            var names = new List<string>();
            for (var current = child; current != root; current = current.parent)
            {
                Assert.IsNotNull(current, $"{child.name} is under {root.name}");
                names.Add(current.name);
            }

            names.Reverse();
            return string.Join("/", names);
        }

        private static string SourcePath(Component nested)
        {
            Assert.IsNotNull(nested);
            return AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(nested.gameObject));
        }
    }
}
