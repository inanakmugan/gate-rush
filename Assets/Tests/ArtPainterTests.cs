using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="ArtPainter"/>: the same recipe always paints the same
    /// bytes (D46), and the quarter pieces carry the same pixels on both sides
    /// of every seam a tiling can put them at, so a block reads as one piece.
    /// The state sprites (Module 16) stretch only straight profile when sliced
    /// (the mechanics of Module 46's second pass: <c>ArtPainterTests.Mechanics.cs</c>). The HUD icons
    /// (Module 17) are white, unsliced, and have their shapes where the recipe
    /// puts them. Module 46: the plain pieces are white silhouettes; the lit
    /// face and highlight pieces are the reference model's shade and
    /// highlight (reference_render.py) at sample points, brighter on the
    /// bevel toward the light; every placed set — face, highlight, shadow —
    /// meets itself at every seam a tiling can put two of its pieces at; the
    /// shadow pieces are widened outward and fall down and to the right; the
    /// studs are the model's contact shadow, wall, top and rim light at sample
    /// points, one per grid point; and the gate arrow's outline covers the
    /// arrow inside its sprite.
    /// </summary>
    /// <remarks>
    /// Seams are checked against one profile: the edge piece's left column,
    /// the cross-section of a straight outline. Pieces that meet a straight
    /// outline at a seam must show that profile there, and pieces that meet
    /// the inside of the shape must be fully opaque. Pixels may differ by one
    /// step of rounding, since two pieces reach the same distance by different
    /// arithmetic.
    /// </remarks>
    public partial class ArtPainterTests
    {
        private const int RoundingTolerance = 1;

        // A placed set's sprites from its first, in the generator's order:
        // outer corners and inside corners top left, top right, bottom left,
        // bottom right; edges top, bottom, left, right; the fill.
        private const int ConcaveIndex = 4;
        private const int EdgeTopIndex = 8;
        private const int EdgeBottomIndex = 9;
        private const int EdgeLeftIndex = 10;
        private const int EdgeRightIndex = 11;
        private const int FillIndex = 12;

        private ArtRecipe recipe;
        private RuntimeConfig config;
        private ArtPalette palette;

        [SetUp]
        public void SetUp()
        {
            recipe = ScriptableObject.CreateInstance<ArtRecipe>();
            config = ScriptableObject.CreateInstance<RuntimeConfig>();
            palette = ArtPalette.From(config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(recipe);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Paint_SameRecipeTwice_GivesIdenticalPixelsAndPngBytes()
        {
            var checkedSprites = 0;

            foreach (var sprite in ArtPainter.All)
            {
                var first = ArtPainter.Paint(recipe, palette, sprite);
                var second = ArtPainter.Paint(recipe, palette, sprite);

                CollectionAssert.AreEqual(first.Pixels, second.Pixels, $"{sprite}: pixels");
                CollectionAssert.AreEqual(ArtPainter.EncodePng(first), ArtPainter.EncodePng(second), $"{sprite}: PNG bytes");
                checkedSprites++;
            }

            // Every sprite the enum names, each once: ArtPainter.All is the
            // generator's own list, so it is held against the enum's names
            // rather than against itself.
            var named = System.Enum.GetNames(typeof(ArtSprite));
            Assert.AreEqual(named.Length, checkedSprites, "every generated sprite is checked");
            CollectionAssert.AreEquivalent(named, ArtPainter.All.Select(sprite => sprite.ToString()), "each sprite the enum names, once");
        }

        [Test]
        public void Paint_SingleStudAndItsGloss_AreTheStudGridAtOnePerSide()
        {
            var single = ArtPainter.Paint(recipe, ArtSprite.SingleStud);
            var singleGloss = ArtPainter.Paint(recipe, ArtSprite.SingleStudGloss);
            var serialized = new SerializedObject(recipe);
            serialized.FindProperty("studsPerCellSide").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            CollectionAssert.AreEqual(ArtPainter.Paint(recipe, ArtSprite.Studs).Pixels, single.Pixels, "the stud");
            CollectionAssert.AreEqual(ArtPainter.Paint(recipe, ArtSprite.StudGloss).Pixels, singleGloss.Pixels, "its gloss");
        }

        [TestCase(ArtSprite.QuarterOuter)]
        [TestCase(ArtSprite.QuarterEdge)]
        [TestCase(ArtSprite.QuarterFill)]
        [TestCase(ArtSprite.QuarterConcave)]
        public void Paint_PlainPiece_IsWhiteSoTheTintShowsExactly(ArtSprite sprite)
        {
            var plain = ArtPainter.Paint(recipe, sprite);

            Assert.IsTrue(plain.Pixels.All(p => p.r == 255 && p.g == 255 && p.b == 255), "white everywhere, its edge too");
            Assert.AreEqual(255, plain.Pixels[0].a, "opaque at the cell's centre");
        }

        // Sample points for the lit model, in a quarter sprite's own pixels:
        // the piece, its place (a corner's side, or an edge's outward
        // direction on the board), and a pixel centre. The flat, a lit and a
        // shaded bevel, the bevel's foot, a side, two corner arcs and an
        // inside corner.
        [TestCase(ArtSprite.FaceFill, ArtSprite.BodyFill, "fill", 1, 1, 10.5, 10.5)]
        [TestCase(ArtSprite.FaceEdgeTop, ArtSprite.BodyEdgeTop, "edge", 0, 1, 20.5, 54.5)]
        [TestCase(ArtSprite.FaceEdgeBottom, ArtSprite.BodyEdgeBottom, "edge", 0, -1, 20.5, 54.5)]
        [TestCase(ArtSprite.FaceEdgeLeft, ArtSprite.BodyEdgeLeft, "edge", -1, 0, 20.5, 59.5)]
        [TestCase(ArtSprite.FaceEdgeRight, ArtSprite.BodyEdgeRight, "edge", 1, 0, 20.5, 50.5)]
        [TestCase(ArtSprite.FaceOuterTopLeft, ArtSprite.BodyOuterTopLeft, "outer", -1, 1, 48.5, 48.5)]
        [TestCase(ArtSprite.FaceOuterBottomRight, ArtSprite.BodyOuterBottomRight, "outer", 1, -1, 48.5, 48.5)]
        [TestCase(ArtSprite.FaceConcaveBottomRight, ArtSprite.BodyConcaveBottomRight, "concave", 1, -1, 55.5, 55.5)]
        public void Paint_LitPieces_AreTheModelsShadeAndHighlightAtSamplePoints(
            ArtSprite faceSprite, ArtSprite bodySprite, string shape, int signX, int signY, double x, double y)
        {
            var (depth, outX, outY) = Geometry(shape, signX, signY, x, y);
            var (shade, specular) = Model(depth, outX, outY);

            var face = Pixel(ArtPainter.Paint(recipe, faceSprite), x, y);
            var body = Pixel(ArtPainter.Paint(recipe, bodySprite), x, y);

            Assert.Greater(depth, 1.0, "the sample lies inside the body, past its anti-aliased edge");
            Assert.AreEqual(255, face.a, "the face covers the body");
            Assert.AreEqual(Srgb(shade / recipe.ShadeHeadroom), face.r, RoundingTolerance, $"the shade {shade}, stored for the lit material");
            Assert.AreEqual(255, body.r, "the highlight is white");
            Assert.AreEqual(specular * 255.0, body.a, RoundingTolerance, $"the highlight {specular}, as alpha for the specular material");
        }

        [Test]
        public void Paint_LitPieces_AreBrighterOnTheTopLeftBevelThanOnTheBottomRight()
        {
            // The same depth into the bevel, facing toward the light and away.
            var lit = Pixel(ArtPainter.Paint(recipe, ArtSprite.FaceEdgeTop), 20.5, 54.5);
            var shaded = Pixel(ArtPainter.Paint(recipe, ArtSprite.FaceEdgeBottom), 20.5, 54.5);
            var flat = Pixel(ArtPainter.Paint(recipe, ArtSprite.FaceFill), 10.5, 10.5);

            Assert.Greater(lit.r, flat.r, "the top bevel catches more light than the flat");
            Assert.Less(shaded.r, flat.r, "the bottom bevel less");
        }

        [TestCase("Face")]
        [TestCase("Body")]
        [TestCase("Shadow")]
        [TestCase("Ice")]
        public void Paint_PlacedSet_MeetsItselfAtEverySeam(string set)
        {
            var first = set == "Face" ? ArtSprite.FaceOuterTopLeft
                : set == "Body" ? ArtSprite.BodyOuterTopLeft
                : set == "Ice" ? ArtSprite.IceOuterTopLeft
                : ArtSprite.ShadowOuterTopLeft;
            ArtImage Piece(int index) => ArtPainter.Paint(recipe, palette, first + index);
            var places = new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) };
            var concaveSeamPixels = 0;

            for (var corner = 0; corner < places.Length; corner++)
            {
                var (signX, signY) = places[corner];
                var alongX = Piece(signY > 0 ? EdgeTopIndex : EdgeBottomIndex);
                var alongY = Piece(signX > 0 ? EdgeRightIndex : EdgeLeftIndex);

                // An outer corner's left column runs on into the edge along x,
                // its bottom row into the edge along y.
                var outer = Piece(corner);
                AssertSameProfile(Column(alongX, 0), Column(outer, 0), $"{set} outer {corner}: left column");
                AssertSameProfile(Column(alongY, 0), Row(outer, 0), $"{set} outer {corner}: bottom row");

                // An inside corner's notch floor runs on into the edge along
                // x, its side into the edge along y. A shadow is compared short
                // of the notch's reach: carried by its offset, an inside
                // corner's shadow sees the notch's rounded corner, which an
                // edge's does not, so the gap at an inside corner is a little
                // darker — by design.
                var concave = Piece(ConcaveIndex + corner);
                var shiftX = signX * recipe.FloorShadowOffsetPixels.x;
                var shiftY = signY * recipe.FloorShadowOffsetPixels.y;
                var rightLength = set == "Shadow" ? SeamClearOfTheNotch(shiftX, shiftY, concave.Height) : concave.Height;
                var topLength = set == "Shadow" ? SeamClearOfTheNotch(shiftY, shiftX, concave.Width) : concave.Width;
                if (rightLength > 0)
                {
                    AssertSameProfile(
                        Column(alongX, 0).Take(rightLength).ToList(), Column(concave, concave.Width - 1).Take(rightLength).ToList(),
                        $"{set} concave {corner}: right column");
                }

                if (topLength > 0)
                {
                    AssertSameProfile(
                        Column(alongY, 0).Take(topLength).ToList(), Row(concave, concave.Height - 1).Take(topLength).ToList(),
                        $"{set} concave {corner}: top row");
                }

                concaveSeamPixels += rightLength + topLength;

                if (set != "Shadow")
                {
                    // Deep inside, every piece is the flat top the fill is.
                    var fill = Piece(FillIndex);
                    AssertSameProfile(Column(fill, fill.Width - 1), Column(concave, 0), $"{set} concave {corner}: left column, beside the fill");
                    AssertSameProfile(Row(fill, fill.Height - 1), Row(concave, 0), $"{set} concave {corner}: bottom row, beside the fill");
                    AssertSameProfile(Row(fill, fill.Height - 1), Row(alongX, 0), $"{set} edge along x {corner}: its inner row, beside the fill");
                }
            }

            // Whatever the notch leaves out, the inside corners' seams are
            // still compared over most of a quarter's length in all.
            Assert.GreaterOrEqual(concaveSeamPixels, recipe.QuarterPixels, $"{set}: the inside corners' seams compared");
        }

        [Test]
        public void Paint_ShadowPieces_AreWidenedOutwardAndFallDownAndToTheRight()
        {
            var quarter = recipe.QuarterPixels;
            var margin = recipe.FloorShadowMarginPixels;
            var outer = ArtPainter.Paint(recipe, ArtSprite.ShadowOuterTopLeft);
            var top = ArtPainter.Paint(recipe, ArtSprite.ShadowEdgeTop);
            var bottom = ArtPainter.Paint(recipe, ArtSprite.ShadowEdgeBottom);
            var concave = ArtPainter.Paint(recipe, ArtSprite.ShadowConcaveTopLeft);

            Assert.Greater(margin, 0, "the shadow reaches past the cell");
            Assert.AreEqual((quarter + margin, quarter + margin), (outer.Width, outer.Height), "an outer corner widens on both outward sides");
            Assert.AreEqual((quarter, quarter + margin), (top.Width, top.Height), "an edge widens on its outward side");
            Assert.AreEqual((quarter, quarter), (concave.Width, concave.Height), "an inside corner does not widen");

            // Along an edge's column, outward from its edge: the model's
            // softened step, carried by the offset — down, so the top edge's
            // shadow is pulled in under the body and the bottom edge's pushed
            // out past it. An edge sprite's y runs outward from the body.
            var e = quarter - recipe.BlockGapPixels / 2.0;
            var down = -recipe.FloorShadowOffsetPixels.y;
            foreach (var y in new[] { 10.5, e + 0.5, e + 5.5, e + 10.5 })
            {
                Assert.AreEqual(ShadowAlpha(y - e + down), Column(top, 0)[(int)y].a, RoundingTolerance, $"the top edge's shadow at {y}");
                Assert.AreEqual(ShadowAlpha(y - e - down), Column(bottom, 0)[(int)y].a, RoundingTolerance, $"the bottom edge's shadow at {y}");
            }

            Assert.Greater(Column(bottom, 0)[(int)(e + 5.5)].a, Column(top, 0)[(int)(e + 5.5)].a, "it falls down");
            Assert.IsTrue(top.Pixels.All(p => p.r == 0), "black");
        }

        [Test]
        public void Paint_Studs_AreTheModelsStudAtSamplePoints()
        {
            // The default grid's bottom-left stud: its top, its wall, its
            // contact shadow alone, and its rim toward and away from the light.
            var studs = ArtPainter.Paint(recipe, ArtSprite.Studs);
            var gloss = ArtPainter.Paint(recipe, ArtSprite.StudGloss);
            var cx = StudCenters(recipe.StudsPerCellSide)[0];
            var cy = cx;
            var radius = recipe.StudDiameterPixels / 2.0;
            var top = recipe.StudTopOffsetPixels;
            var wall = recipe.StudWallOffsetPixels;
            var contact = recipe.StudContactOffsetPixels;
            var light = recipe.StudRimLightDirection.normalized;
            var rimRadius = radius - recipe.StudRimFullPixels;

            var samples = new (string What, double X, double Y)[]
            {
                ("the top", cx + top.x, cy + top.y),
                ("the wall", cx + wall.x, cy + wall.y - (radius - 1.0)),
                ("the contact shadow", cx + contact.x, cy + contact.y - (radius + 2.0)),
                ("the rim toward the light", cx + top.x + light.x * rimRadius, cy + top.y + light.y * rimRadius),
                ("the rim away from the light", cx + top.x - light.x * rimRadius, cy + top.y - light.y * rimRadius),
            };

            foreach (var (what, x, y) in samples)
            {
                // The pixel the point falls in, at its centre.
                var px = System.Math.Floor(x) + 0.5;
                var py = System.Math.Floor(y) + 0.5;
                var (tone, alpha, rimLight) = StudModel(px, py, cx, cy);

                var stud = Pixel(studs, px, py);
                Assert.AreEqual(alpha * 255.0, stud.a, RoundingTolerance, $"{what}: coverage");
                if (alpha > 0.0)
                {
                    Assert.AreEqual(Srgb(tone / recipe.ShadeHeadroom), stud.r, RoundingTolerance, $"{what}: tone {tone}, stored for the lit material");
                }

                Assert.AreEqual(rimLight * 255.0, Pixel(gloss, px, py).a, RoundingTolerance, $"{what}: rim light");
            }

            Assert.Greater(Pixel(gloss, samples[3].X, samples[3].Y).a, 0, "the rim toward the light is lit");
            Assert.AreEqual(0, Pixel(gloss, samples[4].X, samples[4].Y).a, "the rim away from it is not");
            Assert.IsTrue(gloss.Pixels.All(p => p.r == 255), "the rim light is white");
        }

        [Test]
        public void Paint_Studs_PaintsOneStudPerGridPointAndLeavesTheCellsCornersClear()
        {
            var studs = ArtPainter.Paint(recipe, ArtSprite.Studs);

            Assert.AreEqual(recipe.StudsPerCellSide * recipe.StudsPerCellSide, CountStudCentres(studs), "one stud per grid point");
            Assert.AreEqual(0, Pixel(studs, 0.5, 0.5).a, "the cell's corner");
            Assert.AreEqual(0, Pixel(studs, recipe.CellPixels - 0.5, recipe.CellPixels - 0.5).a, "the opposite corner");
        }



        [Test]
        public void Paint_GateArrowOutline_CoversTheArrowAndReachesPastIt()
        {
            var arrow = ArtPainter.Paint(recipe, ArtSprite.GateArrow);
            var outline = ArtPainter.Paint(recipe, ArtSprite.GateArrowOutline);

            Assert.AreEqual(arrow.Width, outline.Width);
            Assert.AreEqual(arrow.Height, outline.Height);
            for (var i = 0; i < arrow.Pixels.Count; i++)
            {
                Assert.GreaterOrEqual(outline.Pixels[i].a, arrow.Pixels[i].a, $"pixel {i}");
            }

            Assert.IsTrue(
                Enumerable.Range(0, arrow.Pixels.Count).Any(i => outline.Pixels[i].a == 255 && arrow.Pixels[i].a == 0),
                "the outline shows beyond the arrow");
            Assert.IsTrue(Row(outline, 0).All(p => p.a == 0) && Row(outline, outline.Height - 1).All(p => p.a == 0), "inside the sprite");
        }

        [Test]
        public void Paint_Fill_IsOpaqueEverywhere()
        {
            var fill = ArtPainter.Paint(recipe, ArtSprite.QuarterFill);

            Assert.IsTrue(fill.Pixels.All(p => p.a == 255));
        }

        [Test]
        public void Paint_Edge_ShowsTheStraightProfileOnBothSeamsAlongItAndIsOpaqueOnTheInsideSeam()
        {
            var edge = ArtPainter.Paint(recipe, ArtSprite.QuarterEdge);
            var profile = Column(edge, 0);

            AssertSameProfile(profile, Column(edge, edge.Width - 1), "right column");
            Assert.IsTrue(Row(edge, 0).All(p => p.a == 255), "the bottom row meets the inside of the shape");
        }

        [Test]
        public void Paint_OuterCorner_MeetsStraightOutlinesOnBothSeams()
        {
            var profile = Column(ArtPainter.Paint(recipe, ArtSprite.QuarterEdge), 0);
            var outer = ArtPainter.Paint(recipe, ArtSprite.QuarterOuter);

            AssertSameProfile(profile, Column(outer, 0), "left column");
            AssertSameProfile(profile, Row(outer, 0), "bottom row");
        }

        [Test]
        public void Paint_ConcaveCorner_IsOpaqueOnItsInsideSeamsAndMeetsStraightOutlinesOnTheOthers()
        {
            var profile = Column(ArtPainter.Paint(recipe, ArtSprite.QuarterEdge), 0);
            var concave = ArtPainter.Paint(recipe, ArtSprite.QuarterConcave);

            Assert.IsTrue(Column(concave, 0).All(p => p.a == 255), "left column");
            Assert.IsTrue(Row(concave, 0).All(p => p.a == 255), "bottom row");
            AssertSameProfile(profile, Column(concave, concave.Width - 1), "right column");
            AssertSameProfile(profile, Row(concave, concave.Height - 1), "top row");
        }

        [Test]
        public void Paint_OuterCorner_IsTransparentAtTheCellCornerAndOpaqueAtTheCellCentre()
        {
            var outer = ArtPainter.Paint(recipe, ArtSprite.QuarterOuter);

            Assert.AreEqual(0, outer.Pixels[outer.Pixels.Count - 1].a, "the cell's corner is outside the rounded outline");
            Assert.AreEqual(255, outer.Pixels[0].a, "the cell's centre is face");
        }

        [Test]
        public void Paint_AxisArrow_IsNineSlicedAroundItsHeads()
        {
            var arrow = ArtPainter.Paint(recipe, ArtSprite.AxisArrow);

            Assert.Greater(arrow.Border.x, 0f);
            Assert.AreEqual(arrow.Border.x, arrow.Border.z);
            var middle = Column(arrow, arrow.Width / 2);
            for (var i = (int)arrow.Border.x; i < arrow.Width - (int)arrow.Border.z; i++)
            {
                CollectionAssert.AreEqual(middle, Column(arrow, i), $"column {i} of the stretched middle holds only the shaft");
            }
        }

        [TestCase(ArtSprite.RoundedRect)]
        public void Paint_SlicedBox_HasOnlyStraightProfileInItsStretchedMiddle(ArtSprite sprite)
        {
            var box = ArtPainter.Paint(recipe, sprite);

            Assert.Greater(box.Border.x, 0f);
            Assert.AreEqual(new Vector4(box.Border.x, box.Border.x, box.Border.x, box.Border.x), box.Border, "the same border on every side");
            var border = (int)box.Border.x;
            var middleColumn = Column(box, box.Width / 2);
            var middleRow = Row(box, box.Height / 2);
            for (var i = border; i < box.Width - border; i++)
            {
                CollectionAssert.AreEqual(middleColumn, Column(box, i), $"column {i}");
            }

            for (var j = border; j < box.Height - border; j++)
            {
                CollectionAssert.AreEqual(middleRow, Row(box, j), $"row {j}");
            }
        }

        [Test]
        public void Paint_ShutterSlats_MeetAtAGrooveOnTheTopAndBottomEdges()
        {
            var slats = ArtPainter.Paint(recipe, ArtSprite.ShutterSlats);
            var groove = (byte)System.Math.Round(recipe.SlatGapTone * 255.0, System.MidpointRounding.AwayFromZero);

            Assert.IsTrue(Row(slats, 0).All(p => p.r == groove && p.a == 255), "bottom row");
            Assert.IsTrue(Row(slats, slats.Height - 1).All(p => p.r == groove && p.a == 255), "top row");
        }

        [Test]
        public void Paint_KeyGem_SitsInsideTheKeysHole()
        {
            var body = ArtPainter.Paint(recipe, ArtSprite.KeyBody);
            var gem = ArtPainter.Paint(recipe, ArtSprite.KeyGem);
            var center = recipe.KeyHeightPixels / 2;

            Assert.AreEqual(body.Width, gem.Width);
            Assert.AreEqual(body.Height, gem.Height);
            Assert.AreEqual(0, body.Pixels[center * body.Width + center].a, "the bow's hole");
            Assert.AreEqual(255, gem.Pixels[center * gem.Width + center].a, "filled by the gem");
        }

        [TestCase(ArtSprite.Clock)]
        [TestCase(ArtSprite.Restart)]
        [TestCase(ArtSprite.Sparkle)]
        public void Paint_Icon_IsWhiteAndUnsliced(ArtSprite sprite)
        {
            var icon = ArtPainter.Paint(recipe, sprite);

            Assert.AreEqual(Vector4.zero, icon.Border);
            Assert.IsTrue(icon.Pixels.All(p => p.r == 255 && p.g == 255 && p.b == 255), "tinted where placed, so painted white");
            Assert.IsTrue(icon.Pixels.Any(p => p.a == 255), "and drawn somewhere");
        }

        [Test]
        public void Paint_Clock_HasHandsAtTheCentreARimAndAClearFace()
        {
            var clock = ArtPainter.Paint(recipe, ArtSprite.Clock);
            var size = clock.Width;
            var middleRow = Row(clock, size / 2);

            // Lower left, halfway to the rim: away from both hands, which
            // point up and right.
            var face = size / 2 - size / 5;

            Assert.AreEqual(255, clock.Pixels[size / 2 * size + size / 2].a, "the hands meet at the centre");
            Assert.AreEqual(0, clock.Pixels[face * size + face].a, "the face between the hands");
            Assert.AreEqual(0, middleRow[0].a, "outside the rim");
            Assert.IsTrue(middleRow.Take(size / 4).Any(p => p.a == 255), "the rim, on the left of the middle row");
        }

        [Test]
        public void Paint_Restart_HasAnArcWithAGapAndAHeadAtItsEnd()
        {
            var restart = ArtPainter.Paint(recipe, ArtSprite.Restart);
            var size = restart.Width;
            var center = size / 2.0;
            var radius = recipe.RestartRadius * size;

            // On the ring's middle line in the cut-away upper-right quarter,
            // low enough and far enough right to miss the head.
            var gap = Pixel(restart, center + 0.92 * radius, center + 0.38 * radius);

            // On the ring's middle line at 6 o'clock.
            var bottom = Pixel(restart, center, center - radius);

            // Just past the arc's end at 12 o'clock, inside the head.
            var head = Pixel(restart, center + recipe.RestartHeadLength * size / 3.0, center + radius);

            Assert.AreEqual(0, gap.a, "the gap");
            Assert.AreEqual(255, bottom.a, "the arc");
            Assert.AreEqual(255, head.a, "the head");
        }

        [TestCase(ArtSprite.Cube)]
        [TestCase(ArtSprite.CubeHighlight)]
        public void Paint_CubeLayer_IsTheRecipesSizeUnslicedAndClearAtTheCorners(ArtSprite sprite)
        {
            var cube = ArtPainter.Paint(recipe, sprite);
            var last = cube.Width - 1;

            Assert.AreEqual(recipe.CubePixels, cube.Width);
            Assert.AreEqual(recipe.CubePixels, cube.Height);
            Assert.AreEqual(Vector4.zero, cube.Border);
            Assert.AreEqual(0, cube.Pixels[0].a, "bottom-left corner");
            Assert.AreEqual(0, cube.Pixels[last].a, "bottom-right corner");
            Assert.AreEqual(0, cube.Pixels[last * cube.Width].a, "top-left corner");
            Assert.AreEqual(0, cube.Pixels[last * cube.Width + last].a, "top-right corner");
        }

        [Test]
        public void Paint_Cube_IsAGreyShadeToTintOpaqueInTheMiddleAndItsHighlightWhite()
        {
            // Split as a block face is (D80): the shade is grey, for the lit
            // material to tint the block's colour; the highlight is white, for
            // the specular material to add.
            var cube = ArtPainter.Paint(recipe, ArtSprite.Cube);
            var highlight = ArtPainter.Paint(recipe, ArtSprite.CubeHighlight);

            Assert.AreEqual(255, Pixel(cube, cube.Width / 2.0, cube.Height / 2.0).a, "the middle");
            Assert.IsTrue(cube.Pixels.Where(p => p.a > 0).All(p => p.r == p.g && p.g == p.b), "the shade is grey");
            Assert.IsTrue(highlight.Pixels.Where(p => p.a > 0).All(p => p.r == 255 && p.g == 255 && p.b == 255), "the highlight is white");
            Assert.IsTrue(highlight.Pixels.Any(p => p.a > 0), "and lies somewhere");
        }

        [TestCase(ArtSprite.Shard, 0)]
        [TestCase(ArtSprite.Shard2, 1)]
        [TestCase(ArtSprite.Shard3, 2)]
        public void Paint_Shard_IsTheRecipesSizeOpaqueEnoughInsideItsOutlineAndClearAtTheCorners(ArtSprite sprite, int outline)
        {
            var shard = ArtPainter.Paint(recipe, palette, sprite);
            var corners = recipe.ShardOutlines[outline].Points;
            var size = recipe.ShardPixels;
            var centre = new Vector2(corners.Average(p => p.x), corners.Average(p => p.y)) * size;
            var last = shard.Width - 1;

            Assert.AreEqual(size, shard.Width);
            Assert.AreEqual(size, shard.Height);
            Assert.AreEqual(Vector4.zero, shard.Border);
            Assert.That(Pixel(shard, centre.x, centre.y).a, Is.GreaterThanOrEqualTo((int)(recipe.ShardBaseAlpha * 255) - RoundingTolerance), "glassy inside, at least the base opacity");
            Assert.AreEqual(0, shard.Pixels[0].a, "bottom-left corner");
            Assert.AreEqual(0, shard.Pixels[last].a, "bottom-right corner");
            Assert.AreEqual(0, shard.Pixels[last * shard.Width].a, "top-left corner");
            Assert.AreEqual(0, shard.Pixels[last * shard.Width + last].a, "top-right corner");
        }

        [Test]
        public void Paint_Shard_IsBakedInThePalettesShardColour()
        {
            // Baked, not tinted: the colour is the Runtime Config's, painted in.
            var corners = recipe.ShardOutlines[0].Points;
            var centre = new Vector2(corners.Average(p => p.x), corners.Average(p => p.y)) * recipe.ShardPixels;
            var blue = Pixel(ArtPainter.Paint(recipe, palette, ArtSprite.Shard), centre.x, centre.y);
            var serialized = new SerializedObject(config);
            serialized.FindProperty("shardColor").colorValue = new Color(1f, 0.2f, 0.2f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var red = Pixel(ArtPainter.Paint(recipe, ArtPalette.From(config), ArtSprite.Shard), centre.x, centre.y);

            Assert.Greater(blue.b, blue.r, "the default ice is blue");
            Assert.Greater(red.r, red.b, "a red shard colour paints it red");
        }

        [Test]
        public void Paint_GateGlow_IsABumpAcrossTheGateHalvingAtItsHalfDepthAndClearAtTheFarEnd()
        {
            var glow = ArtPainter.Paint(recipe, ArtSprite.GateGlow);
            var size = recipe.GateGlowPixels;
            var middle = Column(glow, size / 2);
            var gateRow = Row(glow, 0);

            // The row whose centre lies nearest the half depth, and how far
            // that is from the gate row's centre, in shares of the sprite.
            var halfRow = (int)System.Math.Round(recipe.GateGlowHalfDepth * size - 0.5);
            var depth = (double)(halfRow - 0) / size;

            Assert.AreEqual(size, glow.Width);
            Assert.AreEqual(size, glow.Height);
            Assert.AreEqual(Vector4.zero, glow.Border);
            Assert.IsTrue(glow.Pixels.All(p => p.r == 255 && p.g == 255 && p.b == 255), "tinted where placed, so painted white");
            Assert.That(gateRow[0].a, Is.LessThanOrEqualTo(RoundingTolerance), "nothing at one end of the gate");
            Assert.That(gateRow[size - 1].a, Is.LessThanOrEqualTo(RoundingTolerance), "nor at the other");
            Assert.AreEqual(gateRow.Max(p => p.a), gateRow[size / 2].a, "strongest at the gate's middle");
            for (var x = 0; x < size; x++)
            {
                Assert.That(System.Math.Abs(gateRow[x].a - gateRow[size - 1 - x].a), Is.LessThanOrEqualTo(RoundingTolerance), $"column {x}: the bump is symmetric");
            }

            for (var y = 1; y < size; y++)
            {
                Assert.LessOrEqual(middle[y].a, middle[y - 1].a, $"row {y}: fades away from the gate, never back");
            }

            Assert.AreEqual(0, middle[size - 1].a, "nothing at the far end");
            Assert.AreEqual(
                middle[0].a * System.Math.Pow(0.5, depth / recipe.GateGlowHalfDepth), middle[halfRow].a, 2 * RoundingTolerance,
                "halved over each Gate Glow Half Depth");
        }

        [Test]
        public void Paint_RoundGlow_IsOpaqueInTheMiddleClearAtItsRimAndRound()
        {
            var glow = ArtPainter.Paint(recipe, ArtSprite.RoundGlow);
            var size = glow.Width;
            var last = size - 1;
            var middleRow = Row(glow, size / 2);

            Assert.AreEqual(Vector4.zero, glow.Border);
            Assert.AreEqual(size, glow.Height, "square");
            Assert.IsTrue(glow.Pixels.All(p => p.r == 255 && p.g == 255 && p.b == 255), "tinted where placed, so painted white");
            Assert.AreEqual(255, Pixel(glow, size / 2.0, size / 2.0).a, "full strength in the middle");
            Assert.AreEqual(0, middleRow[0].a, "nothing at the left rim");
            Assert.AreEqual(0, middleRow[last].a, "nothing at the right rim");
            Assert.AreEqual(0, glow.Pixels[0].a, "nothing in a corner");
            for (var x = size / 2 + 1; x < size; x++)
            {
                Assert.LessOrEqual(middleRow[x].a, middleRow[x - 1].a, $"column {x}: fades away from the middle, never back");
            }

            for (var j = 0; j < size; j++)
            {
                for (var i = 0; i < size; i++)
                {
                    var pixel = glow.Pixels[j * size + i].a;
                    Assert.AreEqual(pixel, glow.Pixels[j * size + (last - i)].a, $"({i}, {j}) mirrors across");
                    Assert.AreEqual(pixel, glow.Pixels[i * size + j].a, $"({i}, {j}) mirrors about the diagonal");
                }
            }
        }

        [Test]
        public void Paint_Sparkle_IsAStarOnTheAxesOverASoftHaloWithABrightCore()
        {
            var sparkle = ArtPainter.Paint(recipe, ArtSprite.Sparkle);
            var center = sparkle.Width / 2.0;
            var last = sparkle.Width - 1;

            // Halfway to a tip along each axis, and as far out along each
            // diagonal, where only the halo reaches.
            var reach = 0.5 * center;
            var diagonal = reach / System.Math.Sqrt(2.0);
            var onDiagonal = Pixel(sparkle, center + diagonal, center + diagonal).a;

            Assert.AreEqual(recipe.SparklePixels, sparkle.Width);
            Assert.AreEqual(255, Pixel(sparkle, center, center).a, "the core");
            Assert.Greater(Pixel(sparkle, center + reach, center).a, onDiagonal, "an arm toward the right tip, brighter than the halo beside it");
            Assert.Greater(Pixel(sparkle, center - reach, center).a, onDiagonal, "toward the left tip");
            Assert.Greater(Pixel(sparkle, center, center + reach).a, onDiagonal, "toward the top tip");
            Assert.Greater(Pixel(sparkle, center, center - reach).a, onDiagonal, "toward the bottom tip");
            Assert.Greater(onDiagonal, 0, "the halo between the tips");
            Assert.AreEqual(0, sparkle.Pixels[0].a, "nothing in a corner");
            Assert.AreEqual(0, sparkle.Pixels[last * sparkle.Width + last].a, "nor in the opposite one");
        }

        [TestCase(ArtSprite.ImpactRing)]
        [TestCase(ArtSprite.Flame)]
        [TestCase(ArtSprite.Puff)]
        public void Paint_JokerPiece_HasAWhiteMiddleASolidDarkEdgeAndClearsBeforeItsRim(ArtSprite sprite)
        {
            var image = ArtPainter.Paint(recipe, sprite);
            var edgeTone = recipe.JokerEdgeTone * 255f;
            var last = image.Width - 1;

            Assert.AreEqual(image.Width, image.Height, "square");
            Assert.IsTrue(image.Pixels.All(p => p.r == p.g && p.g == p.b), "grey, to be tinted");
            Assert.IsTrue(image.Pixels.Any(p => p.a == 255 && p.r == 255), "a white middle, solid");
            Assert.IsTrue(image.Pixels.Any(p => p.a > 230 && p.r < edgeTone + 25f), "an edge near its dark tone while still solid");
            Assert.IsTrue(image.Pixels.All(p => p.r >= edgeTone - RoundingTolerance), "nowhere darker than the edge tone");
            for (var i = 0; i <= last; i++)
            {
                Assert.AreEqual(0, image.Pixels[i].a, $"bottom row, {i}");
                Assert.AreEqual(0, image.Pixels[last * image.Width + i].a, $"top row, {i}");
                Assert.AreEqual(0, image.Pixels[i * image.Width].a, $"left column, {i}");
                Assert.AreEqual(0, image.Pixels[i * image.Width + last].a, $"right column, {i}");
            }
        }

        [Test]
        public void Paint_ImpactRing_IsOpenInTheMiddle()
        {
            var ring = ArtPainter.Paint(recipe, ArtSprite.ImpactRing);

            Assert.AreEqual(0, Pixel(ring, ring.Width / 2.0, ring.Height / 2.0).a);
        }

        [Test]
        public void Paint_Flame_IsWideAtItsHeadAtTheTopAndNarrowsToTheFoot()
        {
            var flame = ArtPainter.Paint(recipe, ArtSprite.Flame);
            int Shown(double height) => Row(flame, (int)(height * flame.Height)).Count(p => p.a > 0);

            Assert.Greater(Shown(0.7), Shown(0.4));
            Assert.Greater(Shown(0.4), Shown(0.15));
        }

        [Test]
        public void Paint_SweepBand_IsWhiteSoftAtTheSidesAndEvenFromBottomToTop()
        {
            var band = ArtPainter.Paint(recipe, ArtSprite.SweepBand);
            var bottom = Row(band, 0);
            var middle = band.Width / 2;

            Assert.IsTrue(band.Pixels.All(p => p.r == 255 && p.g == 255 && p.b == 255));
            Assert.Greater(bottom[middle].a, 250, "full along its middle");
            Assert.Less(bottom[0].a, 5, "nothing at the left");
            Assert.Less(bottom[band.Width - 1].a, 5, "nor at the right");
            for (var y = 1; y < band.Height; y++)
            {
                CollectionAssert.AreEqual(bottom, Row(band, y), $"row {y}");
            }
        }

        /// <summary>
        /// The centres of the studs along one axis of the cell sprite:
        /// Stud Spacing Pixels apart, centred on the cell.
        /// </summary>
        private List<double> StudCenters(int perSide)
        {
            double spacing = recipe.StudSpacingPixels;
            var center = recipe.CellPixels / 2.0;
            var first = center - (perSide - 1) * spacing / 2.0;
            return Enumerable.Range(0, perSide).Select(i => first + i * spacing).ToList();
        }

        /// <summary>The number of separate opaque shapes in <paramref name="image"/>, each pixel joined to its four neighbours.</summary>
        private static int CountStudCentres(ArtImage image)
        {
            var seen = new bool[image.Pixels.Count];
            var shapes = 0;
            for (var start = 0; start < seen.Length; start++)
            {
                if (seen[start] || image.Pixels[start].a != 255)
                {
                    continue;
                }

                shapes++;
                var open = new Stack<int>();
                open.Push(start);
                seen[start] = true;
                while (open.Count > 0)
                {
                    var index = open.Pop();
                    var x = index % image.Width;
                    var y = index / image.Width;
                    foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                    {
                        var next = ny * image.Width + nx;
                        if (nx >= 0 && nx < image.Width && ny >= 0 && ny < image.Height && !seen[next] && image.Pixels[next].a == 255)
                        {
                            seen[next] = true;
                            open.Push(next);
                        }
                    }
                }
            }

            return shapes;
        }

        /// <summary>The first pixel, from the bottom of <paramref name="column"/>, that is less than half covered: where its shape's edge lies.</summary>
        /// <summary>
        /// How deep a sprite pixel centre <c>(x, y)</c> lies inside its body's
        /// edge, and the direction that edge faces on the board, worked out
        /// from the recipe's geometry: the edge at <c>e = q − gap/2</c>, an
        /// outer corner's arc about <c>e − radius</c>, an inside corner's
        /// notch about <c>e + its radius</c>, each mirrored by the place's signs.
        /// </summary>
        private (double depth, double outX, double outY) Geometry(string shape, int signX, int signY, double x, double y)
        {
            var e = recipe.QuarterPixels - recipe.BlockGapPixels / 2.0;
            switch (shape)
            {
                case "fill":
                    return (recipe.QuarterPixels, 0.0, 0.0);
                case "edge":
                    // An edge sprite's edge is its top, whichever side it is posed on.
                    return (e - y, signX, signY);
                case "outer":
                {
                    var c = e - recipe.CornerRadiusPixels;
                    var length = System.Math.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    return (recipe.CornerRadiusPixels - length, signX * (x - c) / length, signY * (y - c) / length);
                }

                default:
                {
                    var c = e + recipe.ConcaveRadiusPixels;
                    var length = System.Math.Sqrt((c - x) * (c - x) + (c - y) * (c - y));
                    return (length - recipe.ConcaveRadiusPixels, signX * (c - x) / length, signY * (c - y) / length);
                }
            }
        }

        /// <summary>
        /// The reference model's grey shade and white highlight
        /// <paramref name="depth"/> pixels inside an edge facing
        /// <c>(outX, outY)</c> (reference_render.py): the height rises as a
        /// quarter circle, its slope gives the normal, one light lights it by
        /// Blinn-Phong, and the occlusion is the recipe's falloff.
        /// </summary>
        private (double shade, double specular) Model(double depth, double outX, double outY)
        {
            double bevel = recipe.BevelPixels;
            var t = System.Math.Min(1.0, System.Math.Max(0.0, depth / bevel));

            // The height's slope, h' = H/B · (1 − t)/√(1 − (1 − t)²); the
            // normal is (h' · out, 1), normalised.
            var slope = t >= 1.0 ? 0.0 : recipe.BodyHeightPixels / bevel * (1.0 - t) / System.Math.Sqrt(1.0 - (1.0 - t) * (1.0 - t));
            var n = Normalize(slope * outX, slope * outY, 1.0);
            var l = Normalize(recipe.LightDirection.x, recipe.LightDirection.y, recipe.LightDirection.z);
            var h = Normalize(l.x, l.y, l.z + 1.0);

            var diffuse = System.Math.Max(0.0, n.x * l.x + n.y * l.y + n.z * l.z);
            var specular = recipe.SpecularStrength * System.Math.Pow(System.Math.Max(0.0, n.x * h.x + n.y * h.y + n.z * h.z), recipe.Shininess);
            var fade = SmoothStep(0.0, recipe.OcclusionFootPixels, depth);
            var occlusion = System.Math.Max(recipe.OcclusionMinimum, 1.0 - recipe.OcclusionFoot * (1.0 - fade));
            return ((recipe.Ambient + recipe.Diffuse * diffuse) * occlusion, specular);
        }

        /// <summary>
        /// The reference model's stud at pixel centre <c>(x, y)</c>, its grid
        /// point at <c>(cx, cy)</c> (reference_render.py, step 4): the tinted
        /// sprite's tone and coverage — the contact shadow, the wall and the
        /// top over one another — and the rim light's alpha over the top.
        /// </summary>
        private (double tone, double alpha, double rimLight) StudModel(double x, double y, double cx, double cy)
        {
            var radius = recipe.StudDiameterPixels / 2.0;
            double edge = recipe.StudEdgePixels;
            var co = recipe.StudContactOffsetPixels;
            var wo = recipe.StudWallOffsetPixels;
            var to = recipe.StudTopOffsetPixels;
            var light = recipe.StudRimLightDirection.normalized;

            var contact = 1.0 - SmoothStep(radius + recipe.StudContactInnerPixels, radius + recipe.StudContactOuterPixels, Distance(x, y, cx + co.x, cy + co.y));
            var wall = 1.0 - SmoothStep(radius - edge, radius + edge, Distance(x, y, cx + wo.x, cy + wo.y));
            var r = Distance(x, y, cx + to.x, cy + to.y);
            var top = 1.0 - SmoothStep(radius - edge, radius + edge, r);
            var rim = SmoothStep(radius - recipe.StudRimInnerPixels, radius - recipe.StudRimFullPixels, r)
                      * (1.0 - SmoothStep(radius - recipe.StudRimFadePixels, radius, r));
            var along = ((x - cx) * light.x + (y - cy) * light.y) / radius;
            var toward = System.Math.Max(0.0, along);
            var away = System.Math.Max(0.0, -along);

            var under = OverTone((recipe.StudWallTone, wall), (0.0, recipe.StudContactAlpha * contact));
            var stud = OverTone((recipe.StudTopTone * (1.0 - recipe.StudRimDarken * rim * away), top), under);
            var rimLight = recipe.StudRimLightAlpha * rim * System.Math.Pow(toward, recipe.StudRimLightExponent) * top;
            return (stud.tone, stud.alpha, rimLight);
        }

        /// <summary>
        /// How many pixels of an inside corner's shadow seam, from the cell's
        /// centre, lie clear of its notch: where the notch's rounded corner
        /// moves the shadow by less than half a byte, so a straight edge's
        /// shadow matches it to within the rounding tolerance.
        /// </summary>
        /// <remarks>
        /// The seam runs at <c>q − ½</c>; the offset carries the shadow's
        /// sample <paramref name="acrossShift"/> across it and
        /// <paramref name="alongShift"/> along it. The notch's corner is at
        /// <c>c = e + its radius</c> on both axes. When the sample lands a
        /// distance <c>d</c> short of <c>c</c> across, a point <c>s</c> short
        /// of <c>c</c> along sees the corner at <c>√(d² + s²)</c> instead of
        /// the edge at <c>s</c>, more by under <c>d² / 2s</c>; the softened
        /// step changes by at most <c>alpha · 255 · 1.5 / (2 · spread)</c>
        /// bytes a pixel, so the seam is clear while <c>s ≥ d² / 2ε</c>, with
        /// <c>ε</c> half a byte in pixels. Landing past <c>c</c>, the sample
        /// meets the notch only once it reaches <c>c</c> along.
        /// </remarks>
        private int SeamClearOfTheNotch(double acrossShift, double alongShift, int length)
        {
            double quarter = recipe.QuarterPixels;
            var corner = quarter - recipe.BlockGapPixels / 2.0 + recipe.ConcaveRadiusPixels;
            var bytesPerPixel = recipe.FloorShadowAlpha * 255.0 * 1.5 / (2.0 * recipe.FloorShadowSpreadPixels);
            var epsilon = 0.5 / bytesPerPixel;

            var shortOfCorner = corner - (quarter - 0.5 - acrossShift);
            var clearance = shortOfCorner > 0.0 ? shortOfCorner * shortOfCorner / (2.0 * epsilon) : 0.0;
            var limit = corner - clearance + alongShift;
            return (int)System.Math.Max(0.0, System.Math.Min(length, System.Math.Ceiling(limit - 0.5)));
        }

        /// <summary>A floor-shadow piece's alpha byte <paramref name="sd"/> pixels outside its offset edge, by the model.</summary>
        private double ShadowAlpha(double sd)
        {
            double spread = recipe.FloorShadowSpreadPixels;
            return recipe.FloorShadowAlpha * (1.0 - SmoothStep(-spread, spread, sd)) * 255.0;
        }

        /// <summary>One colour over another, as alpha blending composes them, in linear light.</summary>
        private static (double tone, double alpha) OverTone((double tone, double alpha) top, (double tone, double alpha) bottom)
        {
            var bottomShown = bottom.alpha * (1.0 - top.alpha);
            var alpha = top.alpha + bottomShown;
            return alpha <= 0.0 ? (top.tone, 0.0) : ((top.tone * top.alpha + bottom.tone * bottomShown) / alpha, alpha);
        }

        /// <summary>The byte a linear share is stored as in an sRGB texture.</summary>
        private static double Srgb(double linear)
        {
            var c = System.Math.Min(1.0, System.Math.Max(0.0, linear));
            return (c <= 0.0031308 ? c * 12.92 : 1.055 * System.Math.Pow(c, 1.0 / 2.4) - 0.055) * 255.0;
        }

        private static (double x, double y, double z) Normalize(double x, double y, double z)
        {
            var length = System.Math.Sqrt(x * x + y * y + z * z);
            return (x / length, y / length, z / length);
        }

        private static double Distance(double x, double y, double cx, double cy) =>
            System.Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

        private static double SmoothStep(double from, double to, double value)
        {
            var t = System.Math.Min(1.0, System.Math.Max(0.0, (value - from) / (to - from)));
            return t * t * (3.0 - 2.0 * t);
        }

        private static Color32 Pixel(ArtImage image, double x, double y) =>
            image.Pixels[(int)System.Math.Floor(y) * image.Width + (int)System.Math.Floor(x)];

        private static List<Color32> Column(ArtImage image, int x) =>
            Enumerable.Range(0, image.Height).Select(y => image.Pixels[y * image.Width + x]).ToList();

        private static List<Color32> Row(ArtImage image, int y) =>
            Enumerable.Range(0, image.Width).Select(x => image.Pixels[y * image.Width + x]).ToList();

        /// <summary>
        /// Asserts two seam profiles match: alpha everywhere, and tone wherever
        /// it can show — at a pixel with some alpha on either side, or next to
        /// one, where filtering blends it in. Deeper in a transparent run the
        /// tone is never seen, and a light piece leaves it undefined where two
        /// edges are equally near: on the diagonal at the cell's centre, or in
        /// the corner of a notch, between a lit edge and a shaded one.
        /// </summary>
        private static void AssertSameProfile(IReadOnlyList<Color32> expected, IReadOnlyList<Color32> actual, string label)
        {
            Assert.AreEqual(expected.Count, actual.Count, label);
            var tonesCompared = 0;
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.LessOrEqual(Mathf.Abs(expected[i].a - actual[i].a), RoundingTolerance, $"{label}, pixel {i}: alpha");

                if (CanShow(expected, i) || CanShow(actual, i))
                {
                    Assert.LessOrEqual(Mathf.Abs(expected[i].r - actual[i].r), RoundingTolerance, $"{label}, pixel {i}: tone");
                    tonesCompared++;
                }
            }

            Assert.Greater(tonesCompared, 0, $"{label}: some of the profile shows, so its tone was compared");
        }

        /// <summary>True when pixel <paramref name="i"/> of <paramref name="profile"/> or a neighbour along it has any alpha.</summary>
        private static bool CanShow(IReadOnlyList<Color32> profile, int i) =>
            profile[i].a > 0 || (i > 0 && profile[i - 1].a > 0) || (i + 1 < profile.Count && profile[i + 1].a > 0);
    }
}
