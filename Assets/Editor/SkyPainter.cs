using System;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// Makes a level's sky from its theme's painting (Module 50): the top
    /// <see cref="UiArtRecipe.SkyTopShare"/> of the painting, reduced by box
    /// averages to <see cref="UiArtRecipe.SkyWidthPixels"/> x
    /// <see cref="UiArtRecipe.SkyHeightPixels"/>, then blurred by
    /// <see cref="UiArtRecipe.SkyBlurPasses"/> separable box passes in linear
    /// light with clamped edges; <see cref="BlendTowards"/> then draws it
    /// towards the theme's body colour. Nothing blurs at runtime.
    /// </summary>
    /// <remarks>
    /// Pure over pixel arrays, bottom row first as <c>Texture2D</c> holds them.
    /// Each source byte is decoded through one table and each result encoded
    /// with powers rounded to nine decimals, so a platform's last bit never
    /// reaches a byte: the same painting always gives the same sky.
    /// </remarks>
    public static class SkyPainter
    {
        // The sRGB transfer function's constants (IEC 61966-2-1) and the
        // decimals a power is rounded to: a standard and a determinism
        // guard, not look parameters.
        private const double SrgbLinearLimit = 0.04045;
        private const double LinearSrgbLimit = 0.0031308;
        private const double SrgbLinearSlope = 12.92;
        private const double SrgbOffset = 0.055;
        private const double SrgbScale = 1.055;
        private const double SrgbGamma = 2.4;
        private const int StableDecimals = 9;
        private const int Channels = 3;

        /// <summary>The sky of a painting of <paramref name="width"/> x <paramref name="height"/> <paramref name="pixels"/>.</summary>
        /// <exception cref="ArgumentException">The pixels do not match the size, or the painting is smaller than the sky.</exception>
        public static ArtImage Paint(Color32[] pixels, int width, int height) =>
            Paint(pixels, width, height, UiArtRecipe.SkyWidthPixels, UiArtRecipe.SkyHeightPixels, UiArtRecipe.SkyBlurRadiusPixels, UiArtRecipe.SkyBlurPasses);

        /// <summary>The same with the output size and blur given: for the tests, which check it on small images.</summary>
        /// <exception cref="ArgumentException">The pixels do not match the size, or the cut is smaller than the output.</exception>
        public static ArtImage Paint(Color32[] pixels, int width, int height, int outWidth, int outHeight, int radius, int passes)
        {
            if (pixels == null || pixels.Length != width * height)
            {
                throw new ArgumentException("The pixels do not match the painting's size.", nameof(pixels));
            }

            var cutHeight = (int)Math.Round(height * UiArtRecipe.SkyTopShare, MidpointRounding.AwayFromZero);
            if (width < outWidth || cutHeight < outHeight)
            {
                throw new ArgumentException($"The painting's top {cutHeight} rows of {width} are smaller than the {outWidth} x {outHeight} sky.", nameof(pixels));
            }

            var decode = DecodeTable();
            var cutBottom = height - cutHeight;
            var linear = new double[outWidth * outHeight * Channels];

            // Box average: output pixel (i, j) takes the source rows and
            // columns from its start to the next one's, by integer division.
            for (var j = 0; j < outHeight; j++)
            {
                var y0 = cutBottom + j * cutHeight / outHeight;
                var y1 = cutBottom + (j + 1) * cutHeight / outHeight;
                for (var i = 0; i < outWidth; i++)
                {
                    var x0 = i * width / outWidth;
                    var x1 = (i + 1) * width / outWidth;
                    double r = 0.0, g = 0.0, b = 0.0;
                    for (var y = y0; y < y1; y++)
                    {
                        for (var x = x0; x < x1; x++)
                        {
                            var p = pixels[y * width + x];
                            r += decode[p.r];
                            g += decode[p.g];
                            b += decode[p.b];
                        }
                    }

                    double count = (y1 - y0) * (x1 - x0);
                    var o = (j * outWidth + i) * Channels;
                    linear[o] = r / count;
                    linear[o + 1] = g / count;
                    linear[o + 2] = b / count;
                }
            }

            for (var pass = 0; pass < passes; pass++)
            {
                linear = BoxBlur(linear, outWidth, outHeight, radius, true);
                linear = BoxBlur(linear, outWidth, outHeight, radius, false);
            }

            var result = new Color32[outWidth * outHeight];
            for (var k = 0; k < result.Length; k++)
            {
                var o = k * Channels;
                result[k] = new Color32(Encode(linear[o]), Encode(linear[o + 1]), Encode(linear[o + 2]), byte.MaxValue);
            }

            return new ArtImage(outWidth, outHeight, result, Vector4.zero);
        }

        /// <summary>
        /// <paramref name="sky"/> drawn <paramref name="share"/> of the way
        /// towards <paramref name="target"/>, channel by channel in sRGB, as
        /// the theme's body colour tints its sky (Module 50); opaque. A share
        /// of 0 keeps the sky, 1 gives the target.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="share"/> is not between 0 and 1.</exception>
        public static ArtImage BlendTowards(ArtImage sky, Color target, double share)
        {
            if (!(share >= 0.0 && share <= 1.0))
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, "The blend must be between 0 and 1.");
            }

            var r = TargetByte(target.r);
            var g = TargetByte(target.g);
            var b = TargetByte(target.b);
            var result = new Color32[sky.Pixels.Count];
            for (var k = 0; k < result.Length; k++)
            {
                var p = sky.Pixels[k];
                result[k] = new Color32(Mix(p.r, r, share), Mix(p.g, g, share), Mix(p.b, b, share), byte.MaxValue);
            }

            return new ArtImage(sky.Width, sky.Height, result, sky.Border);
        }

        // A colour channel as the byte it is written as, so the blend mixes
        // whole bytes and a float's last bit never reaches the result.
        private static double TargetByte(float channel) =>
            Math.Round(Math.Min(Math.Max(channel, 0.0), 1.0) * byte.MaxValue, MidpointRounding.AwayFromZero);

        private static byte Mix(byte from, double to, double share) =>
            (byte)Math.Round(from + (to - from) * share, MidpointRounding.AwayFromZero);

        /// <summary>
        /// One box pass of <paramref name="radius"/> along x or y, each pixel
        /// the mean of the 2r + 1 around it, edges clamped.
        /// </summary>
        private static double[] BoxBlur(double[] source, int width, int height, int radius, bool isAlongX)
        {
            var result = new double[source.Length];
            double span = 2 * radius + 1;
            var length = isAlongX ? width : height;
            var lines = isAlongX ? height : width;
            for (var line = 0; line < lines; line++)
            {
                for (var at = 0; at < length; at++)
                {
                    double r = 0.0, g = 0.0, b = 0.0;
                    for (var d = -radius; d <= radius; d++)
                    {
                        var k = Math.Min(Math.Max(at + d, 0), length - 1);
                        var o = Index(isAlongX ? k : line, isAlongX ? line : k, width);
                        r += source[o];
                        g += source[o + 1];
                        b += source[o + 2];
                    }

                    var target = Index(isAlongX ? at : line, isAlongX ? line : at, width);
                    result[target] = r / span;
                    result[target + 1] = g / span;
                    result[target + 2] = b / span;
                }
            }

            return result;
        }

        private static int Index(int x, int y, int width) => (y * width + x) * Channels;

        private static double[] DecodeTable()
        {
            var table = new double[byte.MaxValue + 1];
            for (var v = 0; v < table.Length; v++)
            {
                var c = v / (double)byte.MaxValue;
                table[v] = c <= SrgbLinearLimit
                    ? c / SrgbLinearSlope
                    : Math.Round(Math.Pow((c + SrgbOffset) / SrgbScale, SrgbGamma), StableDecimals, MidpointRounding.AwayFromZero);
            }

            return table;
        }

        private static byte Encode(double linear)
        {
            var l = Math.Min(Math.Max(linear, 0.0), 1.0);
            var c = l <= LinearSrgbLimit
                ? l * SrgbLinearSlope
                : SrgbScale * Math.Round(Math.Pow(l, 1.0 / SrgbGamma), StableDecimals, MidpointRounding.AwayFromZero) - SrgbOffset;
            return (byte)Math.Round(Math.Min(Math.Max(c, 0.0), 1.0) * byte.MaxValue, MidpointRounding.AwayFromZero);
        }
    }
}
