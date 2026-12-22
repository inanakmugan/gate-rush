namespace GateRush.Runtime
{
    /// <summary>
    /// The measures of the popup's one shape (Module 50), in canvas units on
    /// the 1080 x 1920 reference: the body, its band and title, the deep line
    /// round the light panel, the panel's insets, and the buttons under it.
    /// One home for the two places that draw a popup, so they cannot drift
    /// apart: the editor's builder, which writes every popup prefab, and
    /// <see cref="IntroductionCard"/>, which builds its card from code
    /// because it draws the mechanics with the game's own art (D46).
    /// <c>UiArtRecipe</c> paints the light panel and the main button with
    /// the pixel measures here.
    /// </summary>
    public static class PopupArt
    {
        /// <summary>A popup body's width.</summary>
        public const float Width = 880f;

        /// <summary>How far the panel's deep line stands in from the body's sides.</summary>
        public const float SideMargin = 35f;

        /// <summary>The deep line round the light panel, on every side.</summary>
        public const float DeepLine = 5f;

        /// <summary>The band from the body's top to the deep line's: the title stands in it.</summary>
        public const float BandHeight = 132f;

        /// <summary>From the deep line's foot to the first row of buttons.</summary>
        public const float ButtonsGap = 40f;

        /// <summary>From the last button's foot, or the deep line's with no button, to the top of the tray's lip.</summary>
        public const float FootGap = 34f;

        /// <summary>From the last button's foot to the body's foot: the gap and the tray's lip.</summary>
        public const float FootHeight = FootGap + TrayArt.LipPixels;

        /// <summary>The title's top, down from the body's, and its height: one line in the band.</summary>
        public const float TitleTop = 37f;

        /// <inheritdoc cref="TitleTop"/>
        public const float TitleHeight = 90f;

        /// <summary>The title's largest and smallest size: it shrinks to fit the room it has.</summary>
        public const float TitleFontSize = 72f;

        /// <summary>A popup button's label: a main, secondary or green button's, the intro card's Got it included.</summary>
        public const float ButtonLabelFontSize = 72f;

        /// <summary>The red button's label, smaller since its face is lower.</summary>
        public const float RedButtonLabelFontSize = 58f;

        /// <inheritdoc cref="TitleFontSize"/>
        public const float TitleMinFontSize = 44f;

        /// <summary>The title's inset from each side of the body when the popup has no X.</summary>
        public const float TitleInset = 40f;

        /// <summary>A popup's main and secondary buttons: their face and lip.</summary>
        public const float ButtonHeight = 158f;

        /// <summary>The space between the panel's top and bottom edges and its first and last rows.</summary>
        public const float PanelInset = 40f;

        /// <summary>The space between two rows of the panel.</summary>
        public const float RowSpacing = 24f;

        /// <summary>The light panel's corner, in pixels: it is drawn at one pixel per unit.</summary>
        public const int LightPanelCornerPixels = 36;

        /// <summary>The main button's lip under its face, in pixels: its label stands half of it higher.</summary>
        public const int MainButtonLipPixels = 14;

        /// <summary>The gold tag's lip under its face, in pixels: its text stands on the face above it.</summary>
        public const int TagLipPixels = 5;

        /// <summary>The light panel's width in a body <paramref name="bodyWidth"/> wide.</summary>
        public static float PanelWidth(float bodyWidth) => bodyWidth - 2f * (SideMargin + DeepLine);
    }
}
