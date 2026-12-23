using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="UiArtPainter"/> (Module 50): the same colours always
    /// paint the same bytes; the tray's stretchable middle is at least 16
    /// pixels tall, its gradient runs in even steps and reaches body within
    /// the top 30 percent of it; the buttons run their gradient over the
    /// whole face, with the lip in deep beneath; the cards and the secondary
    /// buttons, at every height the interface draws them, run evenly from high
    /// to body over the whole face, corners included, read at a quarter, a
    /// half and three quarters of it, and their borders take the whole height;
    /// the main button passes its middle colour at its stop and shows its
    /// light line at its strength; the gold fill has no lip and no outline;
    /// the cog is white with a tooth up, gaps and a hole; and the white
    /// shapes are white, clear at their corners and sliced at theirs.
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

        // The main button's three stops in the same channel: black, a grey
        // at the recipe's stop, white; its rim red at the recipe's strength.
        private const double MiddleGrey = 0.5;

        private static SurfaceColors ThreeStops => new SurfaceColors(
            Rim, UiArtRecipe.MainButtonRimStrength, High, new Color((float)MiddleGrey, (float)MiddleGrey, (float)MiddleGrey, 1f),
            UiArtRecipe.MainButtonMiddleStop, Body, Deep, Shadow);

        // The shares of the face, from its top, the gradient is read at.
        private static readonly double[] FaceShares = { 0.25, 0.5, 0.75 };

        // The light line's channel after rounding and its anti-aliased edge.
        private const double RimTolerance = 4.0;

        // How far inside the cog's tip radius its teeth and gaps are read.
        private const double CogProbeInset = 4.0;

        // The rays read near the middle, far enough out that a whole pixel
        // lies inside one ray, and within the rounding of a pixel's position
        // and its alpha byte.
        private const double RaysNearPixels = 12.0;
        private const double RaysAlphaTolerance = 0.02;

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

        [Test]
        public void PaintCard_EveryHeightUsed_RunsEvenlyFromHighToBodyAtAQuarterHalfAndThreeQuartersOfTheFace()
        {
            foreach (var height in UiPrefabBuilder.CardHeights)
            {
                var card = UiArtPainter.PaintCard(Colors, height);

                AssertEvenFace(card, UiArtRecipe.ShadowPadPixels, height, UiArtRecipe.CardLipPixels, t => t, $"card at {height}");
            }
        }

        [Test]
        public void PaintSecondaryButton_EveryHeightUsed_RunsEvenlyFromHighToBodyAtAQuarterHalfAndThreeQuartersOfTheFace()
        {
            foreach (var height in UiPrefabBuilder.SecondaryButtonHeights)
            {
                var button = UiArtPainter.PaintSecondaryButton(Colors, height);

                AssertEvenFace(button, 0, height, UiArtRecipe.SecondaryButtonLipPixels, t => t, $"secondary button at {height}");
            }
        }

        [Test]
        public void PaintMainButton_EveryHeightUsed_PassesTheMiddleColourAtItsStopEvenlyBetweenTheStops()
        {
            foreach (var height in UiPrefabBuilder.MainButtonHeights)
            {
                var button = UiArtPainter.PaintMainButton(ThreeStops, height);

                AssertEvenFace(button, 0, height, UiArtRecipe.MainButtonLipPixels, ThreeStopShare, $"main button at {height}");
            }
        }

        [Test]
        public void PaintMainButton_TopRow_CarriesTheLightLineAtItsStrength()
        {
            var height = UiPrefabBuilder.MainButtonHeights[0];
            var button = UiArtPainter.PaintMainButton(ThreeStops, height);

            var pixel = Pixel(button, button.Width / 2, button.Height - 1);

            // Rim red at two thirds over the face's top, which is black.
            var expected = UiArtRecipe.MainButtonRimStrength * byte.MaxValue;
            Assert.AreEqual(expected, pixel.r, RimTolerance, "the light line's red, at its strength");
            Assert.AreEqual(0, pixel.g, RimTolerance, "nothing of the face's middle colour so near its top");
        }

        [Test]
        public void PaintCard_EveryHeightUsed_BordersTakeTheWholeHeightSoNothingStretches()
        {
            foreach (var height in UiPrefabBuilder.CardHeights)
            {
                var card = UiArtPainter.PaintCard(Colors, height);

                Assert.AreEqual(height + 2 * UiArtRecipe.ShadowPadPixels, card.Height, $"card at {height}: its face, lip and margin");
                Assert.AreEqual(card.Height, card.Border.y + card.Border.w, $"card at {height}: top and bottom borders");
                Assert.AreEqual(UiArtRecipe.ShadowPadPixels + UiArtRecipe.CardCornerPixels, card.Border.x, $"card at {height}: left");
            }
        }

        [Test]
        public void PaintCapsule_Height_RunsFromTopToFootWithNoLipAndNoOutline()
        {
            var height = UiPrefabBuilder.GoldFillHeight;
            var fill = UiArtPainter.PaintCapsule(High, Body, height);
            var x = fill.Width / 2;

            var column = Enumerable.Range(0, height).Select(y => Pixel(fill, x, y)).ToList();

            Assert.AreEqual(height, fill.Height);
            Assert.That(column.All(pixel => pixel.a == Opaque), Is.True, "opaque to its edges: no outline, no lip");
            Assert.That(column.Zip(column.Skip(1), (lower, upper) => lower.r >= upper.r).All(isDarker => isDarker), Is.True, "lighter towards its foot");
            Assert.That(column[0].r, Is.GreaterThan(column[height - 1].r), "the foot's colour at the foot");
        }

        [Test]
        public void PaintCogGlyph_Shape_IsAWhiteCogWithAToothUpAndAHole()
        {
            var cog = UiArtPainter.PaintCogGlyph();
            var centre = UiArtRecipe.CogGlyphPixels / 2;
            var insideTip = (int)(UiArtRecipe.CogTipRadiusPixels - CogProbeInset);
            var betweenTeethX = (int)(centre + insideTip * System.Math.Cos(System.Math.PI / 2 + System.Math.PI / UiArtRecipe.CogTeeth));
            var betweenTeethY = (int)(centre + insideTip * System.Math.Sin(System.Math.PI / 2 + System.Math.PI / UiArtRecipe.CogTeeth));

            Assert.That(cog.Pixels.All(pixel => pixel.r == Opaque && pixel.g == Opaque && pixel.b == Opaque), Is.True, "white throughout");
            Assert.AreEqual(Clear, Pixel(cog, 0, 0).a, "clear at its corner");
            Assert.AreEqual(Clear, Pixel(cog, centre, centre).a, "the hole");
            Assert.AreEqual(Opaque, Pixel(cog, centre, centre + insideTip).a, "a tooth straight up");
            Assert.AreEqual(Clear, Pixel(cog, betweenTeethX, betweenTeethY).a, "a gap between two teeth");
        }

        [Test]
        public void PaintSpeakerGlyph_Shape_IsAWhiteSpeakerWithTwoSeparateWaves()
        {
            var speaker = UiArtPainter.PaintSpeakerGlyph();
            const int size = UiArtRecipe.SettingsGlyphPixels;
            var middle = size / 2;
            var box = (int)((UiArtRecipe.SpeakerBoxLeft + UiArtRecipe.SpeakerBoxRight) / 2.0 * size);
            var innerWave = (int)((UiArtRecipe.SpeakerWaveCentreX + UiArtRecipe.SpeakerInnerWaveRadius) * size);
            var outerWave = (int)((UiArtRecipe.SpeakerWaveCentreX + UiArtRecipe.SpeakerOuterWaveRadius) * size);
            var betweenWaves = (innerWave + outerWave) / 2;

            AssertWhiteGlyph(speaker, size);
            Assert.AreEqual(Opaque, Pixel(speaker, box, middle).a, "the speaker's box");
            Assert.AreEqual(Opaque, Pixel(speaker, innerWave, middle).a, "the inner wave");
            Assert.AreEqual(Opaque, Pixel(speaker, outerWave, middle).a, "the outer wave");
            Assert.AreEqual(Clear, Pixel(speaker, betweenWaves, middle).a, "a gap between the waves");
        }

        [Test]
        public void PaintPhoneGlyph_Shape_IsAWhitePhoneOutlineWithVibrationMarksAtItsSides()
        {
            var phone = UiArtPainter.PaintPhoneGlyph();
            const int size = UiArtRecipe.SettingsGlyphPixels;
            var middle = size / 2;
            var wall = (int)(middle + (UiArtRecipe.PhoneHalfWidth - UiArtRecipe.PhoneWall / 2.0) * size);
            var innerMark = (int)(middle + UiArtRecipe.PhoneInnerMarkOffset * size);
            var outerMark = (int)(middle + UiArtRecipe.PhoneOuterMarkOffset * size);
            var betweenMarks = (innerMark + outerMark) / 2;
            var leftMark = size - 1 - innerMark;

            AssertWhiteGlyph(phone, size);
            Assert.AreEqual(Opaque, Pixel(phone, wall, middle).a, "the phone's wall");
            Assert.AreEqual(Clear, Pixel(phone, middle, middle).a, "its screen is clear");
            Assert.AreEqual(Opaque, Pixel(phone, innerMark, middle).a, "the inner mark at the right");
            Assert.AreEqual(Opaque, Pixel(phone, outerMark, middle).a, "the outer mark at the right");
            Assert.AreEqual(Opaque, Pixel(phone, leftMark, middle).a, "the inner mark at the left");
            Assert.AreEqual(Clear, Pixel(phone, betweenMarks, middle).a, "a gap between the marks");
        }

        [Test]
        public void PaintShieldGlyph_Shape_IsAWhiteShieldWideAtTheTopAndPointedAtTheFoot()
        {
            var shield = UiArtPainter.PaintShieldGlyph();
            const int size = UiArtRecipe.SettingsGlyphPixels;
            var middle = size / 2;
            var shoulder = (int)(UiArtRecipe.ShieldShoulder * size);
            var nearTip = (int)(UiArtRecipe.ShieldTip * size) + 2;
            var insideSide = (int)(middle + (UiArtRecipe.ShieldHalfWidth * size) - 2);

            AssertWhiteGlyph(shield, size);
            Assert.AreEqual(Opaque, Pixel(shield, middle, shoulder).a, "its middle");
            Assert.AreEqual(Opaque, Pixel(shield, insideSide, shoulder).a, "full width at the shoulder");
            Assert.AreEqual(Clear, Pixel(shield, insideSide, nearTip).a, "narrow by its foot");
            Assert.AreEqual(Opaque, Pixel(shield, middle, nearTip).a, "down to its point");
        }

        /// <summary>A Settings glyph: square at the recipe's size, white throughout, clear at its corners.</summary>
        private static void AssertWhiteGlyph(ArtImage glyph, int size)
        {
            Assert.AreEqual(size, glyph.Width);
            Assert.AreEqual(size, glyph.Height);
            Assert.That(glyph.Pixels.All(pixel => pixel.r == Opaque && pixel.g == Opaque && pixel.b == Opaque), Is.True, "white throughout");
            Assert.AreEqual(Clear, Pixel(glyph, 0, 0).a, "clear at its corner");
            Assert.AreEqual(Clear, Pixel(glyph, size - 1, size - 1).a, "clear at its opposite corner");
        }

        [Test]
        public void PaintRaysGlyph_Rays_FadeInAStraightLineFromTheRecipesAlphaToNothingAtTheEdge()
        {
            var rays = UiArtPainter.PaintRaysGlyph(UiArtRecipe.RaysColour);
            var centre = UiArtRecipe.RaysPixels / 2.0;
            var turn = 2.0 * System.Math.PI / UiArtRecipe.RaysCount;
            var inRay = -System.Math.PI + UiArtRecipe.RaysWidthShare / 2.0 * turn;
            var inGap = -System.Math.PI + (UiArtRecipe.RaysWidthShare + 1.0) / 2.0 * turn;

            var near = AlphaAt(rays, centre, inRay, RaysNearPixels);
            var half = AlphaAt(rays, centre, inRay, centre / 2.0);
            var gap = AlphaAt(rays, centre, inGap, centre / 2.0);

            Assert.AreEqual(UiArtRecipe.RaysAlpha * (1.0 - RaysNearPixels / centre), near, RaysAlphaTolerance, "the recipe's alpha at the middle");
            Assert.AreEqual(UiArtRecipe.RaysAlpha / 2.0, half, RaysAlphaTolerance, "half of it halfway out: a straight line");
            Assert.AreEqual(0.0, gap, RaysAlphaTolerance, "clear between two rays");
            Assert.AreEqual(Clear, Pixel(rays, 0, 0).a, "nothing at the edge");
            Assert.That(
                rays.Pixels.All(pixel => pixel.r == UiArtRecipe.RaysColour.r && pixel.g == UiArtRecipe.RaysColour.g && pixel.b == UiArtRecipe.RaysColour.b),
                Is.True, "in the design's gold throughout");
        }

        /// <summary>
        /// The alpha of the pixel <paramref name="distance"/> from
        /// <paramref name="image"/>'s centre at <paramref name="angle"/>, as
        /// atan2 measures it, from 0 to 1.
        /// </summary>
        private static double AlphaAt(ArtImage image, double centre, double angle, double distance)
        {
            var x = (int)(centre + distance * System.Math.Cos(angle));
            var y = (int)(centre + distance * System.Math.Sin(angle));
            return Pixel(image, x, y).a / 255.0;
        }

        /// <summary>
        /// Reads <paramref name="image"/>'s face, <paramref name="height"/>
        /// high with its <paramref name="lip"/> inside a margin of
        /// <paramref name="pad"/>, at a quarter, a half and three quarters of
        /// the way down: the middle column, and a column halfway across the
        /// rounded corner's border, each as <paramref name="share"/> of the way from
        /// high (black) to body (white) at that row's centre.
        /// </summary>
        private static void AssertEvenFace(ArtImage image, int pad, int height, int lip, System.Func<double, double> share, string what)
        {
            var faceTop = image.Height - pad;
            var faceHeight = height - lip;
            // Halfway across the left border: inside the rounded corner's
            // columns, which a stretched middle would never reach.
            var cornerColumn = (pad + (int)image.Border.x) / 2;
            foreach (var at in FaceShares)
            {
                var row = (int)System.Math.Floor(faceTop - at * faceHeight);
                var t = (faceTop - (row + 0.5)) / faceHeight;
                var expected = share(t) * byte.MaxValue;

                var middle = Pixel(image, image.Width / 2, row);
                var corner = Pixel(image, cornerColumn, row);

                Assert.AreEqual(expected, middle.r, StepTolerance, $"{what}: the middle at {at} of the face");
                if (corner.a == Opaque)
                {
                    Assert.AreEqual(middle.r, corner.r, StepTolerance, $"{what}: the corner's column carries its row's share at {at}");
                }
            }
        }

        // The share of the main button's face from high (black) to body
        // (white) through the grey middle at its stop, even between the stops.
        private static double ThreeStopShare(double t) =>
            t <= UiArtRecipe.MainButtonMiddleStop
                ? MiddleGrey * t / UiArtRecipe.MainButtonMiddleStop
                : MiddleGrey + (1.0 - MiddleGrey) * (t - UiArtRecipe.MainButtonMiddleStop) / (1.0 - UiArtRecipe.MainButtonMiddleStop);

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
