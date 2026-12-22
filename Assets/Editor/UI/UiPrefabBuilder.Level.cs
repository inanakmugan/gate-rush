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
    /// The level's prefabs: the Level HUD, the Joker Bar and Level UI, which
    /// holds them and the level's overlays (Modules 40, 41 and 50).
    /// </summary>
    public static partial class UiPrefabBuilder
    {
        // Module 40: the Level HUD's row, laid out at the 1080x1920
        // reference and scaled down by BandFit when the top band is smaller.
        //
        // Module 50's layout, every top measured down from the row's top:
        // Menu and Restart, square theme buttons, mirrored at the sides, their
        // faces from 52; centred, the level label as plain outlined text, the
        // 336 x 104 timer pill under it and the 190 x 60 gold pill under
        // that, each with its icon and its text centred together on it. No
        // ribbon and no lives. The buttons' rects hold their sprites' shadow
        // pads, so the 128-unit faces stand 16 units inside them. The
        // 306-unit row fits the top band (0.16 of the screen's height, 307
        // units at the reference) unscaled.
        private const float HudRowWidth = 1080f;
        private const float HudRowHeight = 306f;
        private const float HudSideInset = 40f;
        private const float HudFaceTop = 52f;
        private const float HudButtonTop = HudFaceTop - UiArtRecipe.ShadowPadPixels;
        private const float HudButtonSize = UiArtRecipe.IconButtonPixels + 2f * UiArtRecipe.ShadowPadPixels;
        private const float HudLevelTop = 14f;
        private const float HudLevelWidth = 560f;
        private const float HudLevelHeight = 64f;
        private const float LevelLabelFontSize = 52f;
        private const float HudTimerTop = 84f;
        private const float TimerPillWidth = 336f;
        private const float TimerPillHeight = 104f;
        private const float TimerFontSize = 64f;
        private const float TimeBonusGap = 16f;
        private const float TimeBonusWidth = 160f;
        private const float TimeBonusFontSize = 64f;
        private const float HudGoldTop = 203f;
        private const float HudPillWidth = 190f;
        private const float HudPillHeight = 60f;
        private const float PillFontSize = 40f;

        // The HUD's pill icons, inside their pills: the hourglass 76 high in
        // the 104-unit timer, the coin 44 high in the 60-unit gold pill.
        private const float HourglassHeight = 76f;
        private const float HudCoinHeight = 44f;

        // The space between a pill's icon and its text, in every pill group.
        private const float PillGroupGap = 8f;

        // The HUD buttons' glyphs: their drawn shape this share of the face's
        // height without its lip, centred on that part of the face. The
        // face's top stands a shadow pad below the rect's, so the centre of
        // the face without its lip stands this far above the rect's centre.
        private const float HudGlyphShare = 0.55f;
        private const float HudFaceHeight = UiArtRecipe.IconButtonPixels - UiArtRecipe.IconButtonLipPixels;
        private const float HudGlyphHeight = HudFaceHeight * HudGlyphShare;
        private const float HudFaceCentreRaise = HudButtonSize / 2f - UiArtRecipe.ShadowPadPixels - HudFaceHeight / 2f;

        // Module 40: the Joker Bar's row, laid out at the reference and
        // scaled down by BandFit when the bottom band is smaller.
        //
        // Module 50: three round theme buttons, their centres 220 apart. Each
        // button's rect holds its sprite whole — the 148-unit face, its
        // 10-unit lip below it and the 16-unit shadow pad round both — so the
        // sprite draws one pixel per unit. While owned, a round badge with
        // the count stands at the face's top right; otherwise an ink pill
        // over the button's foot shows the coin and the price, or the unlock
        // level. While locked, a small padlock takes the badge's place, so
        // the faded icon stays readable.
        //
        // The row is 278 units high, the bottom band's height at the
        // reference (0.145 of 1920), so it draws at scale 1 there, centred in
        // the band. From the row's top down: the face's top at 58, about
        // 1,700 from the screen's top, so level 4's tray lip (1,676) stays
        // clear at rest and raised; the face's foot at 206, the lip's at 216;
        // the caption pill from 204 to 252, over the lip's foot.
        private const float JokerRowHeight = 278f;
        private const float JokerPitch = 220f;
        private const float JokerFaceTop = 58f;
        private const float JokerFaceDiameter = UiArtRecipe.JokerButtonPixels;
        private const float JokerButtonWidth = UiArtRecipe.JokerButtonPixels + 2f * UiArtRecipe.ShadowPadPixels;
        private const float JokerButtonHeight =
            UiArtRecipe.JokerButtonPixels + UiArtRecipe.JokerButtonLipPixels + 2f * UiArtRecipe.ShadowPadPixels;
        private const float JokerFaceRaise = UiArtRecipe.JokerButtonLipPixels / 2f;
        private const float JokerSlotY = JokerRowHeight / 2f - (JokerFaceTop - UiArtRecipe.ShadowPadPixels + JokerButtonHeight / 2f);

        // While selected the lift rises this far: the face's top then stands
        // at 48 from the row's top, about 14 units below level 4's tray lip.
        private const float JokerRaise = 10f;

        // The parts on and round the face, as shares of its diameter, so they
        // grow with it: the icon, the selected ring's outset, the count badge
        // and its text, the padlock and the marked glow.
        private const float JokerIconShare = 0.64f;
        private const float JokerRingOutsetShare = 0.077f;
        private const float JokerBadgeShare = 0.41f;
        private const float JokerBadgeFontShare = 0.625f;
        private const float JokerLockShare = 0.385f;
        private const float JokerGlowDiameterShare = 1.5f;
        private const float JokerIconSize = JokerFaceDiameter * JokerIconShare;
        private const float JokerRingOutset = JokerFaceDiameter * JokerRingOutsetShare;
        private const float JokerBadgeSize = JokerFaceDiameter * JokerBadgeShare;
        private const float JokerBadgeFontSize = JokerBadgeSize * JokerBadgeFontShare;
        private const float JokerLockSize = JokerFaceDiameter * JokerLockShare;
        private const float JokerGlowSize = JokerFaceDiameter * JokerGlowDiameterShare;

        // The count badge and the padlock at the face's top right: centred on
        // the face's rim at 45 degrees, the cosine of which places them.
        private const float JokerCornerAngleCosine = 0.70710678f;
        private const float JokerCornerOffset = JokerFaceDiameter / 2f * JokerCornerAngleCosine;

        // The caption: an ink pill with half-height ends, as wide as what it
        // shows plus its padding at each end, overlapping the lip's foot by
        // JokerCaptionOverlap; the coin a share of its height.
        private const float JokerCaptionHeight = 48f;
        private const float JokerCaptionOverlap = 12f;
        private const float JokerCaptionPadding = 18f;
        private const float JokerCaptionFontSize = 32f;
        private const float JokerCoinHeightShare = 0.75f;
        private const float JokerCaptionY =
            -JokerButtonHeight / 2f + UiArtRecipe.ShadowPadPixels + JokerCaptionOverlap - JokerCaptionHeight / 2f;

        // The row holds the three glows whole, with a margin at each side.
        private const float JokerRowSideMargin = 10f;
        private const float JokerRowWidth = 2f * (JokerPitch + JokerGlowSize / 2f + JokerRowSideMargin);

        // PillGroup's serialized fields.
        private const string GapField = "gap";
        private const string PaddingField = "padding";
        private const string FitsPillField = "fitsPill";
        private const string HoldsWidestDigitsField = "holdsWidestDigits";

        /// <summary>
        /// The level's HUD (Module 40), laid out anew by Module 50: a row,
        /// fitted to the top band, of Menu at the left and Restart at the
        /// right — Button Round instances wearing the theme's square icon
        /// button, whose own icon shows home and the round arrow on the
        /// instance only, sized and centred on the face — and, centred, the
        /// level label as plain outlined text, the theme's timer pill under
        /// it with the hourglass and the digits centred together and the
        /// hidden time bonus beside it, outlined too, and under that the
        /// theme's gold pill with the coin and the amount centred together.
        /// No lives are shown. Texts the game sets are written with the
        /// config's values and placeholders.
        /// </summary>
        private static GameObject BuildLevelHud(Scene scene, Sources sources)
        {
            var config = sources.Config;
            var root = CreateRoot(LevelHudName, scene, sources.Layer);
            var row = AddBandRow(root.transform, new Vector2(HudRowWidth, HudRowHeight));

            var menu = AddHudButton(row, sources, MenuName, sources.Home, AnchorLow, HudSideInset);
            var restart = AddHudButton(row, sources, RestartName, sources.Restart, AnchorHigh, -HudSideInset);

            // Plain text on the sky, outlined so it reads on any part of it.
            var level = UiBuilder.CreateRect(LevelLabelName, row);
            PlaceBelowTop(level, AnchorMid, 0f, HudLevelTop, new Vector2(HudLevelWidth, HudLevelHeight));
            var levelLabel = AddText(
                level, sources, LevelHudTexts.LevelLabel(false, LevelNumberPlaceholder, config), LevelLabelFontSize, HudTextColorHex);
            UseOutlinedText(levelLabel, sources);

            var timer = UiBuilder.CreateRect(TimerName, row);
            PlaceBelowTop(timer, AnchorMid, 0f, HudTimerTop, new Vector2(TimerPillWidth, TimerPillHeight));
            AddThemePill(timer, sources, UiColorRole.Deep);
            var hourglass = AddGroupIcon(timer, HourglassName, sources.Hourglass, HourglassHeight);
            var digits = AddGroupLabelRect(timer, DigitsName);
            var timerLabel = AddText(digits, sources, LevelHudTexts.Timer(TimerPlaceholderSeconds, config), TimerFontSize, HudTextColorHex);
            timerLabel.color = config.TimerColor;
            AddPillGroup(timer, hourglass, timerLabel, 0f, false, true);

            // Its left end beside the timer's right end, centred on the timer;
            // on the sky, so outlined, in its own colour.
            var bonus = UiBuilder.CreateRect(TimeBonusName, row);
            bonus.anchorMin = new Vector2(AnchorMid, AnchorHigh);
            bonus.anchorMax = new Vector2(AnchorMid, AnchorHigh);
            bonus.pivot = new Vector2(AnchorLow, AnchorMid);
            bonus.anchoredPosition = new Vector2(TimerPillWidth / 2f + TimeBonusGap, -(HudTimerTop + TimerPillHeight / 2f));
            bonus.sizeDelta = new Vector2(TimeBonusWidth, TimerPillHeight);
            var bonusLabel = AddText(bonus, sources, LevelHudTexts.TimeBonus(TimeBonusPlaceholder, config), TimeBonusFontSize, HudTextColorHex);
            UseOutlinedText(bonusLabel, sources);
            bonusLabel.color = config.TimeBonusColor;
            bonusLabel.alignment = TextAlignmentOptions.MidlineLeft;
            bonus.gameObject.SetActive(false);

            // Its own canvas, which a coin flight lifts over a scrim (Module 47).
            var goldPill = UiBuilder.CreateRect(GoldPillName, row);
            PlaceBelowTop(goldPill, AnchorMid, 0f, HudGoldTop, new Vector2(HudPillWidth, HudPillHeight));
            AddPillCanvas(goldPill);
            AddThemePill(goldPill, sources, UiColorRole.Deep);
            var coin = AddGroupIcon(goldPill, CoinName, sources.Coin, HudCoinHeight);
            var gold = AddGroupLabelRect(goldPill, GoldLabelName);
            var goldLabel = AddText(gold, sources, HomeTexts.Gold(GoldPlaceholder, config), PillFontSize, HudTextColorHex);
            AddPillGroup(goldPill, coin, goldLabel, 0f, false, true);

            var hud = root.AddComponent<LevelHud>();
            SetReferences(
                hud,
                (MenuButtonField, Single<Button>(menu.gameObject, ButtonRoundName)),
                (RestartButtonField, Single<Button>(restart.gameObject, ButtonRoundName)),
                (TimerField, timer),
                (TimerLabelField, timerLabel),
                (TimeBonusField, bonus),
                (TimeBonusLabelField, bonusLabel),
                (LevelLabelField, levelLabel),
                (GoldLabelField, goldLabel));
            return root;
        }

        /// <summary>
        /// A square icon button in a top corner of the row — the left one at
        /// <paramref name="anchorX"/> 0, the right at 1 — <paramref name="x"/>
        /// across from it, named <paramref name="name"/>, showing the glyph
        /// <paramref name="icon"/> sized as <see cref="HudGlyphFit"/> gives.
        /// </summary>
        private static RectTransform AddHudButton(RectTransform row, Sources sources, string name, Sprite icon, float anchorX, float x)
        {
            var (size, centre) = HudGlyphFit(icon);
            var button = AddIconButton(row, sources, name, icon, size, centre);
            UiBuilder.Place(button, new Vector2(anchorX, AnchorHigh), new Vector2(x, -HudButtonTop), new Vector2(HudButtonSize, HudButtonSize));
            Record(button);
            return button;
        }

        /// <summary>
        /// A Button Round under <paramref name="parent"/>, named
        /// <paramref name="name"/>, wearing the theme's square icon button
        /// (Module 50) with its own icon showing <paramref name="icon"/> at
        /// <paramref name="iconSize"/>, centred <paramref name="iconCentre"/>
        /// from the button's centre: overrides of this instance only, so
        /// Button Round's file stays unwritten. The caller places it, its rect
        /// <see cref="HudButtonSize"/> square, holding the sprite whole with
        /// its shadow margin, so the face draws at its painted size. The HUD's
        /// Menu and Restart and the top bar's avatar and cog are all made here.
        /// </summary>
        private static RectTransform AddIconButton(
            RectTransform parent, Sources sources, string name, Sprite icon, Vector2 iconSize, Vector2 iconCentre)
        {
            var button = Nest(sources.ButtonRound, parent);
            button.name = name;
            Record(button.gameObject);
            WearThemeSurface(Single<Button>(button.gameObject, ButtonRoundName), sources, ThemeSurface.IconButton);
            SetRoundIcon(button, icon);

            var glyph = (RectTransform)button.Find(ButtonRoundIconName);
            glyph.anchorMin = new Vector2(AnchorMid, AnchorMid);
            glyph.anchorMax = new Vector2(AnchorMid, AnchorMid);
            glyph.pivot = new Vector2(AnchorMid, AnchorMid);
            glyph.anchoredPosition = iconCentre;
            glyph.sizeDelta = iconSize;
            Record(glyph);
            return button;
        }

        /// <summary>
        /// The size and the centre, from the button's centre, of a glyph on
        /// the square icon button: its drawn shape <see cref="HudGlyphShare"/>
        /// of the face's height without its lip, centred on that part of the
        /// face, whatever margin the glyph's file leaves round its shape.
        /// </summary>
        private static (Vector2 Size, Vector2 Centre) HudGlyphFit(Sprite icon) =>
            GlyphBounds.Fit(GlyphBounds.Of(icon), icon.rect.width / icon.rect.height, HudGlyphHeight, new Vector2(0f, HudFaceCentreRaise));

        /// <summary>
        /// Gives a nested button's face the theme's <paramref name="surface"/>
        /// (Module 50): the first theme's sprite, drawn whole, with no pressed
        /// or disabled sprite of its own — the press scales it (Module 47) —
        /// and a <see cref="UiThemeSprite"/> that swaps it for each screen's
        /// theme at runtime. Overrides of the instance only.
        /// </summary>
        private static void WearThemeSurface(Button button, Sources sources, ThemeSurface surface)
        {
            var face = FaceOf(button, $"the theme's {surface}");
            face.sprite = sources.Theme.SurfaceOf(surface);
            face.type = Image.Type.Simple;
            Record(face);

            var looks = button.spriteState;
            looks.pressedSprite = null;
            looks.disabledSprite = null;
            looks.highlightedSprite = null;
            looks.selectedSprite = null;
            button.spriteState = looks;
            Record(button);

            var themeSprite = face.gameObject.AddComponent<UiThemeSprite>();
            using (var serialized = new SerializedObject(themeSprite))
            {
                Property(serialized, ThemeSurfaceField).intValue = (int)surface;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            SetReferences(themeSprite, (ThemeSpriteTargetField, face));
        }

        /// <summary>
        /// Draws <paramref name="pill"/> as a theme pill (Module 50): the
        /// white rounded shape, 9-sliced so its ends are half its height
        /// round, tinted the theme's <paramref name="role"/> by a
        /// <see cref="UiTint"/> — deep for the HUD's pills, ink for a joker's
        /// caption.
        /// </summary>
        private static void AddThemePill(RectTransform pill, Sources sources, UiColorRole role)
        {
            var shape = sources.RoundedShape;
            var image = AddSliced(pill, shape, OwnColorsHex, shape.border.x / (pill.sizeDelta.y / 2f));
            AddTint(pill.gameObject, image, role);
        }

        /// <summary>
        /// A pill group's icon named <paramref name="name"/> on
        /// <paramref name="pill"/>: <paramref name="height"/> high at the
        /// sprite's own aspect, anchored at the pill's centre with its pivot
        /// at its left, drawn in its own colours. Its
        /// <see cref="PillGroup"/> places it.
        /// </summary>
        private static RectTransform AddGroupIcon(RectTransform pill, string name, Sprite sprite, float height)
        {
            var width = height * sprite.rect.width / sprite.rect.height;
            var icon = UiBuilder.CreateRect(name, pill);
            UiBuilder.Place(icon, new Vector2(AnchorMid, AnchorMid), Vector2.zero, new Vector2(width, height));
            icon.pivot = new Vector2(AnchorLow, AnchorMid);
            UiBuilder.AddIcon(icon, sprite, ParseColor(IconColorHex));
            return icon;
        }

        /// <summary>
        /// A pill group's label rect named <paramref name="name"/> on
        /// <paramref name="pill"/>: the pill's full height, anchored at its
        /// centre with its pivot at its left. Its <see cref="PillGroup"/>
        /// sets its width and place.
        /// </summary>
        private static RectTransform AddGroupLabelRect(RectTransform pill, string name)
        {
            var rect = UiBuilder.CreateRect(name, pill);
            rect.anchorMin = new Vector2(AnchorMid, AnchorLow);
            rect.anchorMax = new Vector2(AnchorMid, AnchorHigh);
            rect.pivot = new Vector2(AnchorLow, AnchorMid);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        /// <summary>
        /// Adds the <see cref="PillGroup"/> that centres
        /// <paramref name="icon"/> and <paramref name="label"/> together on
        /// <paramref name="pill"/>, the label left aligned, and lays it out
        /// for the placeholder text, so the prefab is saved as it shows.
        /// </summary>
        private static void AddPillGroup(
            RectTransform pill, RectTransform icon, TMP_Text label, float padding, bool fitsPill, bool holdsWidestDigits)
        {
            label.alignment = TextAlignmentOptions.MidlineLeft;
            var group = pill.gameObject.AddComponent<PillGroup>();
            SetReferences(group, (IconField, icon), (LabelField, label));
            using (var serialized = new SerializedObject(group))
            {
                Property(serialized, GapField).floatValue = PillGroupGap;
                Property(serialized, PaddingField).floatValue = padding;
                Property(serialized, FitsPillField).boolValue = fitsPill;
                Property(serialized, HoldsWidestDigitsField).boolValue = holdsWidestDigits;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            group.Fit();
        }

        /// <summary>
        /// The level's joker bar (Module 40): a row, fitted to the bottom band,
        /// of the Clock, the Rocket and the Broom, left to right.
        /// </summary>
        private static GameObject BuildJokerBar(Scene scene, Sources sources)
        {
            var root = CreateRoot(JokerBarName, scene, sources.Layer);
            var row = AddBandRow(root.transform, new Vector2(JokerRowWidth, JokerRowHeight));

            var clock = BuildJokerSlot(row, sources, JokerKind.Clock, -JokerPitch);
            var rocket = BuildJokerSlot(row, sources, JokerKind.Rocket, 0f);
            var broom = BuildJokerSlot(row, sources, JokerKind.Broom, JokerPitch);

            var bar = root.AddComponent<JokerBarView>();
            SetReferences(bar, (ClockField, clock), (RocketField, rocket), (BroomField, broom));
            return root;
        }

        /// <summary>
        /// One joker's slot (Module 50), <paramref name="x"/> from the row's
        /// centre, as large as the round button's sprite: the lift, raised
        /// while selected, holding the round glow (hidden; shown while marked,
        /// Module 43) and the round ring (hidden) behind a Button Primary
        /// instance wearing the theme's round joker button, with its own label
        /// switched off; on the button, the joker's icon from the Joker Icons
        /// asset centred on the face, the count badge at the face's top right
        /// and, in its place, the small padlock (hidden; Module 43); and,
        /// over the button's foot in the lift, the caption (hidden): an ink
        /// pill with the coin (hidden) and the price or unlock level centred
        /// on it by its <see cref="PillGroup"/>. The badge and the padlock are
        /// on the button, so they pulse and press with it. The button sits in
        /// the pulse rect, stretched over the slot inside the lift
        /// (Module 47): the mark scales the pulse rect, a press the button,
        /// the selection raises the lift.
        /// </summary>
        private static JokerBarButton BuildJokerSlot(RectTransform row, Sources sources, JokerKind kind, float x)
        {
            var config = sources.Config;
            var slot = UiBuilder.CreateRect(kind.ToString(), row);
            UiBuilder.PlaceCentered(slot, new Vector2(JokerButtonWidth, JokerButtonHeight));
            slot.anchoredPosition = new Vector2(x, JokerSlotY);

            var lift = UiBuilder.CreateRect(LiftName, slot);
            UiBuilder.Stretch(lift);
            var faceCentre = new Vector2(0f, JokerFaceRaise);

            // First under the lift, so it draws behind the ring and the
            // button; JokerBarButton sets its colour while it pulses. Wider
            // than the slot, so it is no raycast target: a press beside the
            // button stays the neighbour's.
            var glow = UiBuilder.CreateRect(GlowName, lift);
            UiBuilder.Place(glow, new Vector2(AnchorMid, AnchorMid), faceCentre, new Vector2(JokerGlowSize, JokerGlowSize));
            var glowImage = UiBuilder.AddIcon(glow, sources.RoundGlow, config.MarkedGlowColor);
            glow.gameObject.SetActive(false);

            // A disc behind the face, larger by the outset: the face covers
            // its middle, so it shows as a ring.
            var ring = UiBuilder.CreateRect(RingName, lift);
            var ringSize = JokerFaceDiameter + 2f * JokerRingOutset;
            UiBuilder.Place(ring, new Vector2(AnchorMid, AnchorMid), faceCentre, new Vector2(ringSize, ringSize));
            var ringImage = UiBuilder.AddIcon(ring, sources.CircleShape, ParseColor(PanelColorHex));
            AddTint(ring.gameObject, ringImage, UiColorRole.JokerSelected);
            ring.gameObject.SetActive(false);

            // Module 47: the mark's pulse scales this rect, stretched over the
            // slot as the button was, so the button's own scale is its press's.
            var pulse = UiBuilder.CreateRect(PulseName, lift);
            UiBuilder.Stretch(pulse);

            var button = Nest(sources.ButtonPrimary, pulse);
            button.name = ButtonName;
            UiBuilder.Stretch(button);
            Record(button);
            Record(button.gameObject);
            var buttonComponent = Single<Button>(button.gameObject, ButtonPrimaryName);
            WearThemeSurface(buttonComponent, sources, ThemeSurface.JokerButton);
            var ownLabel = Single<TMP_Text>(button.gameObject, ButtonPrimaryName);
            ownLabel.gameObject.SetActive(false);
            Record(ownLabel.gameObject);

            var icon = UiBuilder.CreateRect(IconName, button);
            UiBuilder.Place(icon, new Vector2(AnchorMid, AnchorMid), faceCentre, new Vector2(JokerIconSize, JokerIconSize));
            var iconImage = UiBuilder.AddIcon(icon, sources.JokerIcons.IconOf(kind), config.IconColor);

            var corner = faceCentre + new Vector2(JokerCornerOffset, JokerCornerOffset);
            var lockIcon = AddLock(button, sources, JokerLockSize);
            ((RectTransform)lockIcon.transform).anchoredPosition = corner;

            // The count on a disc in the theme's ink.
            var badge = UiBuilder.CreateRect(BadgeName, button);
            UiBuilder.Place(badge, new Vector2(AnchorMid, AnchorMid), corner, new Vector2(JokerBadgeSize, JokerBadgeSize));
            var badgeImage = UiBuilder.AddIcon(badge, sources.CircleShape, ParseColor(PanelColorHex));
            AddTint(badge.gameObject, badgeImage, UiColorRole.Ink);
            var countRect = UiBuilder.CreateRect(CountName, badge);
            UiBuilder.Stretch(countRect);
            var placeholder = new JokerButton(JokerBadge.Count, CountPlaceholder, true, 0, false);
            var countLabel = AddText(countRect, sources, LevelHudTexts.JokerBadge(placeholder, config), JokerBadgeFontSize, HudTextColorHex);
            countLabel.color = config.JokerBadgeTextColor;

            // Over the button's foot, after the pulse so it draws in front of
            // the button: an ink pill as wide as the coin and the price, or
            // the unlock level alone, plus its padding.
            var caption = UiBuilder.CreateRect(CaptionName, lift);
            UiBuilder.Place(
                caption, new Vector2(AnchorMid, AnchorMid), new Vector2(0f, JokerCaptionY), new Vector2(JokerCaptionHeight, JokerCaptionHeight));
            AddThemePill(caption, sources, UiColorRole.Ink);
            var coinRect = AddGroupIcon(caption, CoinName, sources.Coin, JokerCaptionHeight * JokerCoinHeightShare);
            var coin = coinRect.gameObject;
            coin.SetActive(false);
            var captionText = AddGroupLabelRect(caption, CaptionLabelName);
            var lockedPlaceholder = new JokerButton(JokerBadge.Locked, LevelNumberPlaceholder, false, 0, false);
            var captionLabel = AddText(
                captionText, sources, LevelHudTexts.JokerBadge(lockedPlaceholder, config), JokerCaptionFontSize, HudTextColorHex);
            captionLabel.color = config.JokerBadgeTextColor;
            AddPillGroup(caption, coinRect, captionLabel, JokerCaptionPadding, true, false);
            caption.gameObject.SetActive(false);

            var view = slot.gameObject.AddComponent<JokerBarButton>();
            SetReferences(
                view,
                (ButtonField, buttonComponent),
                (LiftField, lift),
                (PulseField, pulse),
                (RingField, ring.gameObject),
                (IconField, iconImage),
                (LockIconField, lockIcon),
                (GlowField, glowImage),
                (CountBadgeField, badge.gameObject),
                (CountLabelField, countLabel),
                (CaptionField, caption.gameObject),
                (CoinField, coin),
                (CaptionLabelField, captionLabel));
            SetFloat(view, SelectedRaiseField, JokerRaise);
            return view;
        }

        /// <summary>
        /// The level's interface (Modules 40 and 41), set as
        /// <see cref="LevelUi.Show"/> leaves it: the Level HUD along the top and
        /// the Joker Bar along the bottom — <see cref="LevelUi.PlaceBands"/>
        /// anchors both to their bands at runtime — and every overlay, the
        /// result panel and the confirmation among them, hidden under
        /// Overlays, a direct child of the root so the scrims cover everything. Its root
        /// is saved inactive, so only <see cref="LevelUi.Show"/> opens it.
        /// </summary>
        private static GameObject BuildLevelUi(
            Scene scene, Sources sources, GameObject hudAsset, GameObject jokerBarAsset, LevelOverlayAssets overlayAssets)
        {
            var root = CreateRoot(LevelUiName, scene, sources.Layer);

            var hud = Nest(hudAsset, root.transform);
            TopStretch(hud, 0f, 0f, HudRowHeight);
            Record(hud);

            var bar = Nest(jokerBarAsset, root.transform);
            BottomStretch(bar, 0f, 0f, JokerRowHeight);
            Record(bar);

            var overlays = UiBuilder.CreateRect(OverlaysName, root.transform);
            UiBuilder.Stretch(overlays);

            // The level's panels first: the stack's overlays are moved last
            // when they open (Module 41).
            var result = NestStretched(overlayAssets.Result, overlays, false);
            var confirm = NestStretched(overlayAssets.Confirm, overlays, false);
            var notEnoughGold = NestStretched(overlayAssets.NotEnoughGold, overlays, false);
            var goldPacks = NestStretched(overlayAssets.GoldPacks, overlays, false);
            var testPurchase = NestStretched(overlayAssets.TestPurchase, overlays, false);
            var message = NestStretched(overlayAssets.Message, overlays, false);

            var coinFlight = AddCoinFlight(root.transform, sources);

            var levelUi = root.AddComponent<LevelUi>();
            SetReferences(
                levelUi,
                (ConfigField, sources.Config),
                (HudField, Single<LevelHud>(hud.gameObject, LevelHudName)),
                (JokerBarField, Single<JokerBarView>(bar.gameObject, JokerBarName)),
                (NotEnoughGoldField, Single<NotEnoughGoldOverlay>(notEnoughGold.gameObject, NotEnoughGoldOverlayName)),
                (GoldPacksField, Single<GoldPacksOverlay>(goldPacks.gameObject, GoldPacksOverlayName)),
                (TestPurchaseField, Single<TestPurchaseOverlay>(testPurchase.gameObject, TestPurchaseOverlayName)),
                (MessageField, Single<MessageOverlay>(message.gameObject, MessageOverlayName)),
                (ResultOverlayField, Single<ResultOverlay>(result.gameObject, ResultOverlayName)),
                (ConfirmOverlayField, Single<ConfirmOverlay>(confirm.gameObject, ConfirmOverlayName)),
                (CoinFlightField, coinFlight));

            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// The row a band holds, centred at <paramref name="designSize"/>, with
        /// a <see cref="BandFit"/> that scales it down to the band.
        /// </summary>
        private static RectTransform AddBandRow(Transform band, Vector2 designSize)
        {
            var row = UiBuilder.CreateRect(RowName, band);
            UiBuilder.PlaceCentered(row, designSize);
            var fit = row.gameObject.AddComponent<BandFit>();
            using (var serialized = new SerializedObject(fit))
            {
                Property(serialized, DesignSizeField).vector2Value = designSize;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return row;
        }
    }
}
