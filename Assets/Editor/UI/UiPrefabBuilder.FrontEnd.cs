using GateRush.Editor;
using GateRush.Meta;
using GateRush.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// The front end's parts as Module 50 draws them: the Top Bar, the Tab
    /// Bar and the Home Page, built here since pass 2, the streak panel and
    /// its markers, the Store with its cards, the Ranks page with its podium,
    /// tray and fixed row, and the level's Gold Packs overlay with the new
    /// cards.
    /// </summary>
    /// <remarks>
    /// <para>Every measure is in units of the 1080 x 1920 reference canvas at
    /// scale 1, read from the Module 50 design images. The canvas scales by
    /// Expand, so it is never narrower than 1080 or shorter than 1920: each
    /// page, the top bar and the tabs keep to one centred 1080-wide column,
    /// and only the tab bar's band and the painting take the full width. On a
    /// tall screen the Home sky and the Ranks list take the extra height.</para>
    /// <para>A surface with a shadow margin (the card, the tray) is drawn on
    /// a child stretched out by that margin, so its rect is the surface's own
    /// face and lip.</para>
    /// </remarks>
    public static partial class UiPrefabBuilder
    {
        // The column every page and bar keeps to on a wider canvas.
        private const float ColumnWidth = 1080f;

        // The bars' heights: the pages lie between them.
        private const float TopBarHeight = 160f;
        private const float TabBarHeight = 220f;

        // A sliced shape drawn at its own scale: a pixel to a canvas unit.
        private const float OwnScale = 1f;

        // The reference canvas's height (Level.unity's Canvas Scaler), and
        // the page between the bars on it.
        private const float ReferenceCanvasHeight = 1920f;
        private const float ReferencePageHeight = ReferenceCanvasHeight - TopBarHeight - TabBarHeight;

        // Top Bar: the avatar and the cog at the sides, each on the theme's
        // square icon button, the gold and the lives pills between, all
        // centred on the pills' middle line. The avatar fills most of its
        // face; the cog is a glyph sized as the HUD's.
        private const float BarSideInset = 36f;
        private const float BarButtonSize = UiArtRecipe.IconButtonPixels;
        private const float BarAvatarSize = 112f;
        private const float BarPillTop = 58f;
        private const float BarPillHeight = 88f;
        private const float GoldPillLeft = 204f;
        private const float GoldPillWidth = 290f;
        private const float LivesPillLeft = 546f;
        private const float LivesPillWidth = 300f;
        private const float BarIconHeight = 92f;
        private const float CoinOverhang = 20f;
        private const float HeartOverhang = 22f;
        private const float PlusDiscInset = 12f;
        private const float PlusGlyphHeight = 30f;
        private const float PillTextGap = 6f;
        // Both pills' numbers, the gold and the lives status, at one size.
        private const float BarPillFontSize = 44f;
        private const float BarPillMinFontSize = 34f;
        private const int LivesCountPlaceholder = 5;

        // Tab Bar: three tabs a third of the column wide; the selected one
        // raised on a tile that stands above the band.
        private const float TabWidth = ColumnWidth / 3f;
        private const float TabIdleIconTop = 30f;
        private const float TabIdleIconHeight = 108f;
        private const float TabIdleLabelTop = 144f;
        private const float TabLabelHeight = 44f;
        private const float TabIdleFontSize = 36f;
        private const float TabTileWidth = 229f;
        private const float TabTileHeight = 224f;
        private const float TabTileRise = 44f;
        private const float TabTileIconTop = 24f;
        private const float TabTileIconHeight = 128f;
        private const float TabTileLabelTop = 172f;
        private const float TabTileFontSize = 40f;
        private const string HomeTabText = "Home";

        // Home Page, from the page's top (the top bar's foot): the streak
        // panel, the sky with the logo, and Play above the tab bar.
        private const float StreakPanelTop = 54f;
        private const float StreakPanelWidth = ColumnWidth - 2f * BarSideInset;
        private const float StreakPanelHeight = 196f;
        private const float PlayWidth = 620f;
        private const float PlayHeight = 209f;
        private const float PlayBottom = 71f;
        private const float PlayFontSize = 88f;

        // The logo's block: the outline above the first line's capitals, the
        // two lines, and the drop and the outline below the second.
        private const float LogoHeight =
            LogoFont.OutlineReach + LogoFont.CapHeight + LogoFont.LineDistance + LogoFont.DropDistance + LogoFont.OutlineReach;
        private const float LogoFirstBaseline = LogoFont.OutlineReach + LogoFont.CapHeight;
        private const float SkyTop = StreakPanelTop + StreakPanelHeight;
        private const float SkyBottom = PlayBottom + PlayHeight;

        // Streak panel, from its own top-left: the fire and the count, the
        // track, and the markers on it with their wins below. The markers'
        // places come from StreakProgress.Places: the first at
        // StreakFirstMarkerLeft, the next a pitch on, the last at
        // StreakLastMarkerRight from the panel's right, so the design's three
        // stand at 400, 600 and 890; never closer than their rings and a gap.
        private const float StreakFaceMiddle = (StreakPanelHeight - UiArtRecipe.CardLipPixels) / 2f;
        private const float StreakFireLeft = 24f;
        private const float StreakFireHeight = 118f;
        private const float StreakCountCentre = 173f;
        private const float StreakCountBoxWidth = 2f * (StreakTrackLeft - StreakCountCentre - PillTextGap);
        private const float StreakPanelCountFontSize = 74f;
        private const float StreakPanelCountMinFontSize = 48f;
        private const float StreakTrackLeft = 240f;
        private const float StreakTrackRight = 80f;
        private const float StreakTrackMiddle = 66f;
        private const float StreakTrackHeight = 30f;
        private const float StreakFirstMarkerLeft = 400f;
        private const float StreakLastMarkerRight = 118f;
        private const float StreakMarkerPitch = 200f;
        private const float MarkerGap = 12f;
        private const float MarkerDiameter = 92f;
        private const float MarkerRingWidth = 6f;
        private const float MarkerRingDiameter = MarkerDiameter + 2f * MarkerRingWidth;
        private const float MarkerClearance = MarkerRingDiameter + MarkerGap;
        private const float StreakMarkersInset = StreakLastMarkerRight - StreakTrackRight;
        private const float StreakFirstMarkerPlace = StreakFirstMarkerLeft - StreakTrackLeft;
        private const float MarkerIconHeight = 56f;
        private const float MarkerTickSize = 40f;
        private const float MarkerTickGlyphHeight = 26f;
        private const float MarkerTickOffset = 34f;
        private const float MarkerWinsDrop = 80f;
        private const float MarkerWinsWidth = 120f;
        private const float MarkerWinsHeight = 40f;
        private const float MarkerWinsFontSize = 32f;

        // Store: the card, its light panel, its picture and its button.
        private const float StoreCardWidth = 320f;
        private const float StoreCardHeight = 441f;
        private const float StoreCardGap = 24f;
        private const float CardPanelInset = 18f;
        private const float CardPanelHeight = 285f;
        private const float CardPictureTop = 30f;
        private const float CardPictureHeight = 160f;

        // The 4,000 pack's three piles as a pyramid in the picture area: the
        // side ones lower and smaller, the middle one taller, standing on the
        // area's foot, drawn last so it stands in front; the side ones keep
        // more than 10 clear of the panel's sides.
        private const float CardPileSideOffset = 64f;
        private const float CardPileSideHeight = 120f;
        private const float CardPileSideFoot = 180f;
        private const float CardPileMiddleHeight = 150f;
        private const float CardPileMiddleFoot = CardPictureTop + CardPictureHeight;
        private const float CardTextTop = 205f;
        private const float CardTextHeight = 70f;
        private const float CardAmountFontSize = 56f;
        private const float CardJokerNameFontSize = 48f;
        private const float CardButtonTop = 320f;
        private const float CardButtonHeight = 99f;
        private const float CardPillTop = 327f;
        private const float CardPillHeight = 85f;
        private const float CardPriceFontSize = 48f;
        private const float CardStatusFontSize = 44f;
        private const float CardCoinHeight = 52f;
        private const float CardBadgeSize = 64f;
        private const float CardBadgeInset = 8f;
        private const float CardBadgeFontSize = 40f;
        private const float CardLockHeight = 70f;
        private const float CardLockInset = 12f;
        private const float TagWidth = 225f;
        private const float TagHeight = 58f;
        private const float TagFontSize = 32f;
        private const float LivesCardHeight = 158f;
        private const float LivesHeartLeft = 33f;
        private const float LivesHeartHeight = 116f;
        private const float LivesNameGap = 24f;
        private const float LivesNameFontSize = 52f;
        private const float LivesButtonRight = 24f;
        private const float LivesButtonWidth = 283f;
        private const float LivesButtonHeight = 89f;

        // Store page, from the page's top: one column that fits the page at
        // the reference, so it never scrolls there.
        private const float StoreContentHeight = ReferencePageHeight;
        private const float StoreHeaderLeft = 46f;
        private const float StoreHeaderHeight = 90f;
        private const float StoreHeaderFontSize = 60f;
        private const float GoldHeaderTop = 45f;
        private const float GoldRowTop = 154f;
        private const float JokersHeaderTop = 625f;
        private const float JokerRowTop = 734f;
        private const float LivesHeaderTop = 1205f;
        private const float LivesCardTop = 1309f;

        // The test store line: between the lives card's foot and the page's,
        // clear of the Store tab's raised tile by StoreNoteTileClearance on
        // both sides, so it keeps clear of the tile at any screen height.
        private const float StoreNoteHeight = 44f;
        private const float StoreNoteFontSize = 28f;
        private const float StoreNoteMinFontSize = 22f;
        private const float StoreNoteTileClearance = 8f;
        private const float StoreNoteMiddle = (LivesCardTop + LivesCardHeight + StoreContentHeight) / 2f;
        private const float StoreNoteSideInset = TabWidth / 2f + TabTileWidth / 2f + StoreNoteTileClearance;

        // Ranks page, from the page's top: the title and the note, the
        // podium, and the tray to the page's foot.
        private const float RanksTitleTop = 40f;
        private const float RanksTitleHeight = 110f;
        private const float RanksTitleFontSize = 90f;
        private const float RanksNoteTop = 135f;
        private const float RanksNoteHeight = 50f;
        private const float RanksNoteFontSize = 40f;
        private const float PodiumWidth = 320f;
        private const float FirstPlaceLeft = 380f;
        private const float SecondPlaceLeft = 40f;
        private const float ThirdPlaceLeft = 720f;
        private const float FirstPlaceTop = 343f;
        private const float SecondPlaceTop = 409f;
        private const float ThirdPlaceTop = 433f;
        private const float PodiumAvatarSize = 165f;
        private const float PodiumAvatarRise = 30f;
        private const float PodiumRingWidth = 9f;
        private const float PodiumMedalSize = 82f;
        private const float PodiumMedalOffset = 58f;
        private const float PodiumNameMiddle = 88f;
        private const float PodiumScoreMiddle = 136f;
        private const float PodiumTextWidth = 300f;
        private const float PodiumTextHeight = 50f;
        private const float PodiumNameFontSize = 36f;
        private const float PodiumNameMinFontSize = 26f;
        private const float PodiumScoreFontSize = 40f;
        private const float PodiumCoinHeight = 44f;
        private const string PodiumScoreColorHex = "#FFE27A";
        private const float RanksTrayTop = 606f;
        private const float RanksTrayBottom = 5f;
        private const float TrayInnerInset = 26f;
        private const float RanksRowHeight = 128f;
        private const float RanksRowGap = 16f;
        private const float PlayerRowBottom = TrayInnerInset + TrayArt.LipPixels;
        private const float ListFootWithPlayer = PlayerRowBottom + RanksRowHeight + RanksRowGap;
        private const float ListFootAlone = TrayArt.LipPixels;
        private static readonly Vector2Int RanksScrollEdge = new Vector2Int(0, (int)TrayInnerInset);

        // A Ranks row, from its left: the rank over its medal, the avatar,
        // the name, and the coin and the score at its right.
        private const float RanksRowWidth = ColumnWidth - 2f * BarSideInset - 2f * TrayInnerInset;
        private const float RowRankMiddle = 58f;
        private const float RanksRowRankFontSize = 48f;
        private const float RowMedalDiameter = 76f;
        private const float RowAvatarMiddle = 166f;
        private const float RowAvatarDiameter = 96f;
        private const float RowNameStart = 240f;
        private const float RowNameEnd = 716f;
        private const float RowNameMaxFontSize = 44f;
        private const float RowNameMinFontSize = 34f;
        private const float RowCoinStart = 728f;
        private const float RowCoinDiameter = 58f;
        private const float RowScoreEnd = 32f;
        private const float RowScoreBoxWidth = 129f;
        private const float RowScoreMaxFontSize = 44f;
        private const float RowScoreMinFontSize = 36f;

        // Gold Packs overlay: the Store's cards three in a row, scaled down.
        private const float GoldPacksScale = 0.9f;
        private const float GoldPacksWideWidth = 984f;
        private const float GoldPacksWideHeight = 760f;
        private const float GoldPacksTop = 190f;
        private const float GoldPacksNoteFoot = 40f;
        private const float GoldPacksNoteBoxHeight = 100f;
        private const float GoldPacksNoteInset = 40f;

        // Child objects of the parts built here.
        private const string ColumnName = "Column";
        private const string SurfaceName = "Surface";
        private const string BandName = "Band";
        private const string TabsName = "Tabs";
        private const string TileName = "Tile";
        private const string IdleName = "Idle";
        private const string StoreTabName = "Store Tab";
        private const string HomeTabName = "Home Tab";
        private const string LeaderboardTabName = "Leaderboard Tab";
        private const string ProfileButtonName = "Profile Button";
        private const string BlockName = "Block";
        private const string SettingsName = "Settings";
        private const string GoldPlusName = "Gold Plus";
        private const string LivesPlusName = "Lives Plus";
        private const string LivesCountName = "Lives Count";
        private const string LivesStatusName = "Lives Status";
        private const string PlusName = "Plus";
        private const string SkyName = "Sky";
        private const string LogoName = "Logo";
        private const string PlayButtonName = "Play Button";
        private const string FillAreaName = "Fill Area";
        private const string CollectedName = "Collected";
        private const string AheadName = "Ahead";
        private const string TickName = "Tick";
        private const string PictureName = "Picture";
        private const string PriceName = "Price";
        private const string PodiumName = "Podium";
        private const string FirstPlaceName = "First";
        private const string SecondPlaceName = "Second";
        private const string ThirdPlaceName = "Third";
        private const string TrayName = "Tray";
        private const string PlayerRowName = "Player Row";
        private const string JokersRowName = "Jokers";
        private const string BuyButtonName = "Buy Button";

        // Serialized field names of the components wired here.
        private const string AvatarButtonField = "avatarButton";
        private const string GoldPlusButtonField = "goldPlusButton";
        private const string LivesCountLabelField = "livesCountLabel";
        private const string LivesStatusLabelField = "livesStatusLabel";
        private const string LivesPlusButtonField = "livesPlusButton";
        private const string SettingsButtonField = "settingsButton";
        private const string StoreTabField = "storeTab";
        private const string HomeTabField = "homeTab";
        private const string LeaderboardTabField = "leaderboardTab";
        private const string SelectedLookField = "selectedLook";
        private const string IdleLookField = "idleLook";
        private const string PlayButtonField = "playButton";
        private const string PlayLabelField = "playLabel";
        private const string CollectedLookField = "collectedLook";
        private const string NextLookField = "nextLook";
        private const string AheadLookField = "aheadLook";
        private const string StatusPillField = "statusPill";
        private const string PicturesField = "pictures";
        private const string PodiumField = "podium";
        private const string PlayerRowField = "playerRow";
        private const string ListFootWithPlayerField = "listFootWithPlayer";
        private const string ListFootAloneField = "listFootAlone";
        private const string FirstPlaceField = "firstPlace";
        private const string SecondPlaceField = "secondPlace";
        private const string ThirdPlaceField = "thirdPlace";
        private const string FirstMarkerPlaceField = "firstMarkerPlace";
        private const string MarkerPitchField = "markerPitch";
        private const string MarkerClearanceField = "markerClearance";
        private const string RowSpriteField = "rowSprite";
        private const string HighlightSpriteField = "highlightSprite";

        /// <summary>
        /// The bar over every tab: in the centred column, the avatar on the
        /// theme's square icon button at the left, the gold pill — its own
        /// canvas, which a coin flight lifts (Module 47) — with the coin over
        /// its left end and the green plus at its right, the lives pill with
        /// the heart holding the count over its left end, the status and the
        /// plus, and the white cog on the same square button at the right.
        /// Both buttons' faces are 128 square, their rects holding the shadow
        /// margin. The gold shrinks to fit and is never cut.
        /// </summary>
        private static GameObject BuildTopBar(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var root = CreateRoot(TopBarName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(ColumnWidth, TopBarHeight));
            var column = AddColumnRect(rect);
            var middle = BarPillTop + BarPillHeight / 2f;

            var avatarSprite = sources.AvatarCatalog.SpriteAt(0);
            var avatar = AddIconButton(
                column, sources, ProfileButtonName, avatarSprite, new Vector2(BarAvatarSize, BarAvatarSize), new Vector2(0f, HudFaceCentreRaise));
            PlaceCentreFromTopLeft(avatar, BarSideInset + BarButtonSize / 2f, middle, new Vector2(HudButtonSize, HudButtonSize));
            Record(avatar);
            var avatarButton = Single<Button>(avatar.gameObject, ButtonRoundName);
            var avatarImage = avatar.Find(ButtonRoundIconName).GetComponent<Image>();

            var gold = UiBuilder.CreateRect(GoldLabelName, column);
            PlaceTopLeft(gold, GoldPillLeft, BarPillTop, new Vector2(GoldPillWidth, BarPillHeight));
            AddPillCanvas(gold);
            gold.gameObject.AddComponent<GraphicRaycaster>();
            var goldLabel = AddOverhangPill(
                gold, sources, CoinName, sources.Coin, CoinOverhang, HomeTexts.Gold(GoldPlaceholder, config), BarPillFontSize, BarPillMinFontSize,
                out var goldPlus);
            goldPlus.name = GoldPlusName;

            var lives = UiBuilder.CreateRect(LivesLabelName, column);
            PlaceTopLeft(lives, LivesPillLeft, BarPillTop, new Vector2(LivesPillWidth, BarPillHeight));
            var statusLabel = AddOverhangPill(
                lives, sources, HeartName, sources.Heart, HeartOverhang, config.LivesFullLabel, BarPillFontSize, BarPillMinFontSize,
                out var livesPlus);
            livesPlus.name = LivesPlusName;
            statusLabel.gameObject.name = LivesStatusName;
            var countRect = UiBuilder.CreateRect(LivesCountName, lives.Find(HeartName));
            UiBuilder.Stretch(countRect);
            var countLabel = AddText(countRect, sources, HomeTexts.LivesCount(LivesCountPlaceholder, config), LivesCountFontSize, HudTextColorHex);

            var cog = sources.Themes.CogGlyph;
            var (cogSize, cogCentre) = HudGlyphFit(cog);
            var settings = AddIconButton(column, sources, SettingsName, cog, cogSize, cogCentre);
            PlaceCentreFromTopLeft(settings, ColumnWidth - BarSideInset - BarButtonSize / 2f, middle, new Vector2(HudButtonSize, HudButtonSize));
            Record(settings);
            var settingsButton = Single<Button>(settings.gameObject, ButtonRoundName);

            var bar = root.AddComponent<TopBar>();
            SetReferences(
                bar,
                (AvatarButtonField, avatarButton),
                (AvatarImageField, avatarImage),
                (GoldLabelField, goldLabel),
                (GoldPlusButtonField, goldPlus.GetComponent<Button>()),
                (LivesCountLabelField, countLabel),
                (LivesStatusLabelField, statusLabel),
                (LivesPlusButtonField, livesPlus.GetComponent<Button>()),
                (SettingsButtonField, settingsButton));
            return root;
        }

        /// <summary>
        /// One top bar pill: the theme's deep pill, the
        /// <paramref name="icon"/> <see cref="BarIconHeight"/> high hanging
        /// <paramref name="overhang"/> over its left end, the green plus
        /// button at its right end, and between them the label, centred and
        /// shrinking from <paramref name="fontSize"/> to
        /// <paramref name="minFontSize"/> to fit, never cut. Returns the label.
        /// </summary>
        private static TMP_Text AddOverhangPill(
            RectTransform pill, Sources sources, string iconName, Sprite icon, float overhang, string text, float fontSize, float minFontSize,
            out RectTransform plus)
        {
            AddThemePill(pill, sources, UiColorRole.Deep);

            var iconWidth = BarIconHeight * icon.rect.width / icon.rect.height;
            var iconRect = UiBuilder.CreateRect(iconName, pill);
            UiBuilder.Place(iconRect, new Vector2(AnchorLow, AnchorMid), new Vector2(-overhang, 0f), new Vector2(iconWidth, BarIconHeight));
            UiBuilder.AddIcon(iconRect, icon, ParseColor(OwnColorsHex));

            plus = AddPlusButton(pill, sources);

            var labelRect = UiBuilder.CreateRect(TextName, pill);
            UiBuilder.Stretch(labelRect);
            var plusWidth = ((RectTransform)plus).sizeDelta.x;
            labelRect.offsetMin = new Vector2(iconWidth - overhang + PillTextGap, 0f);
            labelRect.offsetMax = new Vector2(-(PlusDiscInset + plusWidth + PillTextGap), 0f);
            var label = AddText(labelRect, sources, text, fontSize, HudTextColorHex);
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = minFontSize;
            label.overflowMode = TextOverflowModes.Overflow;
            iconRect.SetAsLastSibling();
            return label;
        }

        /// <summary>The green plus disc at a pill's right end, a button of its own with a press, the plus glyph centred on its face.</summary>
        private static RectTransform AddPlusButton(RectTransform pill, Sources sources)
        {
            var disc = sources.Themes.PlusDisc;
            var size = new Vector2(disc.rect.width, disc.rect.height) * (UiArtRecipe.PlusDiscPixels / disc.rect.width);
            var plus = UiBuilder.CreateRect(PlusName, pill);
            UiBuilder.Place(plus, new Vector2(AnchorHigh, AnchorMid), new Vector2(-PlusDiscInset, 0f), size);
            var image = UiBuilder.AddIcon(plus, disc, ParseColor(OwnColorsHex));
            image.raycastTarget = true;
            UiBuilder.AddButton(plus, image);
            AddPressFeedback(plus.gameObject, sources);

            var glyph = UiBuilder.CreateRect(IconName, plus);
            var faceRaise = UiArtRecipe.PlusDiscLipPixels / 2f;
            var (glyphSize, centre) = GlyphBounds.Fit(
                GlyphBounds.Of(sources.Plus), sources.Plus.rect.width / sources.Plus.rect.height, PlusGlyphHeight, new Vector2(0f, faceRaise));
            UiBuilder.Place(glyph, new Vector2(AnchorMid, AnchorMid), centre, glyphSize);
            glyph.pivot = new Vector2(AnchorMid, AnchorMid);
            UiBuilder.AddIcon(glyph, sources.Plus, ParseColor(IconColorHex));
            return plus;
        }

        /// <summary>
        /// The three tabs on the theme's band, which spans the full width:
        /// Store, Home and Ranks in the centred column, each its icon over its
        /// name, raised on the theme's card tile while selected (Module 50).
        /// </summary>
        private static GameObject BuildTabBar(Scene scene, Sources sources)
        {
            var root = CreateRoot(TabBarName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(ColumnWidth, TabBarHeight));

            var band = UiBuilder.CreateRect(BandName, rect);
            UiBuilder.Stretch(band);
            AddSurface(band, sources, ThemeSurface.TabBand, 0, false);

            var tabs = AddColumnRect(rect);
            tabs.name = TabsName;
            var store = BuildTab(tabs, sources, StoreTabName, 0, sources.StoreTabIcon, StoreTitle, false);
            var home = BuildTab(tabs, sources, HomeTabName, 1, sources.HomeTabIcon, HomeTabText, true);
            var ranks = BuildTab(tabs, sources, LeaderboardTabName, 2, sources.RanksTabIcon, sources.Config.RanksTitle, false);
            var bar = root.AddComponent<TabBar>();
            SetReferences(bar, (StoreTabField, store), (HomeTabField, home), (LeaderboardTabField, ranks));
            return root;
        }

        /// <summary>
        /// One tab, the <paramref name="index"/>th third of the column: a
        /// clear pressable area, its idle look and its selected look. Saved
        /// as <see cref="TabBar.ShowSelected"/> leaves it with Home selected.
        /// </summary>
        private static TabButton BuildTab(RectTransform tabs, Sources sources, string name, int index, Sprite icon, string text, bool isSelected)
        {
            var tab = UiBuilder.CreateRect(name, tabs);
            PlaceTopLeft(tab, index * TabWidth, 0f, new Vector2(TabWidth, TabBarHeight));
            var hit = tab.gameObject.AddComponent<Image>();
            hit.color = ParseColor(ViewportColorHex);
            hit.raycastTarget = true;
            var button = UiBuilder.AddButton(tab, hit);
            AddPressFeedback(tab.gameObject, sources);

            var idle = UiBuilder.CreateRect(IdleName, tab);
            UiBuilder.Stretch(idle);
            var idleIcon = AddTabIcon(idle, icon, TabWidth, TabIdleIconTop, TabIdleIconHeight);
            AddTint(idleIcon.gameObject, idleIcon, UiColorRole.IdleTabIcon);
            var idleLabel = AddTabLabel(idle, sources, text, TabWidth, TabIdleLabelTop, TabIdleFontSize);
            AddTint(idleLabel.gameObject, idleLabel, UiColorRole.IdleTabIcon);

            var selected = UiBuilder.CreateRect(SelectedName, tab);
            UiBuilder.Place(selected, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, TabTileRise), new Vector2(TabTileWidth, TabTileHeight));
            selected.pivot = new Vector2(AnchorMid, AnchorMid);
            selected.anchoredPosition = new Vector2(0f, TabTileRise - TabTileHeight / 2f);
            var tile = UiBuilder.CreateRect(TileName, selected);
            UiBuilder.Stretch(tile);
            AddSurface(tile, sources, ThemeSurface.Card, UiArtRecipe.ShadowPadPixels, false);
            AddTabIcon(selected, icon, TabTileWidth, TabTileIconTop, TabTileIconHeight);
            AddTabLabel(selected, sources, text, TabTileWidth, TabTileLabelTop, TabTileFontSize);
            selected.gameObject.SetActive(isSelected);
            idle.gameObject.SetActive(!isSelected);

            var tabButton = tab.gameObject.AddComponent<TabButton>();
            SetReferences(tabButton, (ButtonField, button), (SelectedLookField, selected.gameObject), (IdleLookField, idle.gameObject));
            return tabButton;
        }

        private static Image AddTabIcon(RectTransform look, Sprite icon, float lookWidth, float top, float height)
        {
            var rect = UiBuilder.CreateRect(IconName, look);
            PlaceCentreFromTopLeft(rect, lookWidth / 2f, top + height / 2f, new Vector2(height * icon.rect.width / icon.rect.height, height));
            return UiBuilder.AddIcon(rect, icon, ParseColor(OwnColorsHex));
        }

        private static TMP_Text AddTabLabel(RectTransform look, Sources sources, string text, float lookWidth, float top, float fontSize)
        {
            var rect = UiBuilder.CreateRect(CardNameLabelName, look);
            PlaceCentreFromTopLeft(rect, lookWidth / 2f, top + TabLabelHeight / 2f, new Vector2(lookWidth, TabLabelHeight));
            var label = AddText(rect, sources, text, fontSize, PageTitleColorHex);
            UseOutlinedText(label, sources);
            return label;
        }

        /// <summary>
        /// The Home tab: in the centred column, the streak panel under the top
        /// bar, the logo in the sky, and Play above the tab bar. The sky
        /// stretches with the page and the logo keeps its middle at the same
        /// share of it, so a taller page gives both gaps half the extra height.
        /// </summary>
        private static GameObject BuildHomePage(Scene scene, Sources sources, GameObject streakBarAsset)
        {
            var root = CreateRoot(HomePageName, scene, sources.Layer);
            var column = AddColumnRect((RectTransform)root.transform);

            var streakBar = Nest(streakBarAsset, column);
            PlaceTopLeft(streakBar, BarSideInset, StreakPanelTop, new Vector2(StreakPanelWidth, StreakPanelHeight));
            Record(streakBar);

            var sky = UiBuilder.CreateRect(SkyName, column);
            UiBuilder.Stretch(sky);
            sky.offsetMin = new Vector2(0f, SkyBottom);
            sky.offsetMax = new Vector2(0f, -SkyTop);
            AddLogo(sky, sources);

            var play = Nest(sources.ButtonPrimary, column);
            play.name = PlayButtonName;
            UiBuilder.Place(play, new Vector2(AnchorMid, AnchorLow), new Vector2(0f, PlayBottom), new Vector2(PlayWidth, PlayHeight));
            Record(play);
            Record(play.gameObject);
            var playLabel = SetNestedLabel(play, HomeTexts.PlayLabel(LevelNumberPlaceholder, sources.Config));
            playLabel.fontSize = PlayFontSize;
            Record(playLabel);

            var screen = root.AddComponent<HomeScreen>();
            SetReferences(screen, (PlayButtonField, Single<Button>(play.gameObject, ButtonPrimaryName)), (PlayLabelField, playLabel));
            return root;
        }

        /// <summary>
        /// The logo on <paramref name="sky"/>: "GATE" over "RUSH" in the logo
        /// font with its outline and drop, each line's capitals
        /// <see cref="LogoFont.CapHeight"/> tall, its baseline placed exactly,
        /// and each in its two-colour gradient, whose stops are carried past
        /// the capitals by the glyph quad's padding so the capitals' top and
        /// baseline show the spec's colours.
        /// </summary>
        private static void AddLogo(RectTransform sky, Sources sources)
        {
            var font = sources.LogoFont;
            var fontSize = LogoFont.FontSize(font.faceInfo.capLine, font.faceInfo.pointSize);
            var quadPadding = ShaderUtilities.GetPadding(font.material, false, false) * fontSize / font.faceInfo.pointSize;

            // The logo's middle, from the sky's middle at the reference size.
            var skyHeight = ReferencePageHeight - SkyTop - SkyBottom;
            var logoMiddle = LogoFont.LogoTop + LogoHeight / 2f - SkyTop;
            var logo = UiBuilder.CreateRect(LogoName, sky);
            UiBuilder.PlaceCentered(logo, new Vector2(ColumnWidth, LogoHeight));
            logo.anchoredPosition = new Vector2(0f, skyHeight / 2f - logoMiddle);

            var tops = new[] { LogoFont.FirstLineTopHex, LogoFont.SecondLineTopHex };
            var bottoms = new[] { LogoFont.FirstLineBottomHex, LogoFont.SecondLineBottomHex };
            for (var i = 0; i < LogoFont.Lines.Count; i++)
            {
                var baseline = LogoFirstBaseline + i * LogoFont.LineDistance;
                var line = UiBuilder.CreateRect(LogoFont.Lines[i], logo);
                PlaceCentreFromTopLeft(line, ColumnWidth / 2f, baseline, new Vector2(ColumnWidth, LogoFont.LineDistance));
                var label = UiBuilder.AddLabel(line, font, fontSize, ParseColor(OwnColorsHex), false);
                label.text = LogoFont.Lines[i];
                label.alignment = TextAlignmentOptions.Baseline;
                var (top, bottom) = LogoFont.GradientStops(ParseColor(tops[i]), ParseColor(bottoms[i]), LogoFont.CapHeight, quadPadding);
                label.enableVertexGradient = true;
                label.colorGradient = new VertexGradient(top, top, bottom, bottom);
            }
        }

        /// <summary>
        /// The streak panel on Home: the theme's card, one button that opens
        /// the Win Streak overlay; the fire with the streak beside it in
        /// white; and the deep track with its gold fill and the markers' layer
        /// over it. The fill and the markers span the track from its start to
        /// the last marker's centre; the bar works the markers' places out
        /// from that length and their number, with the first place, the pitch
        /// and the clearance written here.
        /// </summary>
        private static GameObject BuildStreakBar(Scene scene, Sources sources, GameObject markerAsset)
        {
            var config = sources.Config;
            var placeholder = StreakProgress.Of(StreakPlaceholder, PlaceholderStreakRewards());
            var root = CreateRoot(StreakBarName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(StreakPanelWidth, StreakPanelHeight));
            var background = AddSurface(rect, sources, ThemeSurface.Card, UiArtRecipe.ShadowPadPixels, true);
            var button = UiBuilder.AddButton(rect, background);
            AddPressFeedback(root, sources);

            var fire = UiBuilder.CreateRect(FireName, rect);
            var fireWidth = StreakFireHeight * sources.Fire.rect.width / sources.Fire.rect.height;
            PlaceCentreFromTopLeft(fire, StreakFireLeft + fireWidth / 2f, StreakFaceMiddle, new Vector2(fireWidth, StreakFireHeight));
            UiBuilder.AddIcon(fire, sources.Fire, ParseColor(OwnColorsHex));

            var count = UiBuilder.CreateRect(CountName, rect);
            PlaceCentreFromTopLeft(count, StreakCountCentre, StreakFaceMiddle, new Vector2(StreakCountBoxWidth, StreakFireHeight));
            var countLabel = AddText(count, sources, StreakTexts.StreakCount(StreakPlaceholder, config), StreakPanelCountFontSize, PageTitleColorHex);
            countLabel.enableAutoSizing = true;
            countLabel.fontSizeMax = StreakPanelCountFontSize;
            countLabel.fontSizeMin = StreakPanelCountMinFontSize;
            UseOutlinedText(countLabel, sources);

            var track = UiBuilder.CreateRect(TrackName, rect);
            UiBuilder.SetAnchors(track, new Vector2(AnchorLow, AnchorHigh), new Vector2(AnchorHigh, AnchorHigh));
            track.pivot = new Vector2(AnchorMid, AnchorMid);
            track.offsetMin = new Vector2(StreakTrackLeft, -(StreakTrackMiddle + StreakTrackHeight / 2f));
            track.offsetMax = new Vector2(-StreakTrackRight, -(StreakTrackMiddle - StreakTrackHeight / 2f));
            AddThemePill(track, sources, UiColorRole.Deep);

            var fillArea = UiBuilder.CreateRect(FillAreaName, track);
            UiBuilder.Stretch(fillArea);
            fillArea.offsetMax = new Vector2(-StreakMarkersInset, 0f);
            var markersLength = StreakPanelWidth - StreakLastMarkerRight - StreakTrackLeft;
            var places = StreakProgress.Places(
                PlaceholderStreakRewards().Length, markersLength, StreakFirstMarkerPlace, StreakMarkerPitch, MarkerClearance);
            var fill = UiBuilder.CreateRect(FillName, fillArea);
            UiBuilder.SetAnchors(fill, new Vector2(AnchorLow, AnchorLow), new Vector2(placeholder.FillLength(places) / markersLength, AnchorHigh));
            AddSliced(fill, sources.Themes.GoldFill, OwnColorsHex, OwnScale);

            var markers = UiBuilder.CreateRect(MarkersName, track);
            UiBuilder.Stretch(markers);
            markers.offsetMax = new Vector2(-StreakMarkersInset, 0f);

            var bar = root.AddComponent<StreakBar>();
            SetReferences(
                bar,
                (ButtonField, button),
                (StreakLabelField, countLabel),
                (FillField, fill),
                (MarkersField, markers),
                (MarkerPrefabField, Single<StreakMarker>(markerAsset, StreakMarkerName)));
            SetFloat(bar, FirstMarkerPlaceField, StreakFirstMarkerPlace);
            SetFloat(bar, MarkerPitchField, StreakMarkerPitch);
            SetFloat(bar, MarkerClearanceField, MarkerClearance);
            return root;
        }

        /// <summary>
        /// One reward's marker, centred on the track: its three looks — the
        /// green disc with the tick badge at its top right once collected,
        /// the gold disc in a white ring for the next, the theme's deep disc
        /// in a ring of its high for one further ahead, both rings
        /// <see cref="MarkerRingWidth"/> wide — the joker's icon over them, and
        /// the wins in white under the disc. Saved in the next reward's look.
        /// </summary>
        private static GameObject BuildStreakMarker(Scene scene, Sources sources)
        {
            var themes = sources.Themes;
            var root = CreateRoot(StreakMarkerName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(MarkerDiameter, MarkerDiameter));

            var collected = AddMarkerLook(rect, CollectedName);
            AddDisc(collected, sources, DiscName, MarkerDiameter, Vector2.zero, themes.GreenTop);
            var tick = AddDisc(collected, sources, TickName, MarkerTickSize, new Vector2(MarkerTickOffset, MarkerTickOffset), ParseColor(PanelColorHex));
            var glyph = UiBuilder.CreateRect(CheckName, tick);
            var (glyphSize, glyphCentre) = GlyphBounds.Fit(
                GlyphBounds.Of(sources.Check), sources.Check.rect.width / sources.Check.rect.height, MarkerTickGlyphHeight, Vector2.zero);
            UiBuilder.Place(glyph, new Vector2(AnchorMid, AnchorMid), glyphCentre, glyphSize);
            glyph.pivot = new Vector2(AnchorMid, AnchorMid);
            UiBuilder.AddIcon(glyph, sources.Check, ParseColor(OwnColorsHex));

            var next = AddMarkerLook(rect, NextName);
            AddDisc(next, sources, RingName, MarkerRingDiameter, Vector2.zero, ParseColor(PanelColorHex));
            AddDisc(next, sources, DiscName, MarkerDiameter, Vector2.zero, themes.GoldTop);

            var ahead = AddMarkerLook(rect, AheadName);
            var aheadRing = AddDisc(ahead, sources, RingName, MarkerRingDiameter, Vector2.zero, ParseColor(PanelColorHex));
            AddTint(aheadRing.gameObject, aheadRing.GetComponent<Image>(), UiColorRole.High);
            var aheadDisc = AddDisc(ahead, sources, DiscName, MarkerDiameter, Vector2.zero, ParseColor(PanelColorHex));
            AddTint(aheadDisc.gameObject, aheadDisc.GetComponent<Image>(), UiColorRole.Deep);

            var icon = UiBuilder.CreateRect(IconName, rect);
            UiBuilder.PlaceCentered(icon, new Vector2(MarkerIconHeight, MarkerIconHeight));
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(JokerKind.Rocket), ParseColor(OwnColorsHex));

            var wins = UiBuilder.CreateRect(WinsName, rect);
            UiBuilder.Place(wins, new Vector2(AnchorMid, AnchorMid), new Vector2(0f, -MarkerWinsDrop), new Vector2(MarkerWinsWidth, MarkerWinsHeight));
            wins.pivot = new Vector2(AnchorMid, AnchorMid);
            var winsLabel = AddText(wins, sources, StreakTexts.MarkerWins(PlaceholderRocketWins, sources.Config), MarkerWinsFontSize, PageTitleColorHex);
            UseOutlinedText(winsLabel, sources);

            collected.gameObject.SetActive(false);
            ahead.gameObject.SetActive(false);

            var marker = root.AddComponent<StreakMarker>();
            SetReferences(
                marker,
                (IconField, iconImage),
                (WinsLabelField, winsLabel),
                (CollectedLookField, collected.gameObject),
                (NextLookField, next.gameObject),
                (AheadLookField, ahead.gameObject));
            return root;
        }

        private static RectTransform AddMarkerLook(RectTransform marker, string name)
        {
            var look = UiBuilder.CreateRect(name, marker);
            UiBuilder.Stretch(look);
            return look;
        }

        /// <summary>A disc <paramref name="diameter"/> across, its centre at <paramref name="centre"/> from its parent's, in <paramref name="color"/>.</summary>
        private static RectTransform AddDisc(RectTransform parent, Sources sources, string name, float diameter, Vector2 centre, Color color)
        {
            var disc = UiBuilder.CreateRect(name, parent);
            UiBuilder.Place(disc, new Vector2(AnchorMid, AnchorMid), centre, new Vector2(diameter, diameter));
            disc.pivot = new Vector2(AnchorMid, AnchorMid);
            UiBuilder.AddIcon(disc, sources.CircleShape, color);
            return disc;
        }

        /// <summary>
        /// One gold pack's card: the theme's card, the light panel with the
        /// picture of the pack's place — the coin, the pile, three piles as a
        /// pyramid —
        /// and the amount in ink, the green price button under it, and the
        /// gold tag on the card's top edge.
        /// </summary>
        private static GameObject BuildGoldPackCard(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var root = CreateRoot(GoldPackCardName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            var panel = AddStoreCard(rect, sources);

            var coin = AddPicture(panel, sources.Coin, 0f, CardPictureTop + CardPictureHeight, CardPictureHeight);
            var pile = AddPicture(panel, sources.CoinStack, 0f, CardPictureTop + CardPictureHeight, CardPictureHeight);
            var piles = UiBuilder.CreateRect(PictureName, panel);
            UiBuilder.Stretch(piles);
            AddPicture(piles, sources.CoinStack, -CardPileSideOffset, CardPileSideFoot, CardPileSideHeight);
            AddPicture(piles, sources.CoinStack, CardPileSideOffset, CardPileSideFoot, CardPileSideHeight);
            AddPicture(piles, sources.CoinStack, 0f, CardPileMiddleFoot, CardPileMiddleHeight);
            pile.SetActive(false);
            piles.gameObject.SetActive(false);

            var amountRect = UiBuilder.CreateRect(AmountName, panel);
            PlaceTopLeft(amountRect, 0f, CardTextTop, new Vector2(StoreCardWidth - 2f * CardPanelInset, CardTextHeight));
            var amount = AddInkText(amountRect, sources, StoreTexts.GoldAmount(GoldPlaceholder, config), CardAmountFontSize);

            var (buttonRect, button, raise) = AddGreenButton(
                rect, sources, BuyButtonName, new Vector2(CardPanelInset, CardButtonTop), new Vector2(StoreCardWidth - 2f * CardPanelInset, CardButtonHeight));
            var priceRect = UiBuilder.CreateRect(PriceName, buttonRect);
            UiBuilder.Stretch(priceRect);
            priceRect.anchoredPosition = new Vector2(0f, raise);
            var priceLabel = AddText(priceRect, sources, PriceTextPlaceholder, CardPriceFontSize, HudTextColorHex);

            var ribbon = UiBuilder.CreateRect(RibbonName, rect);
            UiBuilder.Place(ribbon, new Vector2(AnchorMid, AnchorHigh), Vector2.zero, new Vector2(TagWidth, TagHeight));
            ribbon.pivot = new Vector2(AnchorMid, AnchorMid);
            AddSliced(ribbon, sources.Themes.GoldTag, OwnColorsHex, OwnScale);
            var ribbonLabelRect = UiBuilder.CreateRect(RibbonLabelName, ribbon);
            UiBuilder.Stretch(ribbonLabelRect);
            ribbonLabelRect.anchoredPosition = new Vector2(0f, UiArtRecipe.TagLipPixels / 2f);
            var ribbonLabel = AddText(ribbonLabelRect, sources, config.RibbonFor(ProductIdPlaceholder) ?? RibbonPlaceholder, TagFontSize, OwnColorsHex);
            ribbonLabel.color = sources.Themes.TagText;

            var card = root.AddComponent<GoldPackCard>();
            SetReferences(
                card,
                (AmountLabelField, amount),
                (RibbonField, ribbon.gameObject),
                (RibbonLabelField, ribbonLabel),
                (BuyButtonField, button),
                (PriceLabelField, priceLabel));
            SetObjectArray(card, PicturesField, coin, pile, piles.gameObject);
            return root;
        }

        /// <summary>
        /// A Store card's frame on <paramref name="card"/>, 320 by 441 with
        /// its layout size: the theme's card, and the light panel inset on
        /// it. Returns the panel.
        /// </summary>
        private static RectTransform AddStoreCard(RectTransform card, Sources sources)
        {
            UiBuilder.PlaceCentered(card, new Vector2(StoreCardWidth, StoreCardHeight));
            AddSurface(card, sources, ThemeSurface.Card, UiArtRecipe.ShadowPadPixels, false);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = StoreCardWidth;
            element.preferredHeight = StoreCardHeight;

            var panel = UiBuilder.CreateRect(PanelName, card);
            PlaceTopLeft(panel, CardPanelInset, CardPanelInset, new Vector2(StoreCardWidth - 2f * CardPanelInset, CardPanelHeight));
            AddSliced(panel, sources.Themes.LightPanel, OwnColorsHex, OwnScale);
            return panel;
        }

        /// <summary>
        /// A picture in a card's panel, <paramref name="height"/> high at its
        /// own aspect, its middle <paramref name="x"/> from the panel's and
        /// its foot <paramref name="foot"/> down from the panel's top.
        /// </summary>
        private static GameObject AddPicture(RectTransform panel, Sprite sprite, float x, float foot, float height)
        {
            var picture = UiBuilder.CreateRect(PictureName, panel);
            var width = height * sprite.rect.width / sprite.rect.height;
            PlaceCentreFromTopLeft(picture, (StoreCardWidth - 2f * CardPanelInset) / 2f + x, foot - height / 2f, new Vector2(width, height));
            UiBuilder.AddIcon(picture, sprite, ParseColor(OwnColorsHex));
            return picture.gameObject;
        }

        /// <summary>
        /// A Store card bought for gold: a joker's card — the picture and
        /// the name in ink on the panel, the count badge and the padlock at
        /// its top right — or the lives card, wide, with the heart and its
        /// name on the card. Both have the green price button, the coin and
        /// the price centred together on its face, and the deep pill in its
        /// place for the locked level or the status.
        /// </summary>
        private static StoreItemCard BuildItemCard(RectTransform parent, Sources sources, string name, Sprite icon, string title, bool isWide)
        {
            var config = sources.Config;
            var card = UiBuilder.CreateRect(name, parent);
            Image iconImage;
            RectTransform corner;
            Vector2 buttonTopLeft;
            Vector2 buttonSize;
            if (isWide)
            {
                var size = new Vector2(StreakPanelWidth, LivesCardHeight);
                UiBuilder.PlaceCentered(card, size);
                AddSurface(card, sources, ThemeSurface.Card, UiArtRecipe.ShadowPadPixels, false);
                var faceMiddle = (LivesCardHeight - UiArtRecipe.CardLipPixels) / 2f;
                var heart = UiBuilder.CreateRect(IconName, card);
                var heartWidth = LivesHeartHeight * icon.rect.width / icon.rect.height;
                PlaceCentreFromTopLeft(heart, LivesHeartLeft + heartWidth / 2f, faceMiddle, new Vector2(heartWidth, LivesHeartHeight));
                iconImage = UiBuilder.AddIcon(heart, icon, ParseColor(OwnColorsHex));
                corner = heart;

                // The name starts the gap past the heart's drawn shape, not
                // past its rect, whatever margin its file leaves.
                var heartDrawnRight = LivesHeartLeft + GlyphBounds.Of(icon).xMax * heartWidth;
                var nameRect = UiBuilder.CreateRect(CardNameLabelName, card);
                UiBuilder.Stretch(nameRect);
                nameRect.offsetMin = new Vector2(heartDrawnRight + LivesNameGap, UiArtRecipe.CardLipPixels);
                nameRect.offsetMax = new Vector2(-(LivesButtonRight + LivesButtonWidth), 0f);
                var nameLabel = AddText(nameRect, sources, title, LivesNameFontSize, PageTitleColorHex);
                nameLabel.alignment = TextAlignmentOptions.MidlineLeft;

                buttonSize = new Vector2(LivesButtonWidth, LivesButtonHeight);
                buttonTopLeft = new Vector2(size.x - LivesButtonRight - LivesButtonWidth, faceMiddle - LivesButtonHeight / 2f);
            }
            else
            {
                var panel = AddStoreCard(card, sources);
                var picture = UiBuilder.CreateRect(IconName, panel);
                PlaceCentreFromTopLeft(
                    picture, (StoreCardWidth - 2f * CardPanelInset) / 2f, CardPictureTop + CardPictureHeight / 2f,
                    new Vector2(CardPictureHeight, CardPictureHeight));
                iconImage = UiBuilder.AddIcon(picture, icon, ParseColor(OwnColorsHex));
                corner = panel;

                var nameRect = UiBuilder.CreateRect(CardNameLabelName, panel);
                PlaceTopLeft(nameRect, 0f, CardTextTop, new Vector2(StoreCardWidth - 2f * CardPanelInset, CardTextHeight));
                AddInkText(nameRect, sources, title, CardJokerNameFontSize);

                buttonSize = new Vector2(StoreCardWidth - 2f * CardPanelInset, CardButtonHeight);
                buttonTopLeft = new Vector2(CardPanelInset, CardButtonTop);
            }

            var lockIcon = UiBuilder.CreateRect(LockName, corner);
            var lockWidth = CardLockHeight * sources.Lock.rect.width / sources.Lock.rect.height;
            UiBuilder.Place(lockIcon, new Vector2(AnchorHigh, AnchorHigh), new Vector2(-CardLockInset, -CardLockInset), new Vector2(lockWidth, CardLockHeight));
            UiBuilder.AddIcon(lockIcon, sources.Lock, ParseColor(OwnColorsHex));
            lockIcon.gameObject.SetActive(false);

            var badge = UiBuilder.CreateRect(BadgeName, corner);
            UiBuilder.Place(badge, new Vector2(AnchorHigh, AnchorHigh), new Vector2(-CardBadgeInset, -CardBadgeInset), new Vector2(CardBadgeSize, CardBadgeSize));
            var badgeImage = UiBuilder.AddIcon(badge, sources.CircleShape, ParseColor(PanelColorHex));
            AddTint(badge.gameObject, badgeImage, UiColorRole.Ink);
            var badgeCount = UiBuilder.CreateRect(CountName, badge);
            UiBuilder.Stretch(badgeCount);
            var countLabel = AddText(badgeCount, sources, StoreTexts.JokerCount(CountPlaceholder, config), CardBadgeFontSize, HudTextColorHex);
            badge.gameObject.SetActive(!isWide);

            var (buttonRect, button, raise) = AddGreenButton(card, sources, BuyButtonName, buttonTopLeft, buttonSize);
            var coin = AddGroupIcon(buttonRect, CoinName, sources.Coin, CardCoinHeight);
            coin.anchoredPosition = new Vector2(coin.anchoredPosition.x, raise);
            var priceRect = AddGroupLabelRect(buttonRect, PriceName);
            priceRect.anchoredPosition = new Vector2(0f, raise);
            var priceLabel = AddText(priceRect, sources, StoreTexts.GoldPrice(PricePlaceholder, config), CardPriceFontSize, HudTextColorHex);
            AddPillGroup(buttonRect, coin, priceLabel, 0f, false, false);

            var pill = UiBuilder.CreateRect(StatusName, card);
            var pillHeight = isWide ? LivesButtonHeight : CardPillHeight;
            var pillTop = isWide ? buttonTopLeft.y : CardPillTop;
            PlaceTopLeft(pill, buttonTopLeft.x, pillTop, new Vector2(buttonSize.x, pillHeight));
            AddThemePill(pill, sources, UiColorRole.Deep);
            var statusRect = UiBuilder.CreateRect(TextName, pill);
            UiBuilder.Stretch(statusRect);
            var statusLabel = AddText(
                statusRect, sources, isWide ? config.LivesFullLabel : StoreTexts.UnlocksAt(LevelNumberPlaceholder, config), CardStatusFontSize,
                HudTextColorHex);
            pill.gameObject.SetActive(false);

            var component = card.gameObject.AddComponent<StoreItemCard>();
            SetReferences(
                component,
                (IconField, iconImage),
                (LockIconField, lockIcon.gameObject),
                (CountBadgeField, badge.gameObject),
                (CountLabelField, countLabel),
                (BuyButtonField, button),
                (PriceLabelField, priceLabel),
                (StatusPillField, pill.gameObject),
                (StatusLabelField, statusLabel));
            return component;
        }

        /// <summary>
        /// The Store tab: in the centred column, a scroll view whose content
        /// is the page's own height at the reference, so it fits without
        /// moving — clamped, so a content no taller than the view stays put —
        /// holding the Gold header and the packs' row, the Jokers header and
        /// the three joker cards, the Lives header and the lives card, and the
        /// test store line.
        /// </summary>
        private static GameObject BuildStorePage(Scene scene, Sources sources, GameObject goldPackCardAsset)
        {
            var config = sources.Config;
            var root = CreateRoot(StorePageName, scene, sources.Layer);
            var column = AddColumnRect((RectTransform)root.transform);

            var scroll = UiBuilder.CreateRect(ScrollViewName, column);
            UiBuilder.Stretch(scroll);
            var viewport = AddViewport(scroll, HardScrollEdge);
            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, StoreContentHeight);

            var goldHeader = AddStoreHeader(content, sources, GoldHeaderName, config.GoldHeader, GoldHeaderTop);
            var goldPacks = UiBuilder.CreateRect(GoldPacksName, content);
            PlaceTopLeft(goldPacks, BarSideInset, GoldRowTop, new Vector2(StreakPanelWidth, StoreCardHeight));
            AddCardRow(goldPacks);

            var jokersHeader = AddStoreHeader(content, sources, JokersHeaderName, config.JokersHeader, JokersHeaderTop);
            var jokers = UiBuilder.CreateRect(JokersRowName, content);
            PlaceTopLeft(jokers, BarSideInset, JokerRowTop, new Vector2(StreakPanelWidth, StoreCardHeight));
            AddCardRow(jokers);
            var clock = BuildItemCard(jokers, sources, ClockCardName, sources.JokerIcons.IconOf(JokerKind.Clock), config.JokerName(JokerKind.Clock), false);
            var rocket = BuildItemCard(jokers, sources, RocketCardName, sources.JokerIcons.IconOf(JokerKind.Rocket), config.JokerName(JokerKind.Rocket), false);
            var broom = BuildItemCard(jokers, sources, BroomCardName, sources.JokerIcons.IconOf(JokerKind.Broom), config.JokerName(JokerKind.Broom), false);

            var livesHeader = AddStoreHeader(content, sources, LivesHeaderName, config.LivesHeader, LivesHeaderTop);
            var livesCard = BuildItemCard(content, sources, LivesCardName, sources.Heart, RefillLivesText, true);
            var livesRect = (RectTransform)livesCard.transform;
            PlaceTopLeft(livesRect, BarSideInset, LivesCardTop, livesRect.sizeDelta);

            var noteRect = UiBuilder.CreateRect(TestStoreNoteName, content);
            PlaceCentreFromTopLeft(
                noteRect, ColumnWidth / 2f, StoreNoteMiddle, new Vector2(ColumnWidth - 2f * StoreNoteSideInset, StoreNoteHeight));
            var note = AddText(noteRect, sources, config.TestStoreNote, StoreNoteFontSize, PageTitleColorHex);
            note.enableAutoSizing = true;
            note.fontSizeMax = StoreNoteFontSize;
            note.fontSizeMin = StoreNoteMinFontSize;
            UseOutlinedText(note, sources);

            var scrollRect = AddVerticalScroll(scroll, viewport, content);
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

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

        private static TMP_Text AddStoreHeader(RectTransform content, Sources sources, string name, string text, float top)
        {
            var rect = UiBuilder.CreateRect(name, content);
            PlaceTopLeft(rect, StoreHeaderLeft, top, new Vector2(ColumnWidth - 2f * StoreHeaderLeft, StoreHeaderHeight));
            var label = AddText(rect, sources, text, StoreHeaderFontSize, PageTitleColorHex);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            UseOutlinedText(label, sources);
            return label;
        }

        /// <summary>A row of Store cards at their own size, <see cref="StoreCardGap"/> apart and centred.</summary>
        private static void AddCardRow(RectTransform row)
        {
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = StoreCardGap;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        /// <summary>
        /// One row of the Ranks list, the prefab the page creates per entry
        /// and nests once as the player's fixed row: the light panel — the
        /// row swaps it for the highlight's gold gradient on the player's
        /// row — the rank
        /// over its medal, the avatar, the name in ink — shrinking, then
        /// ending in an ellipsis — and the coin and the score at the right,
        /// which shrinks but is never cut. Shown as the fourth rank.
        /// </summary>
        private static GameObject BuildLeaderboardRow(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var root = CreateRoot(LeaderboardRowName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(RanksRowWidth, RanksRowHeight));
            var rowSprite = sources.Themes.LightPanel;
            var background = AddSliced(rect, rowSprite, OwnColorsHex, OwnScale);
            background.color = config.LeaderboardRowColor;
            root.AddComponent<LayoutElement>().preferredHeight = RanksRowHeight;
            var middle = RanksRowHeight / 2f;

            var medal = UiBuilder.CreateRect(MedalName, rect);
            PlaceCentreFromTopLeft(medal, RowRankMiddle, middle, new Vector2(RowMedalDiameter, RowMedalDiameter));
            var medalImage = UiBuilder.AddIcon(medal, sources.GoldMedal, ParseColor(OwnColorsHex));
            medal.gameObject.SetActive(false);

            var rank = UiBuilder.CreateRect(RankName, rect);
            PlaceCentreFromTopLeft(rank, RowRankMiddle, middle, new Vector2(RowMedalDiameter, RanksRowHeight));
            var rankLabel = AddInkText(rank, sources, LeaderboardTexts.Rank(LeaderboardPodium.PlaceCount + 1, config), RanksRowRankFontSize);

            var avatar = UiBuilder.CreateRect(AvatarName, rect);
            PlaceCentreFromTopLeft(avatar, RowAvatarMiddle, middle, new Vector2(RowAvatarDiameter, RowAvatarDiameter));
            var avatarImage = UiBuilder.AddIcon(avatar, sources.AvatarCatalog.SpriteAt(0), ParseColor(OwnColorsHex));

            var nameRect = UiBuilder.CreateRect(CardNameLabelName, rect);
            HorizontalBand(nameRect, RowNameStart, RanksRowWidth - RowNameEnd);
            var nameLabel = AddInkText(nameRect, sources, NamePlaceholder, RowNameMaxFontSize);
            nameLabel.alignment = TextAlignmentOptions.MidlineLeft;
            FitName(nameLabel, RowNameMaxFontSize, RowNameMinFontSize);

            var coin = UiBuilder.CreateRect(CoinName, rect);
            PlaceCentreFromTopLeft(coin, RowCoinStart + RowCoinDiameter / 2f, middle, new Vector2(RowCoinDiameter, RowCoinDiameter));
            UiBuilder.AddIcon(coin, sources.Coin, ParseColor(OwnColorsHex));

            var score = UiBuilder.CreateRect(ScoreName, rect);
            UiBuilder.SetAnchors(score, new Vector2(AnchorHigh, AnchorLow), new Vector2(AnchorHigh, AnchorHigh));
            score.offsetMin = new Vector2(-(RowScoreEnd + RowScoreBoxWidth), 0f);
            score.offsetMax = new Vector2(-RowScoreEnd, 0f);
            var scoreLabel = AddInkText(score, sources, LeaderboardTexts.Score(ScorePlaceholder, config), RowScoreMaxFontSize);
            scoreLabel.alignment = TextAlignmentOptions.MidlineRight;
            scoreLabel.enableAutoSizing = true;
            scoreLabel.fontSizeMax = RowScoreMaxFontSize;
            scoreLabel.fontSizeMin = RowScoreMinFontSize;

            var row = root.AddComponent<LeaderboardRow>();
            SetReferences(
                row,
                (BackgroundField, background),
                (RowSpriteField, rowSprite),
                (HighlightSpriteField, sources.Themes.HighlightRow),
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

        /// <summary>A name's label on one line: it shrinks from <paramref name="max"/> to <paramref name="min"/>, then ends in an ellipsis.</summary>
        private static void FitName(TMP_Text label, float max, float min)
        {
            label.enableAutoSizing = true;
            label.fontSizeMax = max;
            label.fontSizeMin = min;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>
        /// The Ranks tab: in the centred column, the title and the line that
        /// the table is simulated, the podium of the first three, and the
        /// theme's tray to the page's foot holding the list — ranks from the
        /// fourth, without the player — and the player's own row fixed at its
        /// foot. The list's foot moves down to the tray's when the table has
        /// no player. The status line and Retry, saved hidden, are in the
        /// page's middle.
        /// </summary>
        private static GameObject BuildLeaderboardPage(Scene scene, Sources sources, GameObject rowAsset)
        {
            var config = sources.Config;
            var root = CreateRoot(LeaderboardPageName, scene, sources.Layer);
            var column = AddColumnRect((RectTransform)root.transform);

            var title = UiBuilder.CreateRect(TitleName, column);
            PlaceTopLeft(title, 0f, RanksTitleTop, new Vector2(ColumnWidth, RanksTitleHeight));
            UseOutlinedText(AddText(title, sources, config.RanksTitle, RanksTitleFontSize, PageTitleColorHex), sources);

            var note = UiBuilder.CreateRect(NoteName, column);
            PlaceTopLeft(note, BarSideInset, RanksNoteTop, new Vector2(StreakPanelWidth, RanksNoteHeight));
            var noteLabel = AddText(note, sources, config.LeaderboardSimulatedNote, RanksNoteFontSize, PageTitleColorHex);
            noteLabel.enableAutoSizing = true;
            noteLabel.fontSizeMin = LeaderboardNoteMinFontSize;
            noteLabel.fontSizeMax = RanksNoteFontSize;
            UseOutlinedText(noteLabel, sources);

            var podiumRect = UiBuilder.CreateRect(PodiumName, column);
            UiBuilder.Stretch(podiumRect);
            var rings = sources.Themes.PlaceRings;
            var second = BuildPodiumPlace(podiumRect, sources, SecondPlaceName, SecondPlaceLeft, SecondPlaceTop, sources.SilverMedal, rings[1]);
            var first = BuildPodiumPlace(podiumRect, sources, FirstPlaceName, FirstPlaceLeft, FirstPlaceTop, sources.GoldMedal, rings[0]);
            var third = BuildPodiumPlace(podiumRect, sources, ThirdPlaceName, ThirdPlaceLeft, ThirdPlaceTop, sources.BronzeMedal, rings[2]);
            var podium = podiumRect.gameObject.AddComponent<LeaderboardPodium>();
            SetReferences(podium, (FirstPlaceField, first), (SecondPlaceField, second), (ThirdPlaceField, third));

            var tray = UiBuilder.CreateRect(TrayName, column);
            UiBuilder.Stretch(tray);
            tray.offsetMin = new Vector2(BarSideInset, RanksTrayBottom);
            tray.offsetMax = new Vector2(-BarSideInset, -RanksTrayTop);
            AddSurface(tray, sources, ThemeSurface.Tray, UiArtRecipe.ShadowPadPixels, false);

            var scroll = UiBuilder.CreateRect(ScrollViewName, tray);
            UiBuilder.Stretch(scroll);
            scroll.offsetMin = new Vector2(TrayInnerInset, ListFootWithPlayer);
            scroll.offsetMax = new Vector2(-TrayInnerInset, 0f);
            var viewport = AddViewport(scroll, RanksScrollEdge);
            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, 0f);
            var layout = AddColumn(content);
            layout.spacing = RanksRowGap;
            layout.padding = new RectOffset(0, 0, (int)TrayInnerInset, (int)TrayInnerInset);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scrollRect = AddVerticalScroll(scroll, viewport, content);

            var playerRow = Nest(rowAsset, tray);
            playerRow.name = PlayerRowName;
            BottomStretch(playerRow, TrayInnerInset, PlayerRowBottom, RanksRowHeight);
            Record(playerRow);
            Record(playerRow.gameObject);

            var status = UiBuilder.CreateRect(StatusName, column);
            UiBuilder.PlaceCentered(status, new Vector2(LeaderboardStatusWidth, LeaderboardStatusHeight));
            var statusLabel = AddWrappingText(status, sources, config.LeaderboardLoadingText, LeaderboardStatusFontSize, PageTitleColorHex);
            UseOutlinedText(statusLabel, sources);
            status.gameObject.SetActive(false);

            var retry = Nest(sources.ButtonPrimary, column);
            retry.name = RetryName;
            UiBuilder.Place(retry, new Vector2(AnchorMid, AnchorMid), new Vector2(0f, LeaderboardRetryPosY), retry.sizeDelta);
            Record(retry);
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
                (RowPrefabField, Single<LeaderboardRow>(rowAsset, LeaderboardRowName)),
                (PodiumField, podium),
                (PlayerRowField, Single<LeaderboardRow>(playerRow.gameObject, LeaderboardRowName)));
            SetFloat(screen, ListFootWithPlayerField, ListFootWithPlayer);
            SetFloat(screen, ListFootAloneField, ListFootAlone);
            return root;
        }

        /// <summary>
        /// One place of the podium: the theme's card as its block, from
        /// <paramref name="top"/> down under the tray far enough that it meets
        /// the tray's top edge with straight sides (<see cref="PodiumTuck"/>);
        /// the avatar in a ring <see cref="PodiumRingWidth"/> wide in
        /// <paramref name="ringColor"/>, the place's own, standing over the
        /// block's top with <paramref name="medal"/> at its bottom right; and
        /// the name in white and the score in gold beside the coin.
        /// </summary>
        private static LeaderboardPlace BuildPodiumPlace(
            RectTransform podium, Sources sources, string name, float left, float top, Sprite medal, Color ringColor)
        {
            var config = sources.Config;
            var place = UiBuilder.CreateRect(name, podium);
            UiBuilder.Stretch(place);

            var block = UiBuilder.CreateRect(BlockName, place);
            PlaceTopLeft(block, left, top, new Vector2(PodiumWidth, PodiumBlockHeight(top)));
            AddSurface(block, sources, ThemeSurface.Card, UiArtRecipe.ShadowPadPixels, false);

            var avatarMiddle = top - PodiumAvatarRise;
            var centreX = left + PodiumWidth / 2f;
            var ring = UiBuilder.CreateRect(RingName, place);
            var ringSize = PodiumAvatarSize + 2f * PodiumRingWidth;
            PlaceCentreFromTopLeft(ring, centreX, avatarMiddle, new Vector2(ringSize, ringSize));
            var ringImage = UiBuilder.AddIcon(ring, sources.CircleShape, ParseColor(OwnColorsHex));
            ringImage.color = ringColor;

            var avatar = UiBuilder.CreateRect(AvatarName, place);
            PlaceCentreFromTopLeft(avatar, centreX, avatarMiddle, new Vector2(PodiumAvatarSize, PodiumAvatarSize));
            var avatarImage = UiBuilder.AddIcon(avatar, sources.AvatarCatalog.SpriteAt(0), ParseColor(OwnColorsHex));

            var medalRect = UiBuilder.CreateRect(MedalName, place);
            PlaceCentreFromTopLeft(
                medalRect, centreX + PodiumMedalOffset, avatarMiddle + PodiumMedalOffset, new Vector2(PodiumMedalSize, PodiumMedalSize));
            UiBuilder.AddIcon(medalRect, medal, ParseColor(OwnColorsHex));

            var nameRect = UiBuilder.CreateRect(CardNameLabelName, place);
            PlaceCentreFromTopLeft(nameRect, centreX, top + PodiumNameMiddle, new Vector2(PodiumTextWidth, PodiumTextHeight));
            var nameLabel = AddText(nameRect, sources, NamePlaceholder, PodiumNameFontSize, PageTitleColorHex);
            FitName(nameLabel, PodiumNameFontSize, PodiumNameMinFontSize);

            var score = UiBuilder.CreateRect(ScoreName, place);
            PlaceCentreFromTopLeft(score, centreX, top + PodiumScoreMiddle, new Vector2(PodiumTextWidth, PodiumTextHeight));
            var coin = AddGroupIcon(score, CoinName, sources.Coin, PodiumCoinHeight);
            var scoreText = AddGroupLabelRect(score, TextName);
            var scoreLabel = AddText(scoreText, sources, LeaderboardTexts.Score(ScorePlaceholder, config), PodiumScoreFontSize, PodiumScoreColorHex);
            AddPillGroup(score, coin, scoreLabel, 0f, false, false);

            var component = place.gameObject.AddComponent<LeaderboardPlace>();
            SetReferences(component, (AvatarField, avatarImage), (NameLabelField, nameLabel), (ScoreLabelField, scoreLabel));
            return component;
        }

        /// <summary>
        /// The gold packs over a level (Module 40): the overlay frame with its
        /// close button, the Store's cards three in a row at
        /// <see cref="GoldPacksScale"/>, created at runtime under the row, and
        /// the test store line at the bottom.
        /// </summary>
        private static GameObject BuildGoldPacksOverlay(Scene scene, Sources sources, GameObject goldPackCardAsset)
        {
            var config = sources.Config;
            var frame = BuildOverlayFrame(
                scene, sources, GoldPacksOverlayName, config.GoldPacksTitle, GoldPacksWideWidth, GoldPacksWideHeight, true);

            var packs = UiBuilder.CreateRect(PacksName, frame.Panel);
            UiBuilder.Place(packs, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, -GoldPacksTop), new Vector2(StreakPanelWidth, StoreCardHeight));
            packs.localScale = Vector3.one * GoldPacksScale;
            AddCardRow(packs);

            var note = UiBuilder.CreateRect(NoteName, frame.Panel);
            BottomStretch(note, GoldPacksNoteInset, GoldPacksNoteFoot, GoldPacksNoteBoxHeight);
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
        /// A green button of its own, at <paramref name="topLeft"/> from its
        /// parent's top-left at <paramref name="size"/>: the main button baked
        /// for its height, sliced side to side at its own scale, a Button and
        /// its press. Returns it, its Button, and how far its face's middle
        /// sits above the rect's: half the lip.
        /// </summary>
        /// <exception cref="System.ArgumentException">The main button is not baked at the button's height.</exception>
        private static (RectTransform rect, Button button, float faceRaise) AddGreenButton(
            RectTransform parent, Sources sources, string name, Vector2 topLeft, Vector2 size)
        {
            var rect = UiBuilder.CreateRect(name, parent);
            PlaceTopLeft(rect, topLeft.x, topLeft.y, size);
            var image = AddSliced(rect, sources.Themes.MainButtonOf(Mathf.RoundToInt(size.y)), OwnColorsHex, OwnScale);
            image.raycastTarget = true;
            var button = UiBuilder.AddButton(rect, image);
            AddPressFeedback(rect.gameObject, sources);
            return (rect, button, UiArtRecipe.MainButtonLipPixels / 2f);
        }

        /// <summary>
        /// The theme's <paramref name="surface"/> on <paramref name="rect"/>:
        /// an Image on a child stretched out by <paramref name="pad"/> — the
        /// sprite's shadow margin — sliced when the sprite has borders, with a
        /// <see cref="UiThemeSprite"/> that swaps it for each screen's theme;
        /// a surface baked per height takes the sprite for the child's height
        /// (<see cref="FitThemeSprite"/>), so the rect is placed first.
        /// Returns the Image.
        /// </summary>
        private static Image AddSurface(RectTransform rect, Sources sources, ThemeSurface surface, int pad, bool isRaycastTarget)
        {
            var child = UiBuilder.CreateRect(SurfaceName, rect);
            UiBuilder.Stretch(child);
            child.offsetMin = new Vector2(-pad, -pad);
            child.offsetMax = new Vector2(pad, pad);
            child.SetAsFirstSibling();
            var image = child.gameObject.AddComponent<Image>();
            image.raycastTarget = isRaycastTarget;

            var themeSprite = child.gameObject.AddComponent<UiThemeSprite>();
            using (var serialized = new SerializedObject(themeSprite))
            {
                Property(serialized, ThemeSurfaceField).intValue = (int)surface;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            SetReferences(themeSprite, (ThemeSpriteTargetField, image));
            if (Theme.IsSized(surface))
            {
                FitThemeSprite(themeSprite, sources);
            }
            else
            {
                image.sprite = sources.Theme.SurfaceOf(surface);
            }

            image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = OwnScale;
            return image;
        }

        /// <summary>A label in the theme's ink on <paramref name="rect"/>.</summary>
        private static TextMeshProUGUI AddInkText(RectTransform rect, Sources sources, string text, float fontSize)
        {
            var label = AddText(rect, sources, text, fontSize, OverlayTextColorHex);
            AddTint(rect.gameObject, label, UiColorRole.Ink);
            return label;
        }

        /// <summary>
        /// The centred column under <paramref name="parent"/>:
        /// <see cref="ColumnWidth"/> wide and its parent's full height, so a
        /// wider canvas leaves sky at both sides.
        /// </summary>
        private static RectTransform AddColumnRect(RectTransform parent)
        {
            var column = UiBuilder.CreateRect(ColumnName, parent);
            UiBuilder.SetAnchors(column, new Vector2(AnchorMid, AnchorLow), new Vector2(AnchorMid, AnchorHigh));
            column.pivot = new Vector2(AnchorMid, AnchorMid);
            column.anchoredPosition = Vector2.zero;
            column.sizeDelta = new Vector2(ColumnWidth, 0f);
            return column;
        }

        /// <summary>Gives <paramref name="rect"/> <paramref name="size"/>, its top-left <paramref name="left"/> across and <paramref name="top"/> down from its parent's.</summary>
        private static void PlaceTopLeft(RectTransform rect, float left, float top, Vector2 size)
        {
            UiBuilder.Place(rect, new Vector2(AnchorLow, AnchorHigh), new Vector2(left, -top), size);
        }

        /// <summary>Gives <paramref name="rect"/> <paramref name="size"/>, its centre <paramref name="x"/> across and <paramref name="y"/> down from its parent's top-left.</summary>
        private static void PlaceCentreFromTopLeft(RectTransform rect, float x, float y, Vector2 size)
        {
            UiBuilder.Place(rect, new Vector2(AnchorLow, AnchorHigh), new Vector2(x, -y), size);
            rect.pivot = new Vector2(AnchorMid, AnchorMid);
        }

        /// <summary>Assigns the serialized object array <paramref name="field"/> by name; a missing field or a refused value throws.</summary>
        private static void SetObjectArray(Object component, string field, params Object[] values)
        {
            using (var serialized = new SerializedObject(component))
            {
                var property = Property(serialized, field);
                property.arraySize = values.Length;
                for (var i = 0; i < values.Length; i++)
                {
                    var element = property.GetArrayElementAtIndex(i);
                    element.objectReferenceValue = values[i];
                    if (element.objectReferenceValue == null)
                    {
                        throw new System.InvalidOperationException($"{component.GetType().Name}.{field}[{i}] did not take {values[i]}.");
                    }
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
