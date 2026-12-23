using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// The measures of Module 50's interface shapes and skies, as named
    /// constants: the spec's corners, lips and sizes in units of the
    /// 1080 x 1920 reference canvas, which the shapes are drawn at one pixel
    /// per unit, and the look of the shadow, the rim and the skies' blur.
    /// <see cref="UiArtPainter"/> and <see cref="SkyPainter"/> read them; a
    /// change here takes effect at the next <i>Build UI Art</i>.
    /// </summary>
    public static class UiArtRecipe
    {
        /// <summary>The edge's anti-aliasing width, in pixels.</summary>
        public const double AntiAliasPixels = 1.0;

        /// <summary>How far a surface's soft shadow falls below it, in pixels.</summary>
        public const double ShadowOffsetPixels = 6.0;

        /// <summary>How soft the shadow's edge is, in pixels.</summary>
        public const double ShadowSoftPixels = 10.0;

        /// <summary>The shadow's strength at its middle, from 0 to 1.</summary>
        public const double ShadowAlpha = 0.3;

        /// <summary>The clear margin around a surface that holds its shadow, in pixels: the offset and the softness.</summary>
        public const int ShadowPadPixels = Runtime.TrayArt.ShadowPadPixels;

        /// <summary>The tray's and the popup body's corner (the spec's 52 to 64).</summary>
        public const int TrayCornerPixels = 58;

        /// <summary>The tray's and the popup body's lip.</summary>
        public const int TrayLipPixels = Runtime.TrayArt.LipPixels;

        /// <summary>The tray's and the popup body's rim line.</summary>
        public const int TrayRimPixels = 4;

        /// <summary>
        /// The tray's stretchable middle, top to bottom: at least 16 pixels
        /// (Module 50), so the gradient stretched across it keeps even steps.
        /// </summary>
        public const int TrayMiddleHeightPixels = 40;

        /// <summary>The rows of the middle the high-to-body gradient takes: 30 percent of it, the spec's top 30 percent.</summary>
        public const int TrayGradientRows = 12;

        /// <summary>The tray's stretchable middle, side to side.</summary>
        public const int TrayMiddleWidthPixels = 16;

        /// <summary>The square icon button's side, lip included.</summary>
        public const int IconButtonPixels = 128;

        /// <summary>The square icon button's corner.</summary>
        public const int IconButtonCornerPixels = 38;

        /// <summary>The square icon button's lip.</summary>
        public const int IconButtonLipPixels = 9;

        /// <summary>
        /// The round joker button's diameter, the width of the whole button:
        /// 176 (Module 50). Its lip hangs below the disc, as in the design.
        /// </summary>
        public const int JokerButtonPixels = 176;

        /// <summary>The round joker button's lip.</summary>
        public const int JokerButtonLipPixels = 11;

        /// <summary>A button's rim line.</summary>
        public const int ButtonRimPixels = 3;

        /// <summary>
        /// The light inner panel's stretchable middle, top to bottom: its
        /// gradient takes every row, from the panel's top colour to its foot's.
        /// </summary>
        public const int SurfaceMiddleHeightPixels = 32;

        /// <summary>The light inner panel's stretchable middle, side to side.</summary>
        public const int SurfaceMiddleWidthPixels = 16;

        /// <summary>
        /// The stretchable middle, side to side, of a shape baked at one
        /// height (the cards, the buttons, the tag, the streak's fill, the
        /// fixed row): its columns are all alike, so two pixels hold them and
        /// the atlas keeps its room.
        /// </summary>
        public const int BakedMiddleWidthPixels = 2;

        /// <summary>The share of the main button's face, from its top, at which it passes its middle colour (Module 50: 62 percent).</summary>
        public const double MainButtonMiddleStop = 0.62;

        /// <summary>How strongly the main button's light line covers its face: about two thirds (Module 50).</summary>
        public const double MainButtonRimStrength = 2.0 / 3.0;

        /// <summary>The card's corner (Module 50).</summary>
        public const int CardCornerPixels = 44;

        /// <summary>The card's lip.</summary>
        public const int CardLipPixels = 11;

        /// <summary>The main button's corner.</summary>
        public const int MainButtonCornerPixels = 58;

        /// <summary>The main button's lip: <see cref="Runtime.PopupArt"/>'s, where the introduction card reads it too.</summary>
        public const int MainButtonLipPixels = Runtime.PopupArt.MainButtonLipPixels;

        /// <summary>The secondary button's corner.</summary>
        public const int SecondaryButtonCornerPixels = 50;

        /// <summary>The secondary button's lip.</summary>
        public const int SecondaryButtonLipPixels = 11;

        /// <summary>The tag's corner.</summary>
        public const int TagCornerPixels = 24;

        /// <summary>The tag's lip: <see cref="Runtime.PopupArt"/>'s, where the introduction card reads it too.</summary>
        public const int TagLipPixels = Runtime.PopupArt.TagLipPixels;

        /// <summary>The tag's rim line, thinner than a button's on its smaller face.</summary>
        public const int TagRimPixels = 2;

        /// <summary>The light inner panel's corner; it has no lip, no rim and no shadow. <see cref="Runtime.PopupArt"/>'s.</summary>
        public const int LightPanelCornerPixels = Runtime.PopupArt.LightPanelCornerPixels;

        /// <summary>The round green plus button's diameter, the width of the whole button.</summary>
        public const int PlusDiscPixels = 60;

        /// <summary>The round green plus button's lip, below the disc.</summary>
        public const int PlusDiscLipPixels = 4;

        /// <summary>The cog glyph's square, in pixels: drawn large, shown at about 65 units, so its edges stay smooth.</summary>
        public const int CogGlyphPixels = 128;

        /// <summary>The cog's teeth, one pointing straight up.</summary>
        public const int CogTeeth = 6;

        /// <summary>The cog's radius at its teeth's tips.</summary>
        public const double CogTipRadiusPixels = 60.0;

        /// <summary>The cog's radius between its teeth.</summary>
        public const double CogBodyRadiusPixels = 44.0;

        /// <summary>Half a tooth's width where it leaves the body.</summary>
        public const double CogToothBaseHalfWidthPixels = 15.0;

        /// <summary>Half a tooth's width at its tip: narrower, so each tooth tapers.</summary>
        public const double CogToothTipHalfWidthPixels = 11.0;

        /// <summary>The radius of the hole in the cog's middle.</summary>
        public const double CogHoleRadiusPixels = 21.0;

        /// <summary>The red square close button's width, the face and lip (Module 50: 92 by 90).</summary>
        public const int CloseButtonWidthPixels = 92;

        /// <summary>The red square close button's height, its lip included.</summary>
        public const int CloseButtonHeightPixels = 90;

        /// <summary>The red square close button's corner: the icon button's 38 at 128, scaled to its side.</summary>
        public const int CloseButtonCornerPixels = 27;

        /// <summary>The red square close button's lip.</summary>
        public const int CloseButtonLipPixels = 8;

        /// <summary>A switch's track, side to side (Module 50).</summary>
        public const int SwitchTrackWidthPixels = 168;

        /// <summary>A switch's track, top to bottom: its ends are half of it round.</summary>
        public const int SwitchTrackHeightPixels = 84;

        /// <summary>The switch's white knob's diameter.</summary>
        public const int SwitchKnobPixels = 68;

        /// <summary>How far the knob stands inside the track's end.</summary>
        public const int SwitchKnobInsetPixels = 8;

        /// <summary>The chevron glyph's square: drawn large, shown at about 44 units, so its edges stay smooth.</summary>
        public const int ChevronGlyphPixels = 96;

        /// <summary>The chevron's stroke, as a share of its square.</summary>
        public const double ChevronStrokeShare = 0.16;

        /// <summary>The chevron's left end and its tip, as shares of its square, from its bottom left: the right-hand end mirrors the left one about the middle.</summary>
        public const double ChevronArmLeft = 0.32;

        /// <inheritdoc cref="ChevronArmLeft"/>
        public const double ChevronArmBottom = 0.16;

        /// <inheritdoc cref="ChevronArmLeft"/>
        public const double ChevronTipRight = 0.70;

        // The Settings tiles' three white glyphs (settings.png): a speaker
        // with two waves, a phone with vibration marks at its sides, and a
        // shield. Each is drawn on a square of SettingsGlyphPixels, every
        // measure a share of that square from its bottom left.

        /// <summary>The Settings glyphs' square: drawn larger than shown, so their edges stay smooth.</summary>
        public const int SettingsGlyphPixels = 96;

        /// <summary>The speaker's box: its left and right edges, and half its height about the middle.</summary>
        public const double SpeakerBoxLeft = 0.10;

        /// <inheritdoc cref="SpeakerBoxLeft"/>
        public const double SpeakerBoxRight = 0.27;

        /// <inheritdoc cref="SpeakerBoxLeft"/>
        public const double SpeakerBoxHalfHeight = 0.125;

        /// <summary>The speaker's cone, widening from the box to this right edge and this half height.</summary>
        public const double SpeakerConeRight = 0.48;

        /// <inheritdoc cref="SpeakerConeRight"/>
        public const double SpeakerConeHalfHeight = 0.31;

        /// <summary>The waves' centre, on the middle line, and their two radii.</summary>
        public const double SpeakerWaveCentreX = 0.42;

        /// <inheritdoc cref="SpeakerWaveCentreX"/>
        public const double SpeakerInnerWaveRadius = 0.23;

        /// <inheritdoc cref="SpeakerWaveCentreX"/>
        public const double SpeakerOuterWaveRadius = 0.40;

        /// <summary>Half a wave's stroke, and the angle each wave reaches above and below the middle line, in degrees.</summary>
        public const double SpeakerWaveHalfStroke = 0.045;

        /// <inheritdoc cref="SpeakerWaveHalfStroke"/>
        public const double SpeakerWaveHalfAngleDegrees = 50.0;

        /// <summary>The phone's outline: half its width and height about the middle, its corner, and its wall round the screen.</summary>
        public const double PhoneHalfWidth = 0.16;

        /// <inheritdoc cref="PhoneHalfWidth"/>
        public const double PhoneHalfHeight = 0.28;

        /// <inheritdoc cref="PhoneHalfWidth"/>
        public const double PhoneCorner = 0.06;

        /// <inheritdoc cref="PhoneHalfWidth"/>
        public const double PhoneWall = 0.07;

        /// <summary>The vibration marks, two at each side: their distances from the middle, their half heights, and half their stroke.</summary>
        public const double PhoneInnerMarkOffset = 0.25;

        /// <inheritdoc cref="PhoneInnerMarkOffset"/>
        public const double PhoneOuterMarkOffset = 0.36;

        /// <inheritdoc cref="PhoneInnerMarkOffset"/>
        public const double PhoneInnerMarkHalfHeight = 0.14;

        /// <inheritdoc cref="PhoneInnerMarkOffset"/>
        public const double PhoneOuterMarkHalfHeight = 0.08;

        /// <inheritdoc cref="PhoneInnerMarkOffset"/>
        public const double PhoneMarkHalfStroke = 0.035;

        /// <summary>
        /// The shield: half its width, its top, the shoulder where its straight
        /// sides start to curve in, its tip at the foot, and its top corners.
        /// </summary>
        public const double ShieldHalfWidth = 0.27;

        /// <inheritdoc cref="ShieldHalfWidth"/>
        public const double ShieldTop = 0.83;

        /// <inheritdoc cref="ShieldHalfWidth"/>
        public const double ShieldShoulder = 0.52;

        /// <inheritdoc cref="ShieldHalfWidth"/>
        public const double ShieldTip = 0.12;

        /// <inheritdoc cref="ShieldHalfWidth"/>
        public const double ShieldCorner = 0.06;

        /// <summary>The rays' square, drawn small and shown large: a soft shape, so its edges need few pixels.</summary>
        public const int RaysPixels = 192;

        /// <summary>How many rays fan out round the middle.</summary>
        public const int RaysCount = 12;

        /// <summary>A ray's share of its turn: the rest is the clear gap between two rays.</summary>
        public const double RaysWidthShare = 0.45;

        /// <summary>
        /// The rays' strength at the middle, from 0 to 1; it falls in a
        /// straight line to nothing at the edge. The canvas blends in linear
        /// light, so 0.62 here shows the design's gold at about 55 percent
        /// over the white panel, matched by luminance.
        /// </summary>
        public const double RaysAlpha = 0.62;

        /// <summary>The rays' colour: the design's gold, #FFC93C.</summary>
        public static readonly Color32 RaysColour = new Color32(0xFF, 0xC9, 0x3C, 0xFF);

        /// <summary>How far from the coin's centre the rays fade to nothing, in canvas units: their square is shown twice this across.</summary>
        public const float RaysFadeRadius = 330f;

        /// <summary>How many samples per side each pixel of the cog, the chevron and the rays takes for its edge's coverage.</summary>
        public const int GlyphSamplesPerSide = 4;

        /// <summary>The tab bar's band, top to bottom: the bar's height on the reference canvas.</summary>
        public const int TabBandHeightPixels = 220;

        /// <summary>The tab bar's band, side to side: drawn stretched, so a few pixels hold its columns, which are all alike.</summary>
        public const int TabBandWidthPixels = 4;

        /// <summary>The tab bar band's light line along its top.</summary>
        public const int TabBandRimPixels = 4;

        /// <summary>The white rounded shape's side.</summary>
        public const int RoundedShapePixels = 64;

        /// <summary>The white rounded shape's corner, which is also its slice border.</summary>
        public const int RoundedShapeCornerPixels = 24;

        /// <summary>The white disc's diameter.</summary>
        public const int CircleShapePixels = 64;

        /// <summary>Pixels per unit of every shape: one pixel per canvas unit at the UI's 100.</summary>
        public const float ShapePixelsPerUnit = 100f;

        /// <summary>The share of a painting's height the sky is cut from, at its top (Module 50).</summary>
        public const double SkyTopShare = 0.42;

        /// <summary>The sky's width in pixels.</summary>
        public const int SkyWidthPixels = 384;

        /// <summary>
        /// The sky's height in pixels: 384 x 240 holds the cut's 1.6 aspect.
        /// On a 1920-unit screen the height decides, so a sky pixel draws
        /// about 8 units.
        /// </summary>
        public const int SkyHeightPixels = 240;

        /// <summary>
        /// The radius of each box blur pass over the small sky, in pixels:
        /// three passes of 2 spread an edge over about 20 screen units, so
        /// the clouds stay soft shapes.
        /// </summary>
        public const int SkyBlurRadiusPixels = 2;

        /// <summary>How many box blur passes the sky takes: three approach a Gaussian.</summary>
        public const int SkyBlurPasses = 3;

        /// <summary>How far the day sky is drawn towards the theme's body colour, in sRGB, from 0 to 1.</summary>
        public const double SkyBodyBlendDay = 0.15;

        /// <summary>How far the sunset sky is drawn towards the theme's body colour, in sRGB, from 0 to 1.</summary>
        public const double SkyBodyBlendSunset = 0.12;

        /// <summary>How far the night sky is drawn towards the theme's body colour, in sRGB, from 0 to 1.</summary>
        public const double SkyBodyBlendNight = 0.35;

        /// <summary>The blends above by theme, from the first theme to the last: day, sunset, night.</summary>
        public static readonly System.Collections.Generic.IReadOnlyList<double> SkyBodyBlends =
            System.Array.AsReadOnly(new[] { SkyBodyBlendDay, SkyBodyBlendSunset, SkyBodyBlendNight });
    }
}
