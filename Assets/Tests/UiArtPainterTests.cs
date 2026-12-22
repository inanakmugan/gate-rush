using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="UiArtPainter"/> (Module 50): the same colours always
    /// paint the same bytes; the tray's stretchable middle is at least 16
    /// pixels tall, its gradient runs in even steps and reaches body within
    /// the top 30 percent of it; the buttons run their gradient over the
    /// whole face, with the lip in deep beneath; and the white shapes are
    /// white, clear at their corners and sliced at theirs.
    /// </summary>
    /// <remarks>
    /// High is black and body white, so the gradient reads off one channel;
    /// the rim and the lip take colours of their own, so each part shows
    /// where it is.
    /// </remarks>
    public class UiArtPainterTests
    {
        // The least the tray's middle may be: Module 50's correction.
        private const int MinMiddlePixels = 16;

        // The share of the tray's middle the gradient may take: the top 30 percent.
        private const double GradientMaxShare = 0.3;

        // How far apart, in bytes, two steps of an even gradient may be after rounding.
        private const int StepTolerance = 1;

        // A face's colour halfway down an even gradient from black to white,
        // within the rounding of the row it is read at.
        private const byte HalfwayMin = 118;
        private const byte HalfwayMax = 138;

        // The white shapes' opaque and clear alpha.
        private const byte Opaque = 255;
        private const byte Clear = 0;

        private static readonly Color Rim = new Color(1f, 0f, 0f, 1f);
        private static readonly Color High = Color.black;
        private static readonly Color Body = Color.white;
        private static readonly Color Deep = new Color(0f, 0f, 1f, 1f);
        private static readonly Color Shadow = Color.black;

        private static SurfaceColors Colors => new SurfaceColors(Rim, High, Body, Deep, Shadow);

        [Test]
        public void PaintTray_SameColours_PaintsTheSameBytes()
        {
            var first = UiArtPainter.PaintTray(Colors);

            var second = UiArtPainter.PaintTray(Colors);

            CollectionAssert.AreEqual(Bytes(first), Bytes(second));
        }

        [Test]
        public void PaintIconButton_SameColours_PaintsTheSameBytes()
        {
            var first = UiArtPainter.PaintIconButton(Colors);

            var second = UiArtPainter.PaintIconButton(Colors);

            CollectionAssert.AreEqual(Bytes(first), Bytes(second));
        }

        [Test]
        public void PaintJokerButton_SameColours_PaintsTheSameBytes()
        {
            var first = UiArtPainter.PaintJokerButton(Colors);

            var second = UiArtPainter.PaintJokerButton(Colors);

            CollectionAssert.AreEqual(Bytes(first), Bytes(second));
        }

        [Test]
        public void PaintTray_Border_HoldsThePadCornerAndLipAroundAMiddleAtLeastSixteenPixels()
        {
            var tray = UiArtPainter.PaintTray(Colors);

            var middleWidth = tray.Width - tray.Border.x - tray.Border.z;
            var middleHeight = tray.Height - tray.Border.y - tray.Border.w;

            Assert.AreEqual(UiArtRecipe.ShadowPadPixels + UiArtRecipe.TrayCornerPixels, tray.Border.x, "left: pad and corner");
            Assert.AreEqual(UiArtRecipe.ShadowPadPixels + UiArtRecipe.TrayCornerPixels, tray.Border.z, "right: pad and corner");
            Assert.AreEqual(UiArtRecipe.ShadowPadPixels + UiArtRecipe.TrayCornerPixels, tray.Border.w, "top: pad and corner");
            Assert.AreEqual(
                UiArtRecipe.ShadowPadPixels + UiArtRecipe.TrayLipPixels + UiArtRecipe.TrayCornerPixels, tray.Border.y, "bottom: pad, lip and corner");
            Assert.That(middleWidth, Is.GreaterThanOrEqualTo(MinMiddlePixels), "the middle's width");
            Assert.That(middleHeight, Is.GreaterThanOrEqualTo(MinMiddlePixels), "the middle's height");
        }

        [Test]
        public void PaintTray_MiddleColumn_GradientStepsAreEvenDownTheMiddle()
        {
            var tray = UiArtPainter.PaintTray(Colors);
            var steps = GradientRows(tray).Select(pixel => (int)pixel.r).ToList();

            var differences = steps.Zip(steps.Skip(1), (upper, lower) => lower - upper).ToList();

            Assert.That(differences.All(step => step > 0), Is.True, $"each row lighter than the one above: {string.Join(", ", steps)}");
            Assert.That(differences.Max() - differences.Min(), Is.LessThanOrEqualTo(StepTolerance), $"even steps: {string.Join(", ", differences)}");
        }

        [Test]
        public void PaintTray_MiddleColumn_ReachesBodyWithinTheTopThirtyPercentOfTheMiddle()
        {
            var tray = UiArtPainter.PaintTray(Colors);
            var middleTop = tray.Height - (int)tray.Border.w;
            var middleBottom = (int)tray.Border.y;
            var x = tray.Width / 2;

            var gradientShare = (double)UiArtRecipe.TrayGradientRows / (middleTop - middleBottom);
            var belowGradient = Enumerable.Range(middleBottom, middleTop - middleBottom - UiArtRecipe.TrayGradientRows)
                .Select(y => Pixel(tray, x, y))
                .ToList();

            Assert.That(gradientShare, Is.LessThanOrEqualTo(GradientMaxShare), "the gradient's rows as a share of the middle");
            Assert.That(belowGradient.All(pixel => IsColour(pixel, Body)), Is.True, "every row under the gradient is body");
        }

        [Test]
        public void PaintTray_TopBorderBelowTheRim_IsHigh()
        {
            var tray = UiArtPainter.PaintTray(Colors);
            var middleTop = tray.Height - (int)tray.Border.w;

            // Halfway between the face's top and the middle's top: below the
            // rim's band, above the gradient.
            var faceTop = tray.Height - UiArtRecipe.ShadowPadPixels;
            var pixel = Pixel(tray, tray.Width / 2, (faceTop + middleTop) / 2);

            Assert.That(IsColour(pixel, High), Is.True, $"{pixel}");
        }

        [Test]
        public void PaintIconButton_Size_IsTheFaceAndItsShadowPadUnsliced()
        {
            var button = UiArtPainter.PaintIconButton(Colors);

            var side = UiArtRecipe.IconButtonPixels + 2 * UiArtRecipe.ShadowPadPixels;

            Assert.AreEqual(side, button.Width);
            Assert.AreEqual(side, button.Height);
            Assert.AreEqual(Vector4.zero, button.Border, "drawn whole");
        }

        [Test]
        public void PaintJokerButton_Size_IsTheDiscItsLipAndItsShadowPadUnsliced()
        {
            var button = UiArtPainter.PaintJokerButton(Colors);

            var width = UiArtRecipe.JokerButtonPixels + 2 * UiArtRecipe.ShadowPadPixels;
            var height = width + UiArtRecipe.JokerButtonLipPixels;

            Assert.AreEqual(width, button.Width);
            Assert.AreEqual(height, button.Height);
            Assert.AreEqual(Vector4.zero, button.Border, "drawn whole");
        }

        [Test]
        public void PaintIconButton_FaceMiddle_IsHalfwayFromHighToBody()
        {
            var button = UiArtPainter.PaintIconButton(Colors);
            var faceTop = button.Height - UiArtRecipe.ShadowPadPixels;
            var faceHeight = UiArtRecipe.IconButtonPixels - UiArtRecipe.IconButtonLipPixels;

            var pixel = Pixel(button, button.Width / 2, faceTop - faceHeight / 2);

            Assert.That(pixel.r, Is.InRange(HalfwayMin, HalfwayMax), "the gradient runs over the whole face, not its top");
        }

        [Test]
        public void PaintJokerButton_FaceMiddle_IsHalfwayFromHighToBody()
        {
            var button = UiArtPainter.PaintJokerButton(Colors);
            var faceTop = button.Height - UiArtRecipe.ShadowPadPixels;

            var pixel = Pixel(button, button.Width / 2, faceTop - UiArtRecipe.JokerButtonPixels / 2);

            Assert.That(pixel.r, Is.InRange(HalfwayMin, HalfwayMax), "the gradient runs over the whole face, not its top");
        }

        [Test]
        public void PaintJokerButton_UnderTheFace_IsTheLipInDeep()
        {
            var button = UiArtPainter.PaintJokerButton(Colors);

            var pixel = Pixel(button, button.Width / 2, UiArtRecipe.ShadowPadPixels + UiArtRecipe.JokerButtonLipPixels / 2);

            Assert.That(IsColour(pixel, Deep), Is.True, $"{pixel}");
        }

        [Test]
        public void PaintIconButton_Corner_IsClear()
        {
            var button = UiArtPainter.PaintIconButton(Colors);

            var corner = Pixel(button, 0, button.Height - 1);

            Assert.AreEqual(Clear, corner.a);
        }

        [Test]
        public void PaintRoundedShape_Shape_IsWhiteClearAtItsCornerAndSlicedAtIt()
        {
            var shape = UiArtPainter.PaintRoundedShape();

            var corner = UiArtRecipe.RoundedShapeCornerPixels;

            Assert.AreEqual(UiArtRecipe.RoundedShapePixels, shape.Width);
            Assert.AreEqual(new Vector4(corner, corner, corner, corner), shape.Border);
            Assert.That(shape.Pixels.All(pixel => pixel.r == Opaque && pixel.g == Opaque && pixel.b == Opaque), Is.True, "white throughout");
            Assert.AreEqual(Clear, Pixel(shape, 0, 0).a, "clear at its corner");
            Assert.AreEqual(Opaque, Pixel(shape, shape.Width / 2, shape.Height / 2).a, "opaque in its middle");
        }

        [Test]
        public void PaintCircleShape_Shape_IsAWhiteDiscClearAtItsCorners()
        {
            var shape = UiArtPainter.PaintCircleShape();

            Assert.AreEqual(UiArtRecipe.CircleShapePixels, shape.Width);
            Assert.AreEqual(Vector4.zero, shape.Border);
            Assert.That(shape.Pixels.All(pixel => pixel.r == Opaque && pixel.g == Opaque && pixel.b == Opaque), Is.True, "white throughout");
            Assert.AreEqual(Clear, Pixel(shape, 0, 0).a, "clear at its corner");
            Assert.AreEqual(Opaque, Pixel(shape, shape.Width / 2, shape.Height / 2).a, "opaque in its middle");
        }

        /// <summary>The middle column's gradient rows of <paramref name="tray"/>, from the middle's top down.</summary>
        private static IEnumerable<Color32> GradientRows(ArtImage tray)
        {
            var middleTop = tray.Height - (int)tray.Border.w;
            for (var row = 0; row < UiArtRecipe.TrayGradientRows; row++)
            {
                yield return Pixel(tray, tray.Width / 2, middleTop - 1 - row);
            }
        }

        private static Color32 Pixel(ArtImage image, int x, int y) => image.Pixels[y * image.Width + x];

        private static bool IsColour(Color32 pixel, Color colour)
        {
            Color32 expected = colour;
            return pixel.r == expected.r && pixel.g == expected.g && pixel.b == expected.b && pixel.a == Opaque;
        }

        private static byte[] Bytes(ArtImage image) =>
            image.Pixels.SelectMany(pixel => new[] { pixel.r, pixel.g, pixel.b, pixel.a }).ToArray();
    }
}
