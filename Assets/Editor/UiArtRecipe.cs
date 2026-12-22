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
        /// 148 (Module 50). Its lip hangs below the disc, as in the design.
        /// </summary>
        public const int JokerButtonPixels = 148;

        /// <summary>The round joker button's lip.</summary>
        public const int JokerButtonLipPixels = 10;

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

        /// <summary>The main button's lip.</summary>
        public const int MainButtonLipPixels = 14;

        /// <summary>The secondary button's corner.</summary>
        public const int SecondaryButtonCornerPixels = 50;

        /// <summary>The secondary button's lip.</summary>
        public const int SecondaryButtonLipPixels = 11;

        /// <summary>The tag's corner.</summary>
        public const int TagCornerPixels = 24;

        /// <summary>The tag's lip.</summary>
        public const int TagLipPixels = 5;

        /// <summary>The tag's rim line, thinner than a button's on its smaller face.</summary>
        public const int TagRimPixels = 2;

        /// <summary>The light inner panel's corner; it has no lip, no rim and no shadow.</summary>
        public const int LightPanelCornerPixels = 36;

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

        /// <summary>How many samples per side each pixel of the cog takes for its edge's coverage.</summary>
        public const int CogSamplesPerSide = 4;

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
