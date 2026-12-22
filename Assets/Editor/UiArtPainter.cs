using System;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>The four colours a raised surface is painted in, and its shadow's.</summary>
    public readonly struct SurfaceColors
    {
        /// <summary>Creates the colours of one surface.</summary>
        public SurfaceColors(Color rim, Color high, Color body, Color deep, Color shadow)
        {
            Rim = rim;
            High = high;
            Body = body;
            Deep = deep;
            Shadow = shadow;
        }

        /// <summary>The thin light line along the top.</summary>
        public Color Rim { get; }

        /// <summary>The top of the gradient.</summary>
        public Color High { get; }

        /// <summary>The foot of the gradient.</summary>
        public Color Body { get; }

        /// <summary>The lip under the face.</summary>
        public Color Deep { get; }

        /// <summary>The soft shadow's colour; its strength is <see cref="UiArtRecipe.ShadowAlpha"/>.</summary>
        public Color Shadow { get; }
    }

    /// <summary>
    /// Paints Module 50's interface shapes (D84): a raised surface is a
    /// rounded face with a vertical gradient from high to body, a thin rim
    /// line along its top, a solid lip in deep under it and a soft shadow; the
    /// white shapes are tinted at runtime. All measures come from
    /// <see cref="UiArtRecipe"/>, the colours from the caller.
    /// </summary>
    /// <remarks>
    /// <para><b>The tray</b> is 9-sliced. Its gradient runs in the top
    /// <see cref="UiArtRecipe.TrayGradientRows"/> rows of the stretchable
    /// middle, one even step per row, so stretched to any height it still
    /// covers about the top 30 percent and its steps stay even. Above it, in
    /// the top border, the face is high; below it, body.</para>
    /// <para><b>Buttons</b> are drawn at their size, unsliced, with the
    /// gradient over the whole face.</para>
    /// <para><b>Determinism.</b> Only double-precision arithmetic,
    /// <c>Math.Sqrt</c>, <c>Min</c>, <c>Max</c> and <c>Floor</c>, each value
    /// rounded to a byte with an explicit midpoint rule: the same colours
    /// always paint the same bytes.</para>
    /// </remarks>
    public static class UiArtPainter
    {
        /// <summary>The 9-sliced tray of the board, in <paramref name="colors"/>.</summary>
        public static ArtImage PaintTray(SurfaceColors colors)
        {
            const int pad = UiArtRecipe.ShadowPadPixels;
            const int corner = UiArtRecipe.TrayCornerPixels;
            const int lip = UiArtRecipe.TrayLipPixels;
            var width = 2 * (pad + corner) + UiArtRecipe.TrayMiddleWidthPixels;
            var top = pad + corner;
            var bottom = pad + lip + corner;
            var height = top + UiArtRecipe.TrayMiddleHeightPixels + bottom;
            var border = new Vector4(pad + corner, bottom, pad + corner, top);

            // The middle's top, in pixels from the bottom.
            double middleTop = height - top;

            return PaintRaised(
                width, height, border, corner, lip, UiArtRecipe.TrayRimPixels, colors,
                y => TrayGradient(middleTop - y));

            // 0 at the face's top through the top border, rising one even step
            // per row of the middle's gradient rows, then 1 (body).
            double TrayGradient(double belowMiddleTop)
            {
                if (belowMiddleTop <= 0.0)
                {
                    return 0.0;
                }

                var row = Math.Floor(belowMiddleTop);
                return Clamp01((row + 0.5) / UiArtRecipe.TrayGradientRows);
            }
        }

        /// <summary>The square icon button in <paramref name="colors"/>, unsliced, with its shadow margin.</summary>
        public static ArtImage PaintIconButton(SurfaceColors colors)
        {
            const int pad = UiArtRecipe.ShadowPadPixels;
            const int side = UiArtRecipe.IconButtonPixels;
            var size = side + 2 * pad;
            double faceTop = size - pad;
            double faceHeight = side - UiArtRecipe.IconButtonLipPixels;

            return PaintRaised(
                size, size, Vector4.zero, UiArtRecipe.IconButtonCornerPixels, UiArtRecipe.IconButtonLipPixels,
                UiArtRecipe.ButtonRimPixels, colors, y => Clamp01((faceTop - y) / faceHeight));
        }

        /// <summary>The round joker button in <paramref name="colors"/>, unsliced, with its shadow margin.</summary>
        public static ArtImage PaintJokerButton(SurfaceColors colors)
        {
            const int pad = UiArtRecipe.ShadowPadPixels;
            const int diameter = UiArtRecipe.JokerButtonPixels;
            const int lip = UiArtRecipe.JokerButtonLipPixels;
            var width = diameter + 2 * pad;
            var height = diameter + lip + 2 * pad;
            double faceTop = height - pad;

            return PaintRaised(
                width, height, Vector4.zero, diameter / 2.0, lip, UiArtRecipe.ButtonRimPixels, colors,
                y => Clamp01((faceTop - y) / diameter));
        }

        /// <summary>A white rounded rectangle filling its square, 9-sliced at its corner.</summary>
        public static ArtImage PaintRoundedShape()
        {
            const int size = UiArtRecipe.RoundedShapePixels;
            const int corner = UiArtRecipe.RoundedShapeCornerPixels;
            var half = size / 2.0;
            return PaintWhite(size, size, new Vector4(corner, corner, corner, corner), (x, y) => SdRoundedBox(x - half, y - half, half, half, corner));
        }

        /// <summary>A white disc filling its square.</summary>
        public static ArtImage PaintCircleShape()
        {
            const int size = UiArtRecipe.CircleShapePixels;
            var half = size / 2.0;
            return PaintWhite(size, size, Vector4.zero, (x, y) => Length(x - half, y - half) - half);
        }

        /// <summary>
        /// A raised surface filling <paramref name="width"/> x
        /// <paramref name="height"/> less the shadow margin on every side: the
        /// face on top, rounded by <paramref name="corner"/>, the lip as the
        /// face moved down by <paramref name="lip"/>, and the shadow as both
        /// moved down by the shadow's offset and softened.
        /// <paramref name="gradientAt"/> gives the face's mix from high (0) to
        /// body (1) for a row's centre.
        /// </summary>
        private static ArtImage PaintRaised(
            int width, int height, Vector4 border, double corner, double lip, double rim, SurfaceColors colors,
            Func<double, double> gradientAt)
        {
            double pad = UiArtRecipe.ShadowPadPixels;
            var halfWidth = (width - 2.0 * pad) / 2.0;
            var faceHalfHeight = (height - 2.0 * pad - lip) / 2.0;
            var centerX = width / 2.0;
            var faceCenterY = pad + lip + faceHalfHeight;

            double Face(double x, double y) => SdRoundedBox(x - centerX, y - faceCenterY, halfWidth, faceHalfHeight, corner);
            double Shape(double x, double y) => Math.Min(Face(x, y), Face(x, y + lip));

            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
            {
                for (var i = 0; i < width; i++)
                {
                    var x = i + 0.5;
                    var y = j + 0.5;

                    var shadow = UiArtRecipe.ShadowAlpha * Smooth(Clamp01(0.5 - Shape(x, y + UiArtRecipe.ShadowOffsetPixels) / UiArtRecipe.ShadowSoftPixels));
                    var lipCover = Coverage(Face(x, y + lip));
                    var faceCover = Coverage(Face(x, y));

                    // The rim is the band of the face that the face moved down
                    // by the rim's width no longer covers: it follows the top
                    // edge round the corners and thins away down the sides.
                    var rimShare = 1.0 - Coverage(Face(x, y + rim));
                    var face = Mix(Mix(colors.High, colors.Body, gradientAt(y)), colors.Rim, rimShare);

                    var (r, g, b, a) = Over((colors.Shadow.r, colors.Shadow.g, colors.Shadow.b, shadow), colors.Deep, lipCover);
                    (r, g, b, a) = Over((r, g, b, a), face, faceCover);
                    pixels[j * width + i] = new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(a));
                }
            }

            return new ArtImage(width, height, pixels, border);
        }

        /// <summary>A white shape, its alpha the coverage of <paramref name="sd"/>; RGB stays white where it is clear, so filtering pulls in no dark fringe.</summary>
        private static ArtImage PaintWhite(int width, int height, Vector4 border, Func<double, double, double> sd)
        {
            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
            {
                for (var i = 0; i < width; i++)
                {
                    pixels[j * width + i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, ToByte(Coverage(sd(i + 0.5, j + 0.5))));
                }
            }

            return new ArtImage(width, height, pixels, border);
        }

        /// <summary>
        /// <paramref name="top"/> at <paramref name="cover"/> over a straight
        /// alpha colour. Where nothing lay beneath, the colour is
        /// <paramref name="top"/>'s, so a clear pixel never keeps a stray RGB.
        /// </summary>
        private static (double r, double g, double b, double a) Over((double r, double g, double b, double a) under, Color top, double cover)
        {
            var a = cover + under.a * (1.0 - cover);
            if (!(a > 0.0))
            {
                return (top.r, top.g, top.b, 0.0);
            }

            var underShare = under.a * (1.0 - cover) / a;
            var topShare = cover / a;
            return (top.r * topShare + under.r * underShare, top.g * topShare + under.g * underShare, top.b * topShare + under.b * underShare, a);
        }

        private static Color Mix(Color from, Color to, double t)
        {
            var s = (float)Clamp01(t);
            return new Color(from.r + (to.r - from.r) * s, from.g + (to.g - from.g) * s, from.b + (to.b - from.b) * s, 1f);
        }

        private static double Coverage(double sd) => Clamp01(0.5 - sd / UiArtRecipe.AntiAliasPixels);

        private static double SdRoundedBox(double x, double y, double hx, double hy, double radius)
        {
            var r = Math.Min(radius, Math.Min(hx, hy));
            var dx = Math.Abs(x) - (hx - r);
            var dy = Math.Abs(y) - (hy - r);
            return Length(Math.Max(dx, 0.0), Math.Max(dy, 0.0)) + Math.Min(Math.Max(dx, dy), 0.0) - r;
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

        private static double Smooth(double t) => t * t * (3.0 - 2.0 * t);

        private static double Clamp01(double value) => value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;

        private static byte ToByte(double value) => (byte)Math.Round(Clamp01(value) * 255.0, MidpointRounding.AwayFromZero);
    }
}
