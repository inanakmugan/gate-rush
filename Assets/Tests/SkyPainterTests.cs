using System;
using System.Linq;
using GateRush.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="SkyPainter"/> (Module 50): the sky is cut from the
    /// painting's top share only, is the recipe's size, is opaque, keeps a
    /// flat colour flat, softens an edge, refuses a painting smaller than the
    /// sky, and the same painting always gives the same bytes.
    /// </summary>
    public class SkyPainterTests
    {
        // A small painting, and a sky of it with no blur, so the cut alone shows.
        private const int SmallWidth = 20;
        private const int SmallHeight = 100;
        private const int SmallSky = 10;
        private const int NoBlurRadius = 0;
        private const int NoBlurPasses = 0;
        private const int OneRadius = 1;
        private const int OnePass = 1;

        // How far a flat colour may move through the linear round trip, in bytes.
        private const int RoundTripTolerance = 1;

        private static readonly Color32 Sky = new Color32(120, 80, 200, 255);
        private static readonly Color32 Town = new Color32(10, 200, 40, 255);

        [Test]
        public void Paint_SamePainting_GivesTheSameBytes()
        {
            var painting = SkyOverTown(SmallWidth, SmallHeight);

            var first = SkyPainter.Paint(painting, SmallWidth, SmallHeight, SmallSky, SmallSky, OneRadius, OnePass);
            var second = SkyPainter.Paint(painting, SmallWidth, SmallHeight, SmallSky, SmallSky, OneRadius, OnePass);

            CollectionAssert.AreEqual(Bytes(first), Bytes(second));
        }

        [Test]
        public void Paint_SkyOverTown_TakesOnlyThePaintingsTopShare()
        {
            var painting = SkyOverTown(SmallWidth, SmallHeight);

            var sky = SkyPainter.Paint(painting, SmallWidth, SmallHeight, SmallSky, SmallSky, NoBlurRadius, NoBlurPasses);

            Assert.That(sky.Pixels.All(pixel => IsNear(pixel, Sky)), Is.True, "no row of the town reaches the sky");
        }

        [Test]
        public void Paint_Painting_IsTheRecipesSizeOpaqueAndUnsliced()
        {
            var height = (int)Math.Ceiling(UiArtRecipe.SkyHeightPixels / UiArtRecipe.SkyTopShare) + 1;
            var painting = Flat(UiArtRecipe.SkyWidthPixels, height, Sky);

            var sky = SkyPainter.Paint(painting, UiArtRecipe.SkyWidthPixels, height);

            Assert.AreEqual(UiArtRecipe.SkyWidthPixels, sky.Width);
            Assert.AreEqual(UiArtRecipe.SkyHeightPixels, sky.Height);
            Assert.AreEqual(Vector4.zero, sky.Border);
            Assert.That(sky.Pixels.All(pixel => pixel.a == byte.MaxValue), Is.True, "opaque");
        }

        [Test]
        public void Paint_FlatPainting_StaysFlatThroughTheBlur()
        {
            var painting = Flat(SmallWidth, SmallHeight, Sky);

            var sky = SkyPainter.Paint(painting, SmallWidth, SmallHeight, SmallSky, SmallSky, OneRadius, OnePass);

            Assert.That(sky.Pixels.All(pixel => IsNear(pixel, Sky)), Is.True);
        }

        [Test]
        public void Paint_HardEdge_IsSoftenedBetweenItsSides()
        {
            var painting = LeftAndRight(SmallWidth, SmallHeight);

            var sky = SkyPainter.Paint(painting, SmallWidth, SmallHeight, SmallSky, SmallSky, OneRadius, OnePass);

            // The edge lies between columns 4 and 5 of the ten; the blur
            // mixes the column beside it with the other side.
            var beside = sky.Pixels[SmallSky / 2 - 1];
            Assert.That(beside.g, Is.GreaterThan(Sky.g + RoundTripTolerance), "the left column by the edge takes some of the right side");
            Assert.That(beside.g, Is.LessThan(Town.g - RoundTripTolerance), "and keeps some of its own");
        }

        [Test]
        public void Paint_PaintingSmallerThanTheSky_Throws()
        {
            var painting = Flat(SmallWidth, SmallHeight, Sky);

            Assert.Throws<ArgumentException>(
                () => SkyPainter.Paint(painting, SmallWidth, SmallHeight, SmallWidth + 1, SmallSky, NoBlurRadius, NoBlurPasses));
        }

        [Test]
        public void Paint_PixelsNotMatchingTheSize_Throws()
        {
            var painting = Flat(SmallWidth, SmallHeight, Sky);

            Assert.Throws<ArgumentException>(
                () => SkyPainter.Paint(painting, SmallWidth, SmallHeight + 1, SmallSky, SmallSky, NoBlurRadius, NoBlurPasses));
        }

        [Test]
        public void Recipe_Sky_Is384By240BlurredByThreePassesOfRadiusTwo()
        {
            Assert.AreEqual(384, UiArtRecipe.SkyWidthPixels, "width");
            Assert.AreEqual(240, UiArtRecipe.SkyHeightPixels, "height");
            Assert.AreEqual(2, UiArtRecipe.SkyBlurRadiusPixels, "radius of each pass");
            Assert.AreEqual(3, UiArtRecipe.SkyBlurPasses, "box passes");
        }

        [Test]
        public void Recipe_SkyBodyBlends_AreTheSpecsByThemeDaySunsetNight()
        {
            CollectionAssert.AreEqual(new[] { 0.15, 0.12, 0.35 }, UiArtRecipe.SkyBodyBlends);
            Assert.AreEqual(UiArtCommandThemeCount, UiArtRecipe.SkyBodyBlends.Count, "one blend per theme Build UI Art draws");
        }

        [Test]
        public void BlendTowards_FlatSky_MixesEachChannelInSrgbBytes()
        {
            var sky = new ArtImage(SmallSky, SmallSky, Flat(SmallSky, SmallSky, Sky), Vector4.zero);
            var body = new Color32(63, 125, 232, 255);
            const double share = 0.35;

            var blended = SkyPainter.BlendTowards(sky, body, share);

            var expected = new Color32(
                (byte)Math.Round(Sky.r + (body.r - Sky.r) * share, MidpointRounding.AwayFromZero),
                (byte)Math.Round(Sky.g + (body.g - Sky.g) * share, MidpointRounding.AwayFromZero),
                (byte)Math.Round(Sky.b + (body.b - Sky.b) * share, MidpointRounding.AwayFromZero),
                byte.MaxValue);
            Assert.That(blended.Pixels.All(pixel => pixel.Equals(expected)), Is.True, $"every pixel is {expected}");
            Assert.AreEqual(sky.Width, blended.Width);
            Assert.AreEqual(sky.Height, blended.Height);
        }

        [Test]
        public void BlendTowards_ShareZero_KeepsTheSky()
        {
            var sky = SkyPainter.Paint(LeftAndRight(SmallWidth, SmallHeight), SmallWidth, SmallHeight, SmallSky, SmallSky, OneRadius, OnePass);

            var blended = SkyPainter.BlendTowards(sky, Color.black, 0.0);

            CollectionAssert.AreEqual(Bytes(sky), Bytes(blended));
        }

        [TestCase(-0.01)]
        [TestCase(1.01)]
        public void BlendTowards_ShareOutsideZeroToOne_Throws(double share)
        {
            var sky = new ArtImage(SmallSky, SmallSky, Flat(SmallSky, SmallSky, Sky), Vector4.zero);

            Assert.Throws<ArgumentOutOfRangeException>(() => SkyPainter.BlendTowards(sky, Color.black, share));
        }

        // Build UI Art draws one sky per theme name.
        private static int UiArtCommandThemeCount => GateRush.UI.Editor.UiArtCommand.ThemeNames.Count;

        private static Color32[] Flat(int width, int height, Color32 colour) => Enumerable.Repeat(colour, width * height).ToArray();

        /// <summary>The sky colour over the painting's top share, the town's under it; rows bottom first.</summary>
        private static Color32[] SkyOverTown(int width, int height)
        {
            var cut = (int)Math.Round(height * UiArtRecipe.SkyTopShare, MidpointRounding.AwayFromZero);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    pixels[y * width + x] = y >= height - cut ? Sky : Town;
                }
            }

            return pixels;
        }

        /// <summary>The sky colour in the left half, the town's in the right.</summary>
        private static Color32[] LeftAndRight(int width, int height)
        {
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    pixels[y * width + x] = x < width / 2 ? Sky : Town;
                }
            }

            return pixels;
        }

        private static bool IsNear(Color32 pixel, Color32 expected) =>
            Math.Abs(pixel.r - expected.r) <= RoundTripTolerance
            && Math.Abs(pixel.g - expected.g) <= RoundTripTolerance
            && Math.Abs(pixel.b - expected.b) <= RoundTripTolerance
            && pixel.a == byte.MaxValue;

        private static byte[] Bytes(ArtImage image) =>
            image.Pixels.SelectMany(pixel => new[] { pixel.r, pixel.g, pixel.b, pixel.a }).ToArray();
    }
}
