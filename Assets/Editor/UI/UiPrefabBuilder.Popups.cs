using System;
using GateRush.Editor;
using GateRush.Meta;
using GateRush.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// Every popup of the front end and the level (Module 50), in one shape
    /// (<see cref="BuildPopup"/>): a scrim in the theme's ink; the body, the
    /// theme's tray, with the white title in its band and, when the popup
    /// closes with an X, Button Close at the band's right; under the band
    /// the light panel inside a deep line, holding the popup's content; and
    /// under the panel its buttons, the main one as wide as the panel.
    /// </summary>
    /// <remarks>
    /// <para><b>The panel follows its content.</b> The body, the deep line,
    /// the panel and the buttons are layout groups, and each content row is a
    /// slot whose height its layout element gives. A hidden row or button
    /// takes no room, so a panel is as tall as what it shows and what it
    /// shows stays centred in it; the body follows. A list that can grow — the
    /// level grid, the avatars, the ladder, the privacy text — scrolls inside
    /// a slot of its own. The layout is rebuilt when a part shows or hides,
    /// never each frame.</para>
    /// <para><b>Heights.</b> From the body's top to the deep line: the band,
    /// <see cref="PopupBandHeight"/>; the deep line, <see cref="PopupDeepLine"/>
    /// round the panel; <see cref="PopupButtonsGap"/> to the first button row,
    /// rows <see cref="PopupRowGap"/> apart; and <see cref="PopupFootHeight"/>
    /// under the last, the tray's lip in it. So a body is its panel, its
    /// buttons and <see cref="PopupChromeWithButtons"/> tall, or its panel and
    /// <see cref="PopupChromeWithoutButtons"/> with no buttons.</para>
    /// </remarks>
    public static partial class UiPrefabBuilder
    {
        // The shape every popup shares (Module 50): PopupArt's measures,
        // which the introduction card reads too.

        /// <summary>A popup body's width; Get Gold's is wider, for three cards.</summary>
        public const float PopupWidth = PopupArt.Width;

        /// <summary>Get Gold's body, wide enough for the Store's three pack cards.</summary>
        public const float GoldPacksPopupWidth = 1000f;

        /// <summary>How far the panel's deep line stands in from the body's sides.</summary>
        public const float PopupSideMargin = PopupArt.SideMargin;

        /// <summary>The deep line round the light panel, on every side.</summary>
        public const float PopupDeepLine = PopupArt.DeepLine;

        /// <summary>The band from the body's top to the deep line's: the title stands in it.</summary>
        public const float PopupBandHeight = PopupArt.BandHeight;

        /// <summary>From the deep line's foot to the first row of buttons.</summary>
        public const float PopupButtonsGap = PopupArt.ButtonsGap;

        /// <summary>Between two rows of buttons.</summary>
        public const float PopupRowGap = 20f;

        /// <summary>Between two buttons of one row.</summary>
        public const float PopupButtonGap = 26f;

        /// <summary>From the last button's foot, or the deep line's with no button, to the body's foot: the gap and the tray's lip.</summary>
        public const float PopupFootHeight = PopupArt.FootHeight;

        /// <summary>A body's height beyond its panel and its buttons.</summary>
        public const float PopupChromeWithButtons = PopupBandHeight + 2f * PopupDeepLine + PopupButtonsGap + PopupFootHeight;

        /// <summary>A body's height beyond its panel, with no buttons.</summary>
        public const float PopupChromeWithoutButtons = PopupBandHeight + 2f * PopupDeepLine + PopupFootHeight;

        /// <summary>The title's top, down from the body's, and its height: one line in the band.</summary>
        public const float PopupTitleTop = PopupArt.TitleTop;

        /// <inheritdoc cref="PopupTitleTop"/>
        public const float PopupTitleHeight = PopupArt.TitleHeight;

        /// <summary>The title's largest and smallest size: it shrinks to fit the room the X leaves it.</summary>
        public const float PopupTitleFontSize = PopupArt.TitleFontSize;

        /// <inheritdoc cref="PopupTitleFontSize"/>
        public const float PopupTitleMinFontSize = PopupArt.TitleMinFontSize;

        /// <summary>The X's right edge in from the body's, and its top down from the body's.</summary>
        public const float PopupCloseInset = 30f;

        /// <inheritdoc cref="PopupCloseInset"/>
        public const float PopupCloseTop = 37f;

        /// <summary>
        /// How far the title stands in from each side of the body when the
        /// popup has an X: clear of the X by <see cref="PopupTitleCloseGap"/>,
        /// the same on both sides, so the title stays centred.
        /// </summary>
        public const float PopupTitleInsetWithClose = PopupCloseInset + UiArtRecipe.CloseButtonWidthPixels + PopupTitleCloseGap;

        /// <summary>The least room between the X and a title's text, the longest included.</summary>
        public const float PopupTitleCloseGap = 24f;

        /// <summary>The title's inset with no X.</summary>
        public const float PopupTitleInset = PopupArt.TitleInset;

        /// <summary>A popup's main and secondary buttons: their face and lip.</summary>
        public const float PopupButtonHeight = PopupArt.ButtonHeight;

        /// <summary>The confirmation's red button: its face and lip.</summary>
        public const float PopupRedButtonHeight = 135f;

        /// <summary>The small home button beside Next or Restart.</summary>
        public const float HomeButtonWidth = 134f;

        /// <summary>The home glyph on it.</summary>
        public const float HomeGlyphSize = 70f;

        /// <summary>A button beside the home button: the panel's width less the home button and the gap.</summary>
        public const float PopupButtonBesideHome = 640f;

        /// <summary>Test Purchase's Cancel and Buy, side by side, and their gap.</summary>
        public const float SheetButtonWidth = 390f;

        /// <inheritdoc cref="SheetButtonWidth"/>
        public const float SheetButtonGap = 20f;

        // Child objects of the popups.
        private const string BodyName = "Body";
        private const string FrameName = "Frame";
        private const string ChevronName = "Chevron";
        private const string SwitchName = "Switch";
        private const string SwitchOnName = "On";
        private const string SwitchOffName = "Off";
        private const string KnobName = "Knob";
        private const string DividerName = "Divider";
        private const string LevelsButtonName = "Levels";
        private const string RefillName = "Refill";
        private const string GetGoldName = "Get Gold";
        private const string OkName = "OK";
        private const string TrophyName = "Trophy";
        private const string RaysName = "Rays";
        private const string LifeLineName = "Life Line";
        private const string ResultHomeName = "Home";
        private const string FirstRowName = "First Row";
        private const string SecondRowName = "Second Row";
        private const string ConfirmActionName = "Action";
        private const string PackRowName = "Pack Row";

        // A panel row holding one part, named after it: "Trophy Row" holds "Trophy".
        private const string RowSuffix = " Row";

        // Serialized fields of the popups' components.
        private const string TextSlotField = "textSlot";
        private const string ScrollField = "scroll";
        private const string TrophyField = "trophy";
        private const string LifeLostLineLabelField = "lifeLostLineLabel";
        private const string LifeLostLineField = "lifeLostLine";
        private const string HomeButtonField = "homeButton";
        private const string HomeLabelField = "homeLabel";
        private const string FirstRowField = "firstRow";
        private const string SecondRowField = "secondRow";
        private const string NextWideWidthField = "nextWideWidth";
        private const string NextNarrowWidthField = "nextNarrowWidth";
        private const string LadderSlotField = "ladderSlot";
        private const string MaxLadderHeightField = "maxLadderHeight";

        // The panel's content.
        private const float PanelInset = PopupArt.PanelInset;
        private const float PanelTextSides = 40f;
        private const float PanelRowSpacing = PopupArt.RowSpacing;

        // A wrapped text's line count is read from TextMeshPro's preferred
        // heights of this one character, one line high and two; a balanced
        // text area is found to within this many units.
        private const string LineProbe = "A";
        private const string LineBreak = "\n";
        private const float BalanceStep = 1f;
        // Secondary text: the ink, lighter. uGUI blends in linear light, so
        // the design's "ink at 60%" drawn at 0.6 reaches only about 2.2:1 on
        // the panel's foot; 0.88 keeps 4.5:1 there for every theme, with a
        // little margin: 5.0:1 for day's ink, the lightest of the three.
        private const float MutedTextAlpha = 0.88f;
        private const float PanelTextFontSize = 48f;
        private const float PanelSmallTextFontSize = 40f;

        // Settings (settings.png): three rows of 146 with a divider between them.
        private const float SettingsRowHeight = 146f;
        private const float SettingsTileLeft = 34f;
        private const float SettingsTileSize = 82f;
        private const float SettingsLabelLeft = SettingsTileLeft + 108f;
        private const float SettingsLabelRight = 240f;
        private const float SettingsLabelFontSize = 52f;
        private const float SettingsControlRight = 36f;
        private const float SettingsDividerInset = 36f;
        private const float SettingsDividerHeight = 4f;
        private const string SettingsDividerColorHex = "#DDE2F7";

        /// <summary>The share of its tile a Settings glyph's drawn shape fills, at its larger side.</summary>
        public const float SettingsGlyphShare = 0.6f;
        private const float SwitchKnobInset = UiArtRecipe.SwitchKnobInsetPixels;
        private const float ChevronSize = 44f;

        // Levels and Profile: the scroll slots.
        private const float LevelsGridHeight = 1020f;
        private const int LevelGridColumns = 4;
        private const float ProfileSides = 10f;
        private const float ProfileAvatarSize = 220f;
        private const float NameFieldWidth = 640f;
        private const float NameFieldHeight = 110f;
        private const float NameFieldTextInset = 24f;
        private const float NameFontSize = 60f;
        private const float NameLineHeight = 44f;
        private const float NameLineFontSize = 36f;
        private const float ProfileGridHeight = 470f;
        private const int ProfileGridColumns = 5;
        private const float StatisticsHeight = 240f;
        private const float StatisticLabelFontSize = 36f;
        private const float StatisticValueFontSize = 56f;

        // Lives.
        private const float HeartHeight = 150f;
        private const float LivesOverlayCountFontSize = 60f;
        private const float NextLifeHeight = 60f;
        private const float NextLifeFontSize = 44f;
        private const float StatusHeight = 70f;
        private const float StatusFontSize = 52f;

        // Not Enough Gold.
        private const float CoinStackSize = 180f;
        private const float ShortfallHeight = 120f;

        // Message: a short one in a fixed slot, a long one up to the long height.
        private const float MessageShortTextHeight = 210f;
        private const float MessageLongTextHeight = 900f;
        private const float MessageTextMinFontSize = 40f;

        /// <summary>The message's text width: the panel's, less its sides. The overlay measures a long text at it.</summary>
        public const float MessageTextWidth = PanelTextWidth;

        // A text row's width in a popup of the usual width: its panel's, less
        // the panel's sides.
        private const float PanelTextWidth = PopupArt.Width - 2f * (PopupArt.SideMargin + PopupArt.DeepLine) - 2f * PanelTextSides;

        // End of Content.
        private const float EndOfContentTrophySize = 140f;
        private const float EndOfContentLineHeight = 110f;
        private const float EndOfContentLineFontSize = 44f;

        // Test Purchase.
        private const float OfferHeight = 70f;
        private const float OfferFontSize = 52f;
        private const float NoteHeight = 110f;

        // Win Streak: the panel no taller than this, the ladder scrolling past it.
        private const float WinStreakPanelMaxHeight = 1100f;
        private const float StreakLineHeight = 70f;
        private const float StreakLineFontSize = 52f;
        private const float RuleHeight = 110f;
        private const float RuleFontSize = 36f;

        // The rule in two lines: wider first, into the panel's free sides
        // out to 24 from its edge, then smaller, one point at a time, down
        // to 30 at the least.
        private const int RuleLines = 2;
        private const float RuleEdgeInset = 24f;
        private const float RuleMinFontSize = 30f;
        private const float RuleFontStep = 1f;
        private const float LadderSpacing = 20f;
        private const float LadderRowHeight = 140f;

        // streak.png: the ladder's rows flat and rounded in this light blue,
        // the next reward's in the tag's gold at about 35 percent. uGUI
        // blends in linear light here, so the stored alpha is larger: 0.43
        // draws the gold over the panel within a few levels of a 35 percent
        // mix in sRGB on every channel (the test measures it).
        private const string LadderRowColorHex = "#E3E9FB";
        private const float NextLadderRowAlpha = 0.43f;
        private const float LadderRowPreviewWidth = 720f;
        private const float LadderWinsLeft = 30f;
        private const float LadderWinsWidth = 190f;
        private const float LadderIconLeft = 230f;
        private const float LadderIconSize = 90f;
        private const float LadderRewardLeft = 340f;
        private const float LadderRewardRight = 200f;
        private const float LadderStateInset = 30f;
        private const float LadderStateWidth = 170f;
        private const float LadderFontSize = 44f;
        private const float LadderStateFontSize = 40f;

        // Streak Reward (reward.png): each prize its icon large over its name
        // at 62, and for a joker still locked "Opens at Level 5" under it,
        // smaller and lighter.
        private const float PrizePreviewWidth = 720f;
        private const float PrizeIconSize = 215f;
        private const float PrizeNameHeight = 84f;
        private const float PrizeNameFontSize = 62f;
        private const float PrizeUnlockHeight = 56f;
        private const float PrizeUnlockFontSize = PanelSmallTextFontSize;
        private const int PlaceholderUnlockLevel = 5;

        // Get Gold: the Store's cards in a row at this scale, their tags inside the panel.
        private const float GoldPacksScale = 0.86f;
        private const float GoldPacksNoteHeight = 80f;
        private const float GoldPacksNoteFontSize = 28f;

        // The result panel (win.png, loss.png): the rays shown 660 across, so
        // they fade out 330 from the coin's centre, clipped by the panel; the
        // gold at 104; the hourglass 230 high beside the heart 150 high and
        // its "-1" at 112, "You lost a life" at 46 under them.

        /// <summary>The rays' side: they fade to nothing at half of it from the coin's centre.</summary>
        public const float RaysSize = 2f * UiArtRecipe.RaysFadeRadius;

        private const float ResultCoinSize = 230f;
        private const float GoldAmountHeight = 140f;
        private const float GoldFontSize = 104f;
        private const float GoldRowHeight = ResultCoinSize + GoldAmountHeight;
        private const float ClosingMessageHeight = 120f;
        private const float ClosingMessageFontSize = 44f;
        private const float ResultTrophySize = 180f;
        private const float LossHourglassSize = 230f;
        private const float LossArtSpacing = 40f;
        private const float LossHeartHeight = 150f;
        private const float LossMinusFontSize = 112f;
        private const float LifeLostSpacing = 16f;
        private const float LifeLostLineHeight = 70f;
        private const float LifeLostLineFontSize = 46f;

        // The confirmation (leave.png): the heart 170 high, its "-1" at 120.
        private const float ConfirmHeartHeight = 170f;
        private const float ConfirmMinusFontSize = 120f;
        private const float ConfirmLineHeight = 140f;

        // The Settings tile's shadow margin, scaled with the tile from the
        // icon button's own: the face is drawn at the tile's size.
        private static float SettingsTilePad =>
            UiArtRecipe.ShadowPadPixels * SettingsTileSize / UiArtRecipe.IconButtonPixels;

        /// <summary>The panel's width in a body <paramref name="bodyWidth"/> wide.</summary>
        public static float PopupPanelWidth(float bodyWidth) => PopupArt.PanelWidth(bodyWidth);

        /// <summary>
        /// The shape every popup shares (Module 50), under a root named
        /// <paramref name="name"/>: its scrim, its body
        /// <paramref name="width"/> wide with the tray, the title
        /// <paramref name="title"/> and, when <paramref name="hasClose"/>, the
        /// X; the deep line and the light panel laid out with
        /// <paramref name="layout"/>; and the empty column of buttons. The
        /// popup's builder fills the panel and the buttons, then calls
        /// <see cref="FinishPopup"/>.
        /// </summary>
        private static Popup BuildPopup(Scene scene, Sources sources, string name, string title, bool hasClose, float width, PanelLayout layout)
        {
            var root = CreateRoot(name, scene, sources.Layer);

            // The dim is the theme's ink at the UI Config's alpha (Module 50).
            var scrim = UiBuilder.CreateRect(ScrimName, root.transform);
            UiBuilder.Stretch(scrim);
            var scrimImage = scrim.gameObject.AddComponent<Image>();
            scrimImage.raycastTarget = true;
            AddTint(scrim.gameObject, scrimImage, UiColorRole.Scrim);

            var body = UiBuilder.CreateRect(BodyName, root.transform);
            UiBuilder.PlaceCentered(body, new Vector2(width, 0f));
            var bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.padding = new RectOffset(0, 0, Mathf.RoundToInt(PopupBandHeight), Mathf.RoundToInt(PopupFootHeight));
            bodyLayout.spacing = PopupButtonsGap;
            ControlHeightsOnly(bodyLayout);
            var bodyFitter = body.gameObject.AddComponent<ContentSizeFitter>();
            bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // The tray, its shadow margin outside the body; taps on it stop there.
            var tray = AddSurface(body, sources, ThemeSurface.Tray, UiArtRecipe.ShadowPadPixels, true);
            tray.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var titleRect = UiBuilder.CreateRect(TitleName, body);
            TopStretch(titleRect, hasClose ? PopupTitleInsetWithClose : PopupTitleInset, -PopupTitleTop, PopupTitleHeight);
            titleRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var titleLabel = AddText(titleRect, sources, title, PopupTitleFontSize, PageTitleColorHex);
            titleLabel.textWrappingMode = TextWrappingModes.NoWrap;
            titleLabel.enableAutoSizing = true;
            titleLabel.fontSizeMin = PopupTitleMinFontSize;
            titleLabel.fontSizeMax = PopupTitleFontSize;

            Button closeButton = null;
            if (hasClose)
            {
                var close = Nest(sources.ButtonClose, body);
                UiBuilder.Place(
                    close, new Vector2(AnchorHigh, AnchorHigh), new Vector2(-PopupCloseInset, -PopupCloseTop), HandMadePrefabSettings.ButtonCloseSize);
                Record(close);
                close.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                closeButton = Single<Button>(close.gameObject, ButtonCloseName);
            }

            // The deep line: the rounded shape tinted the theme's deep, its
            // corner the panel's and the line's width round it.
            var panelWidth = PopupPanelWidth(width);
            var frame = UiBuilder.CreateRect(FrameName, body);
            frame.sizeDelta = new Vector2(panelWidth + 2f * PopupDeepLine, 0f);
            var frameImage = AddSliced(
                frame, sources.RoundedShape, OwnColorsHex, sources.RoundedShape.border.x / (UiArtRecipe.LightPanelCornerPixels + PopupDeepLine));
            AddTint(frame.gameObject, frameImage, UiColorRole.Deep);
            var frameLayout = frame.gameObject.AddComponent<VerticalLayoutGroup>();
            var line = Mathf.RoundToInt(PopupDeepLine);
            frameLayout.padding = new RectOffset(line, line, line, line);
            ControlHeightsOnly(frameLayout);

            var panel = UiBuilder.CreateRect(PanelName, frame);
            panel.sizeDelta = new Vector2(panelWidth, 0f);
            var panelImage = AddSliced(panel, sources.Themes.LightPanel, OwnColorsHex, OwnScale);
            panelImage.raycastTarget = true;
            var panelLayout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(
                Mathf.RoundToInt(layout.Sides), Mathf.RoundToInt(layout.Sides), Mathf.RoundToInt(layout.Top), Mathf.RoundToInt(layout.Bottom));
            panelLayout.spacing = layout.Spacing;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            var buttons = UiBuilder.CreateRect(ButtonsName, body);
            buttons.sizeDelta = new Vector2(panelWidth, 0f);
            var buttonsLayout = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            buttonsLayout.spacing = PopupRowGap;
            buttonsLayout.childAlignment = TextAnchor.UpperCenter;
            buttonsLayout.childControlWidth = true;
            buttonsLayout.childControlHeight = true;
            buttonsLayout.childForceExpandWidth = true;
            buttonsLayout.childForceExpandHeight = false;

            // Module 47: every popup's open and close, fading the root's group
            // and scaling the body, with its band, panel and buttons.
            var group = root.AddComponent<CanvasGroup>();
            var motion = root.AddComponent<OverlayMotion>();
            SetReferences(motion, (GroupField, group), (PanelField, body));

            return new Popup(root, body, panel, buttons, titleLabel, closeButton, motion);
        }

        /// <summary>
        /// Ends a popup's build: hides its column of buttons when it holds
        /// none, so the body ends under the panel, and lays the body out, so
        /// the prefab is saved at the size it opens at.
        /// </summary>
        private static GameObject FinishPopup(Popup popup)
        {
            if (popup.Buttons.childCount == 0)
            {
                popup.Buttons.gameObject.SetActive(false);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(popup.Body);
            return popup.Root;
        }

        /// <summary>A layout group that places its children at their own widths, centred, and sets their heights to their preferred ones.</summary>
        private static void ControlHeightsOnly(HorizontalOrVerticalLayoutGroup layout)
        {
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        /// <summary>A row of buttons under the panel, named <paramref name="name"/>, its buttons centred <paramref name="spacing"/> apart at their own sizes.</summary>
        private static RectTransform AddButtonRow(Popup popup, string name, float spacing)
        {
            var row = UiBuilder.CreateRect(name, popup.Buttons);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        /// <summary>A popup's green button: a Button Primary named <paramref name="name"/>, <paramref name="width"/> by <see cref="PopupButtonHeight"/>, saying <paramref name="label"/>.</summary>
        private static PopupButton AddMainButton(RectTransform row, Sources sources, string name, string label, float width) =>
            AddPopupButton(
                row, sources.ButtonPrimary, ButtonPrimaryName, name, label, new Vector2(width, PopupButtonHeight), PopupArt.ButtonLabelFontSize);

        /// <summary>A popup's button in the theme's secondary shape: a Button Secondary, as <see cref="AddMainButton"/>.</summary>
        private static PopupButton AddSecondaryButton(RectTransform row, Sources sources, string name, string label, float width) =>
            AddPopupButton(
                row, sources.ButtonSecondary, ButtonSecondaryName, name, label, new Vector2(width, PopupButtonHeight), PopupArt.ButtonLabelFontSize);

        /// <summary>
        /// The confirmation's red button: a Button Primary named
        /// <paramref name="name"/>, as wide as the panel and
        /// <see cref="PopupRedButtonHeight"/> high, whose face is the Theme
        /// Config's red button on this instance only, with no pressed look.
        /// </summary>
        private static PopupButton AddRedButton(RectTransform row, Sources sources, string name, string label, float width)
        {
            var red = AddPopupButton(
                row, sources.ButtonPrimary, ButtonPrimaryName, name, label, new Vector2(width, PopupRedButtonHeight), PopupArt.RedButtonLabelFontSize);
            var face = FaceOf(red.Button, "the red face");
            face.sprite = sources.Themes.RedButton;
            Record(face);
            var sprites = red.Button.spriteState;
            sprites.pressedSprite = null;
            red.Button.spriteState = sprites;
            Record(red.Button);
            return red;
        }

        /// <summary>
        /// A nested <paramref name="prefab"/> named <paramref name="name"/>,
        /// <paramref name="size"/>, saying <paramref name="label"/> at
        /// <paramref name="fontSize"/> on this instance: a popup's labels are
        /// larger than the hand-made button's own.
        /// </summary>
        private static PopupButton AddPopupButton(
            RectTransform row, GameObject prefab, string prefabName, string name, string label, Vector2 size, float fontSize)
        {
            var rect = Nest(prefab, row);
            rect.name = name;
            rect.sizeDelta = size;
            Record(rect);
            Record(rect.gameObject);
            var text = SetNestedLabel(rect, label);
            text.fontSize = fontSize;
            Record(text);
            return new PopupButton(rect, Single<Button>(rect.gameObject, prefabName), text);
        }

        /// <summary>
        /// The small home button: a Button Secondary named
        /// <see cref="MenuName"/>, <see cref="HomeButtonWidth"/> by
        /// <see cref="PopupButtonHeight"/>, its label hidden and the white
        /// home glyph raised onto its face.
        /// </summary>
        private static PopupButton AddHomeButton(RectTransform row, Sources sources)
        {
            var home = AddPopupButton(
                row, sources.ButtonSecondary, ButtonSecondaryName, MenuName, string.Empty, new Vector2(HomeButtonWidth, PopupButtonHeight),
                PopupArt.ButtonLabelFontSize);
            home.Label.gameObject.SetActive(false);
            Record(home.Label.gameObject);

            var glyph = UiBuilder.CreateRect(IconName, home.Rect);
            UiBuilder.Place(
                glyph, new Vector2(AnchorMid, AnchorMid), new Vector2(0f, HandMadePrefabSettings.SecondaryLabelRaise), new Vector2(HomeGlyphSize, HomeGlyphSize));
            glyph.pivot = new Vector2(AnchorMid, AnchorMid);
            UiBuilder.AddIcon(glyph, sources.Home, ParseColor(IconColorHex));
            return home;
        }

        /// <summary>One content row of the panel, named <paramref name="name"/>, <paramref name="height"/> tall: its children are placed in it.</summary>
        private static RectTransform AddSlot(RectTransform panel, string name, float height)
        {
            var slot = UiBuilder.CreateRect(name, panel);
            var element = slot.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return slot;
        }

        /// <summary>A sprite drawn in its own colours, <paramref name="height"/> high at its own aspect, centred in <paramref name="parent"/>.</summary>
        private static Image AddCentredIcon(RectTransform parent, string name, Sprite sprite, float height)
        {
            var icon = UiBuilder.CreateRect(name, parent);
            UiBuilder.Place(icon, new Vector2(AnchorMid, AnchorMid), Vector2.zero, new Vector2(height * sprite.rect.width / sprite.rect.height, height));
            icon.pivot = new Vector2(AnchorMid, AnchorMid);
            return UiBuilder.AddIcon(icon, sprite, ParseColor(IconColorHex));
        }

        /// <summary>A text in the theme's ink on <paramref name="rect"/>, wrapping when <paramref name="isWrapping"/>.</summary>
        private static TextMeshProUGUI AddPanelText(RectTransform rect, Sources sources, string text, float fontSize, bool isWrapping)
        {
            var label = isWrapping
                ? AddWrappingText(rect, sources, text, fontSize, OverlayTextColorHex)
                : AddText(rect, sources, text, fontSize, OverlayTextColorHex);
            AddTint(rect.gameObject, label, UiColorRole.Ink);
            return label;
        }

        /// <summary>A text slot of the panel in the theme's ink: the slot carries the label, so hiding it hides the row.</summary>
        private static TextMeshProUGUI AddTextSlot(
            RectTransform panel, Sources sources, string name, string text, float height, float fontSize, bool isWrapping) =>
            AddPanelText(AddSlot(panel, name, height), sources, text, fontSize, isWrapping);

        /// <summary>
        /// How many lines <paramref name="text"/> takes in <paramref name="label"/>,
        /// at the label's own size, wrapped at <paramref name="width"/>: from
        /// TextMeshPro's preferred heights, which are a line box and a line
        /// advance for each further line, the two measured on
        /// <see cref="LineProbe"/> one line and two lines high.
        /// </summary>
        private static int LineCount(TMP_Text label, string text, float width)
        {
            var oneLine = label.GetPreferredValues(LineProbe, float.PositiveInfinity, float.PositiveInfinity).y;
            var twoLines = label.GetPreferredValues(LineProbe + LineBreak + LineProbe, float.PositiveInfinity, float.PositiveInfinity).y;
            var height = label.GetPreferredValues(text, width, float.PositiveInfinity).y;
            return 1 + Mathf.RoundToInt((height - oneLine) / (twoLines - oneLine));
        }

        /// <summary>
        /// Breaks <paramref name="label"/>'s text in balance: its text area,
        /// <paramref name="width"/> wide, is narrowed by equal margins at both
        /// sides to the narrowest that still wraps the text into as many
        /// lines, so the lines come out even and no word is left alone on the
        /// last. Its size, its line count and its box are kept, so the popup
        /// keeps its height. Worked out once here, for the text the label is
        /// saved with, which its overlay shows unchanged.
        /// </summary>
        private static void BalanceLines(TMP_Text label, float width)
        {
            var text = label.text;
            var lines = LineCount(label, text, width);
            var textArea = width;
            if (lines > 1)
            {
                // The narrowest such width lies between the text's one-line
                // width shared out over its lines and the full width, which
                // gives that many lines by definition.
                var narrow = label.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x / lines;
                var wide = width;
                while (wide - narrow > BalanceStep)
                {
                    var middle = (narrow + wide) / 2f;
                    if (LineCount(label, text, middle) == lines)
                    {
                        wide = middle;
                    }
                    else
                    {
                        narrow = middle;
                    }
                }

                textArea = Mathf.Min(width, Mathf.Ceil(wide));
            }

            var side = (width - textArea) / 2f;
            label.margin = new Vector4(side, 0f, side, 0f);
        }

        /// <summary>
        /// Fits the Win Streak rule into <see cref="RuleLines"/> lines: its
        /// text area first takes the panel's free width at the sides, out to
        /// <see cref="RuleEdgeInset"/> from the panel's edge, by negative
        /// margins on its slot, <paramref name="slotWidth"/> wide; then, if it
        /// still needs more lines, its size steps down, never below
        /// <see cref="RuleMinFontSize"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The rule needs more lines even at the smallest size; nothing is saved.</exception>
        private static void FitRule(TMP_Text label, float slotWidth)
        {
            var reach = PanelTextSides - RuleEdgeInset;
            var width = slotWidth + 2f * reach;
            label.margin = new Vector4(-reach, 0f, -reach, 0f);
            while (LineCount(label, label.text, width) > RuleLines)
            {
                if (label.fontSize - RuleFontStep < RuleMinFontSize)
                {
                    throw new InvalidOperationException(
                        $"The Win Streak rule '{label.text}' needs more than {RuleLines} lines {width} wide even at {label.fontSize}; " +
                        $"shorten the UI Config's Streak Rule Text. Nothing was saved.");
                }

                label.fontSize -= RuleFontStep;
            }
        }

        /// <summary>Draws <paramref name="label"/>'s ink at <see cref="MutedTextAlpha"/>, through a group of its own, so its tint keeps the theme's ink.</summary>
        private static void Mute(TMP_Text label)
        {
            label.gameObject.AddComponent<CanvasGroup>().alpha = MutedTextAlpha;
        }

        /// <summary>
        /// A slot of the panel holding a vertical scroll view, its content
        /// top-stretched in the viewport: returns the slot, its layout
        /// element and the content.
        /// </summary>
        private static (RectTransform Slot, LayoutElement Element, RectTransform Content, ScrollRect Scroll) AddScrollSlot(
            RectTransform panel, string name, float height, Vector2Int softness)
        {
            var slot = AddSlot(panel, name, height);
            var scroll = UiBuilder.CreateRect(ScrollViewName, slot);
            UiBuilder.Stretch(scroll);
            var viewport = AddViewport(scroll, softness);
            var content = UiBuilder.CreateRect(ContentName, viewport);
            TopStretch(content, 0f, 0f, 0f);
            var scrollRect = AddVerticalScroll(scroll, viewport, content);
            return (slot, slot.GetComponent<LayoutElement>(), content, scrollRect);
        }

        private static GameObject BuildSettingsOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, SettingsOverlayName, SettingsTitle, true, PopupWidth, new PanelLayout(0f, 0f, 0f, 0f));

            var sound = AddSettingsRow(popup.Panel, sources, SoundRowName, sources.Themes.SpeakerGlyph, SoundText, true);
            var soundSwitch = AddSwitch(sound.Row, sources);
            var haptics = AddSettingsRow(popup.Panel, sources, HapticsRowName, sources.Themes.PhoneGlyph, config.HapticsLabel, true);
            var hapticsSwitch = AddSwitch(haptics.Row, sources);

            // Module 49: Privacy opens a text, so its control is the chevron.
            var privacy = AddSettingsRow(popup.Panel, sources, PrivacyRowName, sources.Themes.ShieldGlyph, config.PrivacyTitle, false);
            var chevron = UiBuilder.CreateRect(ChevronName, privacy.Row);
            UiBuilder.Place(chevron, new Vector2(AnchorHigh, AnchorMid), new Vector2(-SettingsControlRight, 0f), new Vector2(ChevronSize, ChevronSize));
            var chevronImage = UiBuilder.AddIcon(chevron, sources.Themes.ChevronGlyph, ParseColor(IconColorHex));
            AddTint(chevron.gameObject, chevronImage, UiColorRole.Ink);

            var levels = AddMainButton(AddButtonRow(popup, RowName, PopupButtonGap), sources, LevelsButtonName, LevelsButtonText, PopupPanelWidth(PopupWidth));

            var overlay = popup.Root.AddComponent<SettingsOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (SoundButtonField, sound.Button),
                (SoundOnLookField, soundSwitch.On),
                (SoundOffLookField, soundSwitch.Off),
                (HapticsLabelField, haptics.Label),
                (HapticsButtonField, haptics.Button),
                (HapticsOnLookField, hapticsSwitch.On),
                (HapticsOffLookField, hapticsSwitch.Off),
                (PrivacyLabelField, privacy.Label),
                (PrivacyButtonField, privacy.Button),
                (LevelsButtonField, levels.Button));
            return FinishPopup(popup);
        }

        /// <summary>
        /// One Settings row (settings.png): the whole row is its button, with
        /// no transition and its press; at its left the theme's icon-button
        /// tile with <paramref name="glyph"/> in white, its drawn shape
        /// <see cref="SettingsGlyphShare"/> of the tile; the label in ink, and
        /// a divider under it when <paramref name="hasDivider"/>. The caller adds the
        /// control at its right.
        /// </summary>
        private static SettingsRow AddSettingsRow(
            RectTransform panel, Sources sources, string name, Sprite glyph, string labelText, bool hasDivider)
        {
            var row = AddSlot(panel, name, SettingsRowHeight);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = ParseColor(ViewportColorHex);
            hit.raycastTarget = true;
            var button = UiBuilder.AddButton(row, hit);
            button.transition = Selectable.Transition.None;
            AddPressFeedback(row.gameObject, sources);

            var tile = UiBuilder.CreateRect(TileName, row);
            UiBuilder.Place(tile, new Vector2(AnchorLow, AnchorMid), new Vector2(SettingsTileLeft, 0f), new Vector2(SettingsTileSize, SettingsTileSize));
            AddSurface(tile, sources, ThemeSurface.IconButton, Mathf.RoundToInt(SettingsTilePad), false);
            var glyphRect = UiBuilder.CreateRect(IconName, tile);
            var raise = UiArtRecipe.IconButtonLipPixels * SettingsTileSize / UiArtRecipe.IconButtonPixels / 2f;
            var glyphBox = GlyphBounds.BoxFor(glyph, SettingsGlyphShare * SettingsTileSize);
            UiBuilder.Place(glyphRect, new Vector2(AnchorMid, AnchorMid), new Vector2(0f, raise), new Vector2(glyphBox, glyphBox));
            glyphRect.pivot = new Vector2(AnchorMid, AnchorMid);
            UiBuilder.AddIcon(glyphRect, glyph, ParseColor(IconColorHex));

            var labelRect = UiBuilder.CreateRect(SoundLabelName, row);
            HorizontalBand(labelRect, SettingsLabelLeft, SettingsLabelRight);
            var label = AddPanelText(labelRect, sources, labelText, SettingsLabelFontSize, false);
            label.alignment = TextAlignmentOptions.MidlineLeft;

            if (hasDivider)
            {
                var divider = UiBuilder.CreateRect(DividerName, row);
                BottomStretch(divider, SettingsDividerInset, 0f, SettingsDividerHeight);
                var dividerImage = divider.gameObject.AddComponent<Image>();
                dividerImage.color = ParseColor(SettingsDividerColorHex);
                dividerImage.raycastTarget = false;
            }

            return new SettingsRow(row, button, label);
        }

        /// <summary>
        /// A switch at the row's right (Module 50): the green track with the
        /// knob at its right while on, the grey one with the knob at its left
        /// while off, each a look the overlay switches; saved on.
        /// </summary>
        private static (GameObject On, GameObject Off) AddSwitch(RectTransform row, Sources sources)
        {
            var track = UiBuilder.CreateRect(SwitchName, row);
            UiBuilder.Place(
                track, new Vector2(AnchorHigh, AnchorMid), new Vector2(-SettingsControlRight, 0f),
                new Vector2(UiArtRecipe.SwitchTrackWidthPixels, UiArtRecipe.SwitchTrackHeightPixels));
            var on = AddSwitchLook(track, sources, SwitchOnName, sources.Themes.SwitchOnTrack, AnchorHigh, -SwitchKnobInset);
            var off = AddSwitchLook(track, sources, SwitchOffName, sources.Themes.SwitchOffTrack, AnchorLow, SwitchKnobInset);
            off.SetActive(false);
            return (on, off);
        }

        private static GameObject AddSwitchLook(RectTransform track, Sources sources, string name, Sprite trackSprite, float knobAnchor, float knobX)
        {
            var look = UiBuilder.CreateRect(name, track);
            UiBuilder.Stretch(look);
            AddSliced(look, trackSprite, OwnColorsHex, OwnScale);
            var knob = UiBuilder.CreateRect(KnobName, look);
            UiBuilder.Place(
                knob, new Vector2(knobAnchor, AnchorMid), new Vector2(knobX, 0f), new Vector2(UiArtRecipe.SwitchKnobPixels, UiArtRecipe.SwitchKnobPixels));
            UiBuilder.AddIcon(knob, sources.CircleShape, ParseColor(IconColorHex));
            return look.gameObject;
        }

        /// <summary>
        /// The Levels overlay: the grid of level buttons scrolling in the
        /// panel, its first row as far from the panel's top as its first
        /// column is from the panel's side (Module 50): the panel's top
        /// padding gives up what the grid keeps above its first row.
        /// </summary>
        private static GameObject BuildLevelsOverlay(Scene scene, Sources sources)
        {
            var popup = BuildPopup(scene, sources, LevelsOverlayName, LevelsTitle, true, PopupWidth, PanelLayout.Default);
            var grid = AddScrollSlot(popup.Panel, ScrollViewName, LevelsGridHeight, SoftScrollEdge);
            var cells = AddCenteredGrid(
                grid.Content, ((RectTransform)sources.LevelButton.transform).sizeDelta, LevelGridColumns,
                PopupPanelWidth(PopupWidth) - 2f * PanelTextSides, LevelButtonName);
            var panelLayout = popup.Panel.GetComponent<VerticalLayoutGroup>();
            var sideInset = panelLayout.padding.left + cells.padding.left;
            var top = sideInset - cells.padding.top;
            if (top < 0)
            {
                throw new InvalidOperationException($"The level grid keeps {cells.padding.top} above its first row, more than its side inset of {sideInset}.");
            }

            var padding = panelLayout.padding;
            panelLayout.padding = new RectOffset(padding.left, padding.right, top, padding.bottom);

            var overlay = popup.Root.AddComponent<LevelsOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (GridField, grid.Content),
                (LevelButtonPrefabField, sources.LevelButton));
            return FinishPopup(popup);
        }

        private static GameObject BuildLivesOverlay(Scene scene, Sources sources)
        {
            var popup = BuildPopup(scene, sources, LivesOverlayName, LivesTitle, true, PopupWidth, PanelLayout.Default);

            var heartSlot = AddSlot(popup.Panel, HeartName + RowSuffix, HeartHeight);
            var heart = AddCentredIcon(heartSlot, HeartName, sources.Heart, HeartHeight);
            var livesRect = UiBuilder.CreateRect(LivesLabelName, heart.rectTransform);
            UiBuilder.Stretch(livesRect);
            var livesLabel = AddText(livesRect, sources, LivesPlaceholder, LivesOverlayCountFontSize, LivesLabelColorHex);

            // Saved hidden with the lives full, as the status placeholder shows.
            var nextLifeLabel = AddTextSlot(popup.Panel, sources, NextLifeName, sources.Config.NextLifeLabel, NextLifeHeight, NextLifeFontSize, false);
            nextLifeLabel.gameObject.SetActive(false);
            var statusLabel = AddTextSlot(popup.Panel, sources, StatusLabelName, StatusPlaceholder, StatusHeight, StatusFontSize, false);

            var refill = AddMainButton(AddButtonRow(popup, RowName, PopupButtonGap), sources, RefillName, RefillText, PopupPanelWidth(PopupWidth));

            var overlay = popup.Root.AddComponent<LivesOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (LivesLabelField, livesLabel),
                (NextLifeLabelField, nextLifeLabel),
                (StatusLabelField, statusLabel),
                (RefillButtonField, refill.Button),
                (RefillLabelField, refill.Label));
            return FinishPopup(popup);
        }

        private static GameObject BuildNotEnoughGoldOverlay(Scene scene, Sources sources)
        {
            var popup = BuildPopup(scene, sources, NotEnoughGoldOverlayName, NotEnoughGoldTitle, true, PopupWidth, PanelLayout.Default);
            AddCentredIcon(AddSlot(popup.Panel, CoinStackName + RowSuffix, CoinStackSize), CoinStackName, sources.CoinStack, CoinStackSize);
            var shortfall = AddTextSlot(
                popup.Panel, sources, ShortfallName, StoreTexts.Shortfall(ShortfallPlaceholder, sources.Config), ShortfallHeight, PanelTextFontSize, true);
            var getGold = AddMainButton(AddButtonRow(popup, RowName, PopupButtonGap), sources, GetGoldName, GetGoldText, PopupPanelWidth(PopupWidth));

            var overlay = popup.Root.AddComponent<NotEnoughGoldOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (ShortfallLabelField, shortfall),
                (GetGoldButtonField, getGold.Button));
            return FinishPopup(popup);
        }

        /// <summary>
        /// A title, a text and OK; no X, since OK is its one button. Written
        /// with a failed purchase in the short slot; the privacy text (Module
        /// 49) takes the slot as tall as it needs, up to the long height, and
        /// scrolls past it (<see cref="MessageOverlay.ShowLong"/>).
        /// </summary>
        private static GameObject BuildMessageOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, MessageOverlayName, config.PurchaseFailedTitle, false, PopupWidth, PanelLayout.Default);
            var slot = AddScrollSlot(popup.Panel, TextName, MessageShortTextHeight, HardScrollEdge);
            var text = AddPanelText(slot.Content, sources, config.PurchaseFailedText, PanelTextFontSize, true);
            slot.Content.sizeDelta = new Vector2(0f, MessageShortTextHeight);
            text.enableAutoSizing = true;
            text.fontSizeMin = MessageTextMinFontSize;
            text.fontSizeMax = PanelTextFontSize;

            var ok = AddMainButton(AddButtonRow(popup, RowName, PopupButtonGap), sources, OkName, OkText, PopupPanelWidth(PopupWidth));

            var overlay = popup.Root.AddComponent<MessageOverlay>();
            SetReferences(
                overlay,
                (TitleLabelField, popup.Title),
                (TextLabelField, text),
                (OkButtonField, ok.Button),
                (TextSlotField, slot.Element),
                (ScrollField, slot.Scroll));
            SetFloat(overlay, ShortTextHeightField, MessageShortTextHeight);
            SetFloat(overlay, LongTextHeightField, MessageLongTextHeight);
            SetFloat(overlay, TextWidthField, MessageTextWidth);
            return FinishPopup(popup);
        }

        /// <summary>
        /// The end of the campaign (Module 49): the trophy, the line about
        /// playing again, and Restart; the texts from the UI Config, which the
        /// overlay sets again when it opens.
        /// </summary>
        private static GameObject BuildEndOfContentOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, EndOfContentOverlayName, config.EndOfContentTitle, true, PopupWidth, PanelLayout.Default);
            AddCentredIcon(
                AddSlot(popup.Panel, TrophyName + RowSuffix, EndOfContentTrophySize), TrophyName, sources.RanksTabIcon, EndOfContentTrophySize);
            var line = AddTextSlot(popup.Panel, sources, LineName, config.EndOfContentLine, EndOfContentLineHeight, EndOfContentLineFontSize, true);
            BalanceLines(line, PanelTextWidth);
            var restart = AddMainButton(
                AddButtonRow(popup, RowName, PopupButtonGap), sources, RestartName, config.EndOfContentRestartLabel, PopupPanelWidth(PopupWidth));

            var overlay = popup.Root.AddComponent<EndOfContentOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (TitleLabelField, popup.Title),
                (RestartButtonField, restart.Button),
                (RestartLabelField, restart.Label));
            return FinishPopup(popup);
        }

        /// <summary>The simulated store's sheet: the offer, the line saying nothing is charged, then Cancel and Buy side by side.</summary>
        private static GameObject BuildTestPurchaseOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, TestPurchaseOverlayName, config.TestPurchaseTitle, true, PopupWidth, PanelLayout.Default);
            var offerText = StoreTexts.OfferLine(new GoldOffer(ProductIdPlaceholder, GoldPlaceholder, PriceTextPlaceholder), config);
            var offer = AddTextSlot(popup.Panel, sources, OfferName, offerText, OfferHeight, OfferFontSize, false);
            var note = AddTextSlot(popup.Panel, sources, NoteName, config.TestPurchaseNote, NoteHeight, PanelSmallTextFontSize, true);
            BalanceLines(note, PanelTextWidth);
            Mute(note);

            var row = AddButtonRow(popup, RowName, SheetButtonGap);
            var cancel = AddSecondaryButton(row, sources, CancelText, CancelText, SheetButtonWidth);
            var buy = AddMainButton(row, sources, BuyText, BuyText, SheetButtonWidth);

            var overlay = popup.Root.AddComponent<TestPurchaseOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (TitleLabelField, popup.Title),
                (OfferLabelField, offer),
                (NoteLabelField, note),
                (BuyButtonField, buy.Button),
                (CancelButtonField, cancel.Button));
            return FinishPopup(popup);
        }

        /// <summary>
        /// The gold packs over a level (Module 40): the Store's three cards in
        /// a row at <see cref="GoldPacksScale"/>, created at runtime under the
        /// row, their tags inside the panel, and the test store line under them.
        /// </summary>
        private static GameObject BuildGoldPacksOverlay(Scene scene, Sources sources, GameObject goldPackCardAsset)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, GoldPacksOverlayName, config.GoldPacksTitle, true, GoldPacksPopupWidth, PanelLayout.Default);

            // The cards stand on the slot's foot; the slot holds them and the
            // half of each tag above its card's top edge.
            var slot = AddSlot(popup.Panel, PackRowName, Mathf.Ceil((StoreCardHeight + TagHeight / 2f) * GoldPacksScale));
            var packs = UiBuilder.CreateRect(PacksName, slot);
            UiBuilder.Place(packs, new Vector2(AnchorMid, AnchorLow), Vector2.zero, new Vector2(StreakPanelWidth, StoreCardHeight));
            packs.pivot = new Vector2(AnchorMid, AnchorLow);
            packs.localScale = Vector3.one * GoldPacksScale;
            AddCardRow(packs);

            var note = AddTextSlot(popup.Panel, sources, NoteName, config.TestStoreNote, GoldPacksNoteHeight, GoldPacksNoteFontSize, true);

            var overlay = popup.Root.AddComponent<GoldPacksOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (TitleLabelField, popup.Title),
                (NoteLabelField, note),
                (PacksField, packs),
                (GoldPackCardPrefabField, Single<GoldPackCard>(goldPackCardAsset, GoldPackCardName)));
            return FinishPopup(popup);
        }

        /// <summary>
        /// One row of the Win Streak ladder (streak.png): a flat rounded row
        /// in <see cref="LadderRowColorHex"/>, or the tag's gold at
        /// <see cref="NextLadderRowAlpha"/> for the next reward, holding the
        /// wins, the joker's icon, the reward and its state.
        /// </summary>
        private static GameObject BuildStreakLadderRow(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var reward = new StreakReward(PlaceholderClockWins, JokerKind.Clock, PlaceholderRewardCount);
            var root = CreateRoot(StreakLadderRowName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(LadderRowPreviewWidth, LadderRowHeight));
            var background = AddSliced(rect, sources.RoundedShape, LadderRowColorHex, OwnScale);
            var nextColor = sources.Themes.GoldTop;
            nextColor.a = NextLadderRowAlpha;
            root.AddComponent<LayoutElement>().preferredHeight = LadderRowHeight;

            var wins = UiBuilder.CreateRect(WinsName, rect);
            HorizontalBand(wins, LadderWinsLeft, LadderRowPreviewWidth - LadderWinsLeft - LadderWinsWidth);
            wins.anchorMax = new Vector2(AnchorLow, AnchorHigh);
            wins.offsetMax = new Vector2(LadderWinsLeft + LadderWinsWidth, 0f);
            var winsLabel = AddPanelText(wins, sources, StreakTexts.LadderWins(reward.Wins, config), LadderFontSize, false);
            winsLabel.alignment = TextAlignmentOptions.MidlineLeft;

            var icon = UiBuilder.CreateRect(IconName, rect);
            UiBuilder.Place(icon, new Vector2(AnchorLow, AnchorMid), new Vector2(LadderIconLeft, 0f), new Vector2(LadderIconSize, LadderIconSize));
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(reward.Joker), ParseColor(IconColorHex));

            var rewardRect = UiBuilder.CreateRect(RewardName, rect);
            HorizontalBand(rewardRect, LadderRewardLeft, LadderRewardRight);
            var rewardLabel = AddPanelText(rewardRect, sources, StreakTexts.LadderReward(reward, config), LadderFontSize, false);
            rewardLabel.alignment = TextAlignmentOptions.MidlineLeft;

            var state = UiBuilder.CreateRect(StateName, rect);
            UiBuilder.SetAnchors(state, new Vector2(AnchorHigh, AnchorLow), new Vector2(AnchorHigh, AnchorHigh));
            state.offsetMin = new Vector2(-(LadderStateInset + LadderStateWidth), 0f);
            state.offsetMax = new Vector2(-LadderStateInset, 0f);
            var stateLabel = AddPanelText(state, sources, StreakTexts.LadderState(StreakRewardState.Next, config), LadderStateFontSize, false);
            stateLabel.alignment = TextAlignmentOptions.MidlineRight;

            var row = root.AddComponent<StreakLadderRow>();
            SetColor(row, LadderRowColorField, background.color);
            SetColor(row, NextLadderRowColorField, nextColor);
            SetReferences(
                row,
                (BackgroundField, background),
                (WinsLabelField, winsLabel),
                (IconField, iconImage),
                (RewardLabelField, rewardLabel),
                (StateLabelField, stateLabel));
            return root;
        }

        /// <summary>
        /// The Win Streak overlay: the current and best streaks side by side,
        /// the ladder — its rows created at runtime, one per reward — in a slot
        /// as tall as its rows up to the panel's tallest, scrolling past it,
        /// and the rule under it.
        /// </summary>
        private static GameObject BuildWinStreakOverlay(Scene scene, Sources sources, GameObject rowAsset)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, WinStreakOverlayName, WinStreakTitle, true, PopupWidth, PanelLayout.Default);

            var header = AddSlot(popup.Panel, StreakName, StreakLineHeight);
            var streak = UiBuilder.CreateRect(StreakName, header);
            UiBuilder.SetAnchors(streak, new Vector2(AnchorLow, AnchorLow), new Vector2(AnchorMid, AnchorHigh));
            var streakLabel = AddPanelText(streak, sources, StreakTexts.CurrentStreak(StreakPlaceholder, config), StreakLineFontSize, false);
            var best = UiBuilder.CreateRect(BestName, header);
            UiBuilder.SetAnchors(best, new Vector2(AnchorMid, AnchorLow), new Vector2(AnchorHigh, AnchorHigh));
            var bestLabel = AddPanelText(best, sources, StreakTexts.BestStreak(BestStreakPlaceholder, config), StreakLineFontSize, false);

            var rewards = PlaceholderStreakRewards().Length;
            var maxLadder = MaxLadderHeight();
            var ladder = AddScrollSlot(
                popup.Panel, ScrollViewName, WinStreakOverlay.LadderHeight(rewards, LadderRowHeight, LadderSpacing, maxLadder), HardScrollEdge);
            var layout = AddColumn(ladder.Content);
            layout.spacing = LadderSpacing;
            var fitter = ladder.Content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var ruleLabel = AddTextSlot(popup.Panel, sources, RuleName, config.StreakRuleText, RuleHeight, RuleFontSize, true);
            FitRule(ruleLabel, PanelTextWidth);
            Mute(ruleLabel);

            var overlay = popup.Root.AddComponent<WinStreakOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (StreakLabelField, streakLabel),
                (BestLabelField, bestLabel),
                (RowsField, ladder.Content),
                (RowPrefabField, Single<StreakLadderRow>(rowAsset, StreakLadderRowName)),
                (RuleLabelField, ruleLabel),
                (LadderSlotField, ladder.Element));
            SetFloat(overlay, MaxLadderHeightField, maxLadder);
            return FinishPopup(popup);
        }

        /// <summary>The ladder's tallest height: the Win Streak panel's tallest, less its insets, its header, its rule and their gaps.</summary>
        private static float MaxLadderHeight() =>
            WinStreakPanelMaxHeight - 2f * PanelInset - StreakLineHeight - RuleHeight - 2f * PanelRowSpacing;

        /// <summary>
        /// One prize of the Streak Reward overlay (reward.png), a column of
        /// slots: the joker's icon, large; "+1 Rocket" in ink at
        /// <see cref="PrizeNameFontSize"/>; and the unlock line under it,
        /// smaller and muted, saved hidden — the prize shows it only for a
        /// joker still locked, and the column closes up without it.
        /// </summary>
        private static GameObject BuildStreakPrize(Scene scene, Sources sources)
        {
            var prize = new JokerPrize(JokerKind.Rocket, PlaceholderRewardCount);
            var root = CreateRoot(StreakPrizeName, scene, sources.Layer);
            var rect = (RectTransform)root.transform;
            UiBuilder.PlaceCentered(rect, new Vector2(PrizePreviewWidth, PrizeIconSize + PrizeNameHeight));
            var column = AddColumn(rect);
            column.spacing = 0f;

            var iconSlot = AddSlot(rect, IconName + " Slot", PrizeIconSize);
            var icon = UiBuilder.CreateRect(IconName, iconSlot);
            UiBuilder.Place(icon, new Vector2(AnchorMid, AnchorMid), Vector2.zero, new Vector2(PrizeIconSize, PrizeIconSize));
            icon.pivot = new Vector2(AnchorMid, AnchorMid);
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(prize.Joker), ParseColor(IconColorHex));

            var label = AddTextSlot(rect, sources, PrizeLabelName, StreakTexts.Prize(prize, sources.Config), PrizeNameHeight, PrizeNameFontSize, false);
            var unlock = AddTextSlot(
                rect, sources, PrizeUnlockName, StreakTexts.PrizeUnlock(PlaceholderUnlockLevel, sources.Config), PrizeUnlockHeight, PrizeUnlockFontSize, false);
            Mute(unlock);
            unlock.gameObject.SetActive(false);

            var component = root.AddComponent<StreakPrize>();
            SetReferences(component, (IconField, iconImage), (LabelField, label), (UnlockLabelField, unlock));
            return root;
        }

        /// <summary>
        /// The Streak Reward overlay: "N wins in a row!" as its title, a column
        /// of prizes created at runtime, and Collect. No X: Collect is its one
        /// button, and Back closes it too.
        /// </summary>
        private static GameObject BuildStreakRewardOverlay(Scene scene, Sources sources, GameObject prizeAsset)
        {
            var popup = BuildPopup(
                scene, sources, StreakRewardOverlayName, StreakTexts.RewardHeadline(PlaceholderRocketWins, sources.Config), false, PopupWidth,
                PanelLayout.Default);

            var prizes = UiBuilder.CreateRect(PrizesName, popup.Panel);
            AddColumn(prizes);
            var collect = AddMainButton(AddButtonRow(popup, RowName, PopupButtonGap), sources, CollectText, CollectText, PopupPanelWidth(PopupWidth));

            var overlay = popup.Root.AddComponent<StreakRewardOverlay>();
            SetReferences(
                overlay,
                (HeadlineLabelField, popup.Title),
                (PrizesField, prizes),
                (PrizePrefabField, Single<StreakPrize>(prizeAsset, StreakPrizeName)),
                (CollectButtonField, collect.Button));
            return FinishPopup(popup);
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
            var popup = BuildPopup(
                scene, sources, ProfileOverlayName, config.ProfileTitle, true, PopupWidth,
                new PanelLayout(PanelInset, PanelInset, ProfileSides, PanelRowSpacing));

            var avatarImage = AddCentredIcon(
                AddSlot(popup.Panel, AvatarName + RowSuffix, ProfileAvatarSize), AvatarName, sources.AvatarCatalog.SpriteAt(0), ProfileAvatarSize);
            var nameField = AddNameField(AddSlot(popup.Panel, NameFieldName + RowSuffix, NameFieldHeight), sources);
            var hintLabel = AddTextSlot(popup.Panel, sources, HintName, config.NameEditHint, NameLineHeight, NameLineFontSize, false);
            Mute(hintLabel);
            var refusal = AddSlot(popup.Panel, RefusalName, NameLineHeight);
            var refusalLabel = AddWrappingText(refusal, sources, string.Empty, NameLineFontSize, OverlayTextColorHex);
            refusalLabel.color = sources.Themes.LossText;

            var grid = AddScrollSlot(popup.Panel, ScrollViewName, ProfileGridHeight, SoftScrollEdge);
            var avatarButton = Single<AvatarButton>(avatarButtonAsset, AvatarButtonName);
            AddCenteredGrid(
                grid.Content, ((RectTransform)avatarButton.transform).sizeDelta, ProfileGridColumns,
                PopupPanelWidth(PopupWidth) - 2f * ProfileSides, AvatarButtonName);

            var statistics = AddSlot(popup.Panel, StatisticsName, StatisticsHeight);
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

            var overlay = popup.Root.AddComponent<ProfileOverlay>();
            SetReferences(
                overlay,
                (CloseButtonField, popup.Close),
                (TitleLabelField, popup.Title),
                (AvatarImageField, avatarImage),
                (NameFieldField, nameField),
                (HintLabelField, hintLabel),
                (RefusalLabelField, refusalLabel),
                (GridField, grid.Content),
                (AvatarButtonPrefabField, avatarButton),
                (LevelsCompletedLabelField, levelsCompleted.Label),
                (LevelsCompletedValueField, levelsCompleted.Value),
                (CampaignLevelLabelField, campaignLevel.Label),
                (CampaignLevelValueField, campaignLevel.Value),
                (BestStreakLabelField, bestStreak.Label),
                (BestStreakValueField, bestStreak.Value),
                (LifetimeGoldLabelField, lifetimeGold.Label),
                (LifetimeGoldValueField, lifetimeGold.Value));
            return FinishPopup(popup);
        }

        /// <summary>
        /// Profile's name field, centred in <paramref name="slot"/>: the white
        /// rounded shape tinted the theme's deep as its box, a masked text area
        /// holding the one-line white name, and TextMeshPro's input field over
        /// them — one line, no character limit, so a name too long can be
        /// typed and refused, the text selected on focus and the old name back
        /// on Escape, with a white caret and a selection the white text reads
        /// on. Its navigation is off, as every button's is.
        /// </summary>
        private static TMP_InputField AddNameField(RectTransform slot, Sources sources)
        {
            var field = UiBuilder.CreateRect(NameFieldName, slot);
            UiBuilder.Place(field, new Vector2(AnchorMid, AnchorMid), Vector2.zero, new Vector2(NameFieldWidth, NameFieldHeight));
            field.pivot = new Vector2(AnchorMid, AnchorMid);
            var shape = sources.RoundedShape;
            var box = AddSliced(field, shape, OwnColorsHex, shape.border.x / (NameFieldHeight / 2f));
            AddTint(field.gameObject, box, UiColorRole.Deep);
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

        /// <summary>One of Profile's statistics between <paramref name="anchorMin"/> and <paramref name="anchorMax"/>: its label, muted, over its value, in ink.</summary>
        private static StatisticParts AddStatistic(
            RectTransform parent, Sources sources, string name, Vector2 anchorMin, Vector2 anchorMax, string labelText, string valueText)
        {
            var cell = UiBuilder.CreateRect(name, parent);
            UiBuilder.SetAnchors(cell, anchorMin, anchorMax);

            var labelRect = UiBuilder.CreateRect(StatisticLabelName, cell);
            UiBuilder.SetAnchors(labelRect, new Vector2(AnchorLow, AnchorMid), new Vector2(AnchorHigh, AnchorHigh));
            var label = AddPanelText(labelRect, sources, labelText, StatisticLabelFontSize, false);
            Mute(label);

            var valueRect = UiBuilder.CreateRect(StatisticValueName, cell);
            UiBuilder.SetAnchors(valueRect, new Vector2(AnchorLow, AnchorLow), new Vector2(AnchorHigh, AnchorMid));
            var value = AddPanelText(valueRect, sources, valueText, StatisticValueFontSize, false);
            return new StatisticParts(label, value);
        }

        /// <summary>
        /// The result panel over a level (Module 41; win.png and loss.png): no
        /// X, the buttons are the way out. In the panel, which clips the rays:
        /// the rays behind the large coin with the gold under it, the closing
        /// message, the trophy (saved hidden), and, saved hidden for a loss,
        /// the large hourglass with the heart and "-1" beside it in one row,
        /// over "You lost a life". Under it, two rows: Next, the home button
        /// and the wide Home (saved hidden), then the two Restarts (one shows
        /// at a time), the home button moving to the second row when a
        /// Restart shows and the wide Home taking its place when it would
        /// stand alone (<see cref="ResultOverlay"/>). Written as a campaign win with
        /// gold and the closing message, the texts from the UI Config; the
        /// overlay sets them all again when it opens. The motion opens and
        /// closes it (Module 47).
        /// </summary>
        private static GameObject BuildResultOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, ResultOverlayName, config.LevelCompleteTitle, false, PopupWidth, PanelLayout.Default);

            var gold = AddSlot(popup.Panel, GoldRowName, GoldRowHeight);
            var coin = UiBuilder.CreateRect(CoinName, gold);
            UiBuilder.Place(coin, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, -ResultCoinSize / 2f), new Vector2(ResultCoinSize, ResultCoinSize));
            coin.pivot = new Vector2(AnchorMid, AnchorMid);
            var rays = UiBuilder.CreateRect(RaysName, gold);
            UiBuilder.Place(rays, new Vector2(AnchorMid, AnchorHigh), new Vector2(0f, -ResultCoinSize / 2f), new Vector2(RaysSize, RaysSize));
            rays.pivot = new Vector2(AnchorMid, AnchorMid);
            rays.SetAsFirstSibling();
            UiBuilder.AddIcon(rays, sources.Themes.RaysGlyph, ParseColor(IconColorHex));
            UiBuilder.AddIcon(coin, sources.Coin, ParseColor(IconColorHex));

            // The rays reach past the panel's top: the panel clips them.
            popup.Panel.gameObject.AddComponent<RectMask2D>();
            var amount = UiBuilder.CreateRect(AmountName, gold);
            BottomStretch(amount, 0f, 0f, GoldAmountHeight);
            var goldLabel = AddPanelText(amount, sources, LevelPanelTexts.GoldEarned(GoldEarnedPlaceholder, config), GoldFontSize, false);

            var messageLabel = AddTextSlot(
                popup.Panel, sources, MessageName, config.ClosingMessage, ClosingMessageHeight, ClosingMessageFontSize, true);

            var trophy = AddSlot(popup.Panel, TrophyName + RowSuffix, ResultTrophySize);
            AddCentredIcon(trophy, TrophyName, sources.RanksTabIcon, ResultTrophySize);
            trophy.gameObject.SetActive(false);

            // The hourglass and the heart in one row, centred together; the
            // row recentres the hourglass when the heart is hidden.
            var lossArt = AddSlot(popup.Panel, LossArtName, LossHourglassSize);
            var lossRow = UiBuilder.CreateRect(LossArtName + RowSuffix, lossArt);
            UiBuilder.Stretch(lossRow);
            var lossLayout = lossRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            lossLayout.spacing = LossArtSpacing;
            lossLayout.childAlignment = TextAnchor.MiddleCenter;
            lossLayout.childControlWidth = true;
            lossLayout.childControlHeight = true;
            lossLayout.childForceExpandWidth = false;
            lossLayout.childForceExpandHeight = false;
            AddLaidOutIcon(lossRow, HourglassName, sources.Hourglass, LossHourglassSize);
            var lifeLost = AddHeartGroup(lossRow, sources, LossHeartHeight, LossMinusFontSize);
            lifeLost.Group.gameObject.SetActive(false);
            lossArt.gameObject.SetActive(false);

            var lifeLostLine = AddSlot(popup.Panel, LifeLineName, LifeLostLineHeight);
            var lifeLostLineLabel = AddPanelText(lifeLostLine, sources, config.LifeLostLine, LifeLostLineFontSize, false);
            lifeLostLine.gameObject.SetActive(false);

            var firstRow = AddButtonRow(popup, FirstRowName, PopupButtonGap);
            var next = AddMainButton(firstRow, sources, NextName, config.NextButtonLabel, PopupButtonBesideHome);
            var menu = AddHomeButton(firstRow, sources);
            var home = AddMainButton(firstRow, sources, ResultHomeName, config.ResultHomeLabel, PopupPanelWidth(PopupWidth));
            home.Rect.gameObject.SetActive(false);
            Record(home.Rect.gameObject);
            var secondRow = AddButtonRow(popup, SecondRowName, PopupButtonGap);
            var winRestart = AddSecondaryButton(secondRow, sources, WinRestartName, config.RestartButtonLabel, PopupButtonBesideHome);
            var lossRestart = AddMainButton(secondRow, sources, LossRestartName, config.RestartButtonLabel, PopupButtonBesideHome);
            lossRestart.Rect.gameObject.SetActive(false);
            Record(lossRestart.Rect.gameObject);
            secondRow.gameObject.SetActive(false);

            var overlay = popup.Root.AddComponent<ResultOverlay>();
            SetReferences(
                overlay,
                (MotionField, popup.Motion),
                (TitleLabelField, popup.Title),
                (GoldRowField, gold.gameObject),
                (GoldCoinField, coin),
                (GoldLabelField, goldLabel),
                (MessageLabelField, messageLabel),
                (TrophyField, trophy.gameObject),
                (LossArtField, lossArt.gameObject),
                (LifeLostField, lifeLost.Group.gameObject),
                (LifeLostLabelField, lifeLost.Label),
                (LifeLostLineField, lifeLostLine.gameObject),
                (LifeLostLineLabelField, lifeLostLineLabel),
                (FirstRowField, firstRow),
                (SecondRowField, secondRow),
                (NextButtonField, next.Button),
                (NextLabelField, next.Label),
                (WinRestartButtonField, winRestart.Button),
                (WinRestartLabelField, winRestart.Label),
                (LossRestartButtonField, lossRestart.Button),
                (LossRestartLabelField, lossRestart.Label),
                (MenuButtonField, menu.Button),
                (HomeButtonField, home.Button),
                (HomeLabelField, home.Label));
            SetFloat(overlay, NextWideWidthField, PopupPanelWidth(PopupWidth));
            SetFloat(overlay, NextNarrowWidthField, PopupButtonBesideHome);
            return FinishPopup(popup);
        }

        /// <summary>
        /// The heart with "-1" in the loss colour beside it, centred together
        /// at the top of <paramref name="parent"/>: the life a leave costs.
        /// Returns the "-1".
        /// </summary>
        private static TMP_Text AddHeartRow(RectTransform parent, Sources sources, float heartHeight, float fontSize)
        {
            var heart = AddHeartGroup(parent, sources, heartHeight, fontSize);
            UiBuilder.Place(heart.Group, new Vector2(AnchorMid, AnchorHigh), Vector2.zero, new Vector2(0f, heartHeight));

            // Centred whatever the label's width: the fitter sizes the group to the heart and the label.
            var fitter = heart.Group.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            return heart.Label;
        }

        /// <summary>
        /// The heart, <paramref name="heartHeight"/> high, with "-1" at
        /// <paramref name="fontSize"/> in the loss colour beside it, laid out
        /// side by side in a group under <paramref name="parent"/>; the
        /// caller places the group, or a layout group of its parent does.
        /// </summary>
        private static HeartGroup AddHeartGroup(RectTransform parent, Sources sources, float heartHeight, float fontSize)
        {
            var group = UiBuilder.CreateRect(HeartName, parent);
            var layout = group.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = LifeLostSpacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddLaidOutIcon(group, IconName, sources.Heart, heartHeight);

            var amount = UiBuilder.CreateRect(AmountName, group);
            var label = AddText(amount, sources, sources.Config.LifeLostLabel, fontSize, OverlayTextColorHex);
            label.color = sources.Themes.LossText;
            return new HeartGroup(group, label);
        }

        /// <summary>
        /// An icon named <paramref name="name"/> for a layout group under
        /// <paramref name="parent"/>: <paramref name="height"/> high at the
        /// sprite's own aspect, drawn in its own colours.
        /// </summary>
        private static RectTransform AddLaidOutIcon(RectTransform parent, string name, Sprite sprite, float height)
        {
            var icon = UiBuilder.CreateRect(name, parent);
            var element = icon.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.preferredWidth = height * sprite.rect.width / sprite.rect.height;
            UiBuilder.AddIcon(icon, sprite, ParseColor(IconColorHex));
            return icon;
        }

        /// <summary>The heart with its "-1": the group to place or hide, and the label to fill.</summary>
        private readonly struct HeartGroup
        {
            public HeartGroup(RectTransform group, TMP_Text label)
            {
                Group = group;
                Label = label;
            }

            public RectTransform Group { get; }

            public TMP_Text Label { get; }
        }

        /// <summary>
        /// The confirmation before a lost life (Module 41; leave.png): no X;
        /// in the panel the heart with "-1" and the line saying what is lost;
        /// under it Keep playing, green, first, and under that the red button
        /// named for what it does. Written as Leave level with a streak at
        /// risk, the texts from the UI Config; the overlay sets them all again
        /// when it opens. The motion opens and closes it (Module 47).
        /// </summary>
        private static GameObject BuildConfirmOverlay(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var popup = BuildPopup(scene, sources, ConfirmOverlayName, config.LeaveLevelTitle, false, PopupWidth, PanelLayout.Default);
            AddHeartRow(AddSlot(popup.Panel, LifeLostName, ConfirmHeartHeight), sources, ConfirmHeartHeight, ConfirmMinusFontSize);
            var line = AddTextSlot(
                popup.Panel, sources, LineName, LevelPanelTexts.ConfirmLine(StreakAtRiskPlaceholder, config), ConfirmLineHeight, PanelTextFontSize, true);

            var width = PopupPanelWidth(PopupWidth);
            var keep = AddMainButton(AddButtonRow(popup, FirstRowName, PopupButtonGap), sources, KeepPlayingName, config.KeepPlayingLabel, width);
            var action = AddRedButton(
                AddButtonRow(popup, SecondRowName, PopupButtonGap), sources, ConfirmActionName, LevelPanelTexts.ConfirmAction(ConfirmKind.Leave, config),
                width);

            var overlay = popup.Root.AddComponent<ConfirmOverlay>();
            SetReferences(
                overlay,
                (MotionField, popup.Motion),
                (TitleLabelField, popup.Title),
                (LineLabelField, line),
                (LoseLifeButtonField, action.Button),
                (LoseLifeLabelField, action.Label),
                (KeepPlayingButtonField, keep.Button),
                (KeepPlayingLabelField, keep.Label));
            return FinishPopup(popup);
        }

        /// <summary>The parts of a popup <see cref="BuildPopup"/> made, for its builder to fill.</summary>
        private sealed class Popup
        {
            public Popup(GameObject root, RectTransform body, RectTransform panel, RectTransform buttons, TMP_Text title, Button close, OverlayMotion motion)
            {
                Root = root;
                Body = body;
                Panel = panel;
                Buttons = buttons;
                Title = title;
                Close = close;
                Motion = motion;
            }

            public GameObject Root { get; }
            public RectTransform Body { get; }
            public RectTransform Panel { get; }
            public RectTransform Buttons { get; }
            public TMP_Text Title { get; }

            /// <summary>The X's Button; null for a popup with none.</summary>
            public Button Close { get; }

            public OverlayMotion Motion { get; }
        }

        /// <summary>How a popup's panel lays its rows out: its insets at the top, the bottom and the sides, and the gap between rows.</summary>
        private readonly struct PanelLayout
        {
            public PanelLayout(float top, float bottom, float sides, float spacing)
            {
                Top = top;
                Bottom = bottom;
                Sides = sides;
                Spacing = spacing;
            }

            /// <summary>The usual one: <see cref="PanelInset"/> above and below, <see cref="PanelTextSides"/> at the sides, <see cref="PanelRowSpacing"/> between rows.</summary>
            public static PanelLayout Default => new PanelLayout(PanelInset, PanelInset, PanelTextSides, PanelRowSpacing);

            public float Top { get; }
            public float Bottom { get; }
            public float Sides { get; }
            public float Spacing { get; }
        }

        /// <summary>A nested button of a popup: its rect, its Button and its label.</summary>
        private readonly struct PopupButton
        {
            public PopupButton(RectTransform rect, Button button, TMP_Text label)
            {
                Rect = rect;
                Button = button;
                Label = label;
            }

            public RectTransform Rect { get; }
            public Button Button { get; }
            public TMP_Text Label { get; }
        }

        /// <summary>One Settings row: its slot, the Button that is the whole row, and its label.</summary>
        private readonly struct SettingsRow
        {
            public SettingsRow(RectTransform row, Button button, TMP_Text label)
            {
                Row = row;
                Button = button;
                Label = label;
            }

            public RectTransform Row { get; }
            public Button Button { get; }
            public TMP_Text Label { get; }
        }
    }
}
