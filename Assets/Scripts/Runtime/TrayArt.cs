namespace GateRush.Runtime
{
    /// <summary>
    /// The measures the board's tray sprite is painted with (Module 50) that
    /// the board also needs to place it: one home for both, so the painted
    /// shadow and lip and where the board expects them cannot drift apart.
    /// <c>UiArtRecipe</c> paints with them; <see cref="BoardView"/> sizes the
    /// tray by them.
    /// </summary>
    public static class TrayArt
    {
        /// <summary>
        /// The reference canvas's cell, in units: a six-wide board's cell on
        /// the 1080-wide canvas, 1080 / 7.5. The tray is drawn at one sprite
        /// pixel per unit at this cell, and scales with the cell.
        /// </summary>
        public const float ReferenceCellPixels = 144f;

        /// <summary>The clear margin around a painted surface that holds its shadow, in pixels: the offset and the softness.</summary>
        public const int ShadowPadPixels = 16;

        /// <summary>The tray's lip under its face, in pixels.</summary>
        public const int LipPixels = 14;
    }
}
