using System;
using System.IO;
using System.Linq;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="GlyphBounds"/> (Module 50): the drawn shape's bounds
    /// are measured from its covered pixels inside the sprite's rect, read
    /// from the image file whether or not the UI atlas is packed; the share
    /// of a box the shape fills is its larger side over the sprite's larger
    /// side, in the sprite's pixels, also for a sprite that is not square or
    /// covers part of its file, and Kenney's cross fills 0.64; and the rect
    /// it is fitted to draws that shape at the height asked, centred on the
    /// point asked.
    /// </summary>
    public class GlyphBoundsTests
    {
        private const int Size = 10;
        private const float Tolerance = 1e-4f;
        private const float PixelTolerance = 1e-3f;
        private const string MetaExtension = ".meta";
        private const string UiAtlasPath = "Assets/Art/UI.spriteatlasv2";

        // The drawn shapes (alpha of 128 and up), in file pixels from the
        // bottom left, measured on the files: home.png is 100 x 100, a single
        // sprite in the UI atlas; Restart.png is 128 x 128, in the board atlas.
        private const string HomePath = "Assets/ThirdParty/Kenney/GameIcons/home.png";
        private const int HomeFileSize = 100;
        private static readonly RectInt HomeShape = new RectInt(20, 18, 64, 63);
        private const string RestartPath = "Assets/Art/Generated/Restart.png";
        private const int RestartFileSize = 128;
        private static readonly RectInt RestartShape = new RectInt(19, 19, 90, 103);

        // cross.png is 100 x 100 and draws its cross from (18, 20) to (82, 84):
        // 64 across both ways. It is a single sprite in the UI atlas.
        private const string CrossPath = "Assets/ThirdParty/Kenney/GameIcons/cross.png";
        private const float CrossFraction = 0.64f;

        // A sprite twice as wide as it is high.
        private const int WideWidth = 20;
        private const int WideHeight = 10;

        private static readonly Color32 Clear = new Color32(255, 255, 255, 0);
        private static readonly Color32 Drawn = new Color32(255, 255, 255, 255);
        private static readonly Color32 Faint = new Color32(255, 255, 255, GlyphBounds.DrawnAlpha - 1);

        [Test]
        public void Measure_Block_IsItsCoveredPixelsAsSharesBottomFirst()
        {
            // Columns 2 to 5 and rows 1 to 7, rows counted from the bottom.
            var pixels = Image((x, y) => x >= 2 && x <= 5 && y >= 1 && y <= 7);

            var bounds = GlyphBounds.Measure(pixels, Size, Size);

            Assert.AreEqual(0.2f, bounds.x, Tolerance);
            Assert.AreEqual(0.1f, bounds.y, Tolerance);
            Assert.AreEqual(0.4f, bounds.width, Tolerance);
            Assert.AreEqual(0.7f, bounds.height, Tolerance);
        }

        [Test]
        public void Measure_FaintPixels_AreNotDrawn()
        {
            var pixels = Image((x, y) => x == 4 && y == 4);
            pixels[0] = Faint;

            var bounds = GlyphBounds.Measure(pixels, Size, Size);

            Assert.AreEqual(0.4f, bounds.x, Tolerance, "the faint corner pixel is left out");
            Assert.AreEqual(0.1f, bounds.width, Tolerance);
        }

        [Test]
        public void Measure_NothingDrawn_Throws()
        {
            var pixels = Enumerable.Repeat(Clear, Size * Size).ToArray();

            Assert.Throws<ArgumentException>(() => GlyphBounds.Measure(pixels, Size, Size));
        }

        [Test]
        public void Measure_PixelsNotMatchingTheSize_Throws()
        {
            var pixels = Enumerable.Repeat(Drawn, Size * Size).ToArray();

            Assert.Throws<ArgumentException>(() => GlyphBounds.Measure(pixels, Size, Size + 1));
        }

        [Test]
        public void Measure_Region_IsSharesOfTheRegionAndIgnoresPixelsOutside()
        {
            // Drawn: columns 3 to 4, rows 2 to 5, inside the region; and the
            // corner pixel (0, 0), outside it.
            var pixels = Image((x, y) => (x >= 3 && x <= 4 && y >= 2 && y <= 5) || (x == 0 && y == 0));
            var region = new RectInt(2, 1, 5, 8);

            var bounds = GlyphBounds.Measure(pixels, Size, Size, region);

            Assert.AreEqual(1f / 5f, bounds.x, Tolerance, "from the region's left");
            Assert.AreEqual(1f / 8f, bounds.y, Tolerance, "from the region's bottom");
            Assert.AreEqual(2f / 5f, bounds.width, Tolerance, "a share of the region's width");
            Assert.AreEqual(4f / 8f, bounds.height, Tolerance, "a share of the region's height");
        }

        [Test]
        public void Measure_RegionCoveringTheImage_IsTheWholeImagesMeasure()
        {
            var pixels = Image((x, y) => x >= 2 && x <= 5 && y >= 1 && y <= 7);

            var inRegion = GlyphBounds.Measure(pixels, Size, Size, new RectInt(0, 0, Size, Size));

            Assert.AreEqual(GlyphBounds.Measure(pixels, Size, Size), inRegion);
        }

        [Test]
        public void Measure_RegionLeavingTheImage_Throws()
        {
            var pixels = Enumerable.Repeat(Drawn, Size * Size).ToArray();

            Assert.Throws<ArgumentException>(() => GlyphBounds.Measure(pixels, Size, Size, new RectInt(5, 5, Size, 2)));
        }

        [Test]
        public void ToFilePixels_ImportAtTheFilesSize_KeepsTheRect()
        {
            var rect = new Rect(19f, 17f, 66f, 66f);

            var region = GlyphBounds.ToFilePixels(rect, 100, 100, 100, 100);

            Assert.AreEqual(new RectInt(19, 17, 66, 66), region);
        }

        [Test]
        public void ToFilePixels_ImportScaledToHalf_IsTheRectInTheFilesPixels()
        {
            var rect = new Rect(10f, 5f, 20f, 30f);

            var region = GlyphBounds.ToFilePixels(rect, 64, 64, 128, 128);

            Assert.AreEqual(new RectInt(20, 10, 40, 60), region);
        }

        [Test]
        public void ToFilePixels_EdgeBetweenFilePixels_Throws()
        {
            // A 100 file imported at 64: the edge at 1 lies at 1.5625 file pixels.
            var rect = new Rect(1f, 0f, 10f, 10f);

            Assert.Throws<ArgumentException>(() => GlyphBounds.ToFilePixels(rect, 64, 64, 100, 100));
        }

        [Test]
        public void ToFilePixels_RectLeavingTheFile_Throws()
        {
            var rect = new Rect(90f, 0f, 20f, 10f);

            Assert.Throws<ArgumentException>(() => GlyphBounds.ToFilePixels(rect, 100, 100, 100, 100));
        }

        [Test]
        public void Of_HomeIcon_IsItsDrawnShape()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(HomePath);
            Assert.IsNotNull(sprite, HomePath);

            var bounds = GlyphBounds.Of(sprite);

            AssertBounds(HomeShape, HomeFileSize, bounds);
        }

        [Test]
        public void Of_RestartGlyph_IsItsDrawnShape()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RestartPath);
            Assert.IsNotNull(sprite, RestartPath);

            var bounds = GlyphBounds.Of(sprite);

            AssertBounds(RestartShape, RestartFileSize, bounds);
        }

        [Test]
        public void Of_HomeIconWithTheUiAtlasPacked_IsItsDrawnShapeAndLeavesEveryFileAsItWas()
        {
            var watched = new[] { UiAtlasPath, UiAtlasPath + MetaExtension, HomePath + MetaExtension };
            var before = watched.Select(File.ReadAllBytes).ToList();
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAtlasPath);
            Assert.IsNotNull(atlas, UiAtlasPath);
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget, false);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(HomePath);

            var bounds = GlyphBounds.Of(sprite);

            AssertBounds(HomeShape, HomeFileSize, bounds);
            for (var i = 0; i < watched.Length; i++)
            {
                CollectionAssert.AreEqual(before[i], File.ReadAllBytes(watched[i]), $"{watched[i]} is left as it was");
            }
        }

        [Test]
        public void Measure_HomeFileInsideItsOldSlice_IsTheSameDrawnShape()
        {
            // The unused slice "home_0" in home.png.meta: were the sprite that
            // slice, the glyph must still be the same 64 x 63 drawing.
            var slice = new RectInt(19, 17, 66, 66);
            var (pixels, width, height) = ReadFile(HomePath);

            var bounds = GlyphBounds.Measure(pixels, width, height, slice);

            Assert.AreEqual(HomeShape.xMin - slice.xMin, bounds.x * slice.width, PixelTolerance, "the shape's left, in pixels");
            Assert.AreEqual(HomeShape.yMin - slice.yMin, bounds.y * slice.height, PixelTolerance, "the shape's bottom, in pixels");
            Assert.AreEqual(HomeShape.width, bounds.width * slice.width, PixelTolerance, "64 wide, as in the whole file");
            Assert.AreEqual(HomeShape.height, bounds.height * slice.height, PixelTolerance, "63 high, as in the whole file");
        }

        [Test]
        public void Fraction_WideSpriteShapeTallerThanItsShare_IsTheShapesLargerSideOverTheSpritesInPixels()
        {
            // A 20 x 10 sprite; the shape is columns 8 to 11 and every row:
            // 4 x 10 pixels, a fifth of the width and all of the height. Its
            // larger side, 10 pixels, over the sprite's, 20, is a half; the
            // larger share alone would say 1.
            var pixels = ImageOf(WideWidth, WideHeight, (x, y) => x >= 8 && x <= 11);
            var bounds = GlyphBounds.Measure(pixels, WideWidth, WideHeight);
            var spriteSize = new Vector2(WideWidth, WideHeight);

            var fraction = GlyphBounds.Fraction(bounds, spriteSize);

            Assert.AreEqual(0.5f, fraction, Tolerance);
        }

        [Test]
        public void BoxFor_WideSprite_ShowsTheShapeAtTheSizeAsked()
        {
            // The shape is columns 0 to 9 and rows 2 to 7 of a 20 x 10 sprite:
            // 10 wide, 6 high, so a half of the sprite's larger side.
            var pixels = ImageOf(WideWidth, WideHeight, (x, y) => x <= 9 && y >= 2 && y <= 7);
            var bounds = GlyphBounds.Measure(pixels, WideWidth, WideHeight);
            var spriteSize = new Vector2(WideWidth, WideHeight);
            const float shapeSize = 30f;

            var box = GlyphBounds.BoxFor(bounds, spriteSize, shapeSize);

            var drawn = box * Mathf.Max(bounds.width * spriteSize.x, bounds.height * spriteSize.y) / Mathf.Max(spriteSize.x, spriteSize.y);
            Assert.AreEqual(shapeSize, drawn, Tolerance, "the shape is the size asked at its larger side");
            Assert.AreEqual(60f, box, Tolerance);
        }

        [Test]
        public void Fraction_SpriteCoveringPartOfItsFile_IsMeasuredAgainstTheSpriteNotTheFile()
        {
            // The sprite is the region 2..6 x 1..8 (5 x 8) of a 10 x 10 file;
            // its shape is 2 x 4 inside it, and a stray pixel lies outside.
            var pixels = Image((x, y) => (x >= 3 && x <= 4 && y >= 2 && y <= 5) || (x == 0 && y == 0));
            var region = new RectInt(2, 1, 5, 8);
            var bounds = GlyphBounds.Measure(pixels, Size, Size, region);
            var spriteSize = new Vector2(region.width, region.height);

            var fraction = GlyphBounds.Fraction(bounds, spriteSize);
            var box = GlyphBounds.BoxFor(bounds, spriteSize, 4f);

            Assert.AreEqual(4f / 8f, fraction, Tolerance, "the shape's 4 over the sprite's 8, not the file's 10");
            Assert.AreEqual(8f, box, Tolerance);
        }

        [Test]
        public void Fraction_NoSize_Throws()
        {
            Assert.Throws<ArgumentException>(() => GlyphBounds.Fraction(new Rect(0f, 0f, 0.5f, 0.5f), Vector2.zero));
        }

        [Test]
        public void Fraction_KenneyCross_IsItsDrawnSixtyFourOfAHundred()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrossPath);
            Assert.IsNotNull(sprite, CrossPath);

            var fraction = GlyphBounds.Fraction(sprite);

            Assert.AreEqual(CrossFraction, fraction, PixelTolerance);
        }

        [Test]
        public void Fraction_KenneyCrossWithTheUiAtlasPacked_IsStillSixtyFourOfAHundred()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAtlasPath);
            Assert.IsNotNull(atlas, UiAtlasPath);
            var watched = new[] { UiAtlasPath, UiAtlasPath + MetaExtension, CrossPath + MetaExtension };
            var before = watched.Select(File.ReadAllBytes).ToList();
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget, false);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrossPath);

            var fraction = GlyphBounds.Fraction(sprite);

            Assert.AreEqual(CrossFraction, fraction, PixelTolerance, "the cross in its file, not in the atlas page");
            for (var i = 0; i < watched.Length; i++)
            {
                CollectionAssert.AreEqual(before[i], File.ReadAllBytes(watched[i]), $"{watched[i]} is left as it was");
            }
        }

        [Test]
        public void Fit_OffCentreShape_DrawsItAtTheHeightCentredOnThePoint()
        {
            var bounds = new Rect(0.2f, 0.1f, 0.4f, 0.7f);
            const float aspect = 1f;
            const float shapeHeight = 65f;
            var centre = new Vector2(0f, 4.5f);

            var (size, rectCentre) = GlyphBounds.Fit(bounds, aspect, shapeHeight, centre);

            var drawnHeight = bounds.height * size.y;
            var drawnCentre = rectCentre + new Vector2((bounds.center.x - 0.5f) * size.x, (bounds.center.y - 0.5f) * size.y);
            Assert.AreEqual(shapeHeight, drawnHeight, Tolerance, "the shape is the height asked");
            Assert.AreEqual(aspect, size.x / size.y, Tolerance, "the rect keeps the sprite's aspect");
            Assert.AreEqual(centre.x, drawnCentre.x, Tolerance, "the shape is centred across");
            Assert.AreEqual(centre.y, drawnCentre.y, Tolerance, "and up and down");
        }

        [Test]
        public void Fit_NoHeight_Throws()
        {
            Assert.Throws<ArgumentException>(() => GlyphBounds.Fit(new Rect(0f, 0f, 1f, 0f), 1f, 65f, Vector2.zero));
        }

        /// <summary>Asserts <paramref name="bounds"/> are <paramref name="shape"/>'s pixels as shares of a square file of <paramref name="fileSize"/>.</summary>
        private static void AssertBounds(RectInt shape, int fileSize, Rect bounds)
        {
            Assert.AreEqual(shape.xMin, bounds.x * fileSize, PixelTolerance, "the shape's left, in pixels");
            Assert.AreEqual(shape.yMin, bounds.y * fileSize, PixelTolerance, "the shape's bottom, in pixels");
            Assert.AreEqual(shape.width, bounds.width * fileSize, PixelTolerance, "the shape's width, in pixels");
            Assert.AreEqual(shape.height, bounds.height * fileSize, PixelTolerance, "the shape's height, in pixels");
        }

        /// <summary>The image file's own pixels, rows bottom first, as Unity decodes it.</summary>
        private static (Color32[] Pixels, int Width, int Height) ReadFile(string path)
        {
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(image.LoadImage(File.ReadAllBytes(path)), path);
                return (image.GetPixels32(), image.width, image.height);
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }

        private static Color32[] Image(Func<int, int, bool> isDrawn) => ImageOf(Size, Size, isDrawn);

        /// <summary>A <paramref name="width"/> x <paramref name="height"/> image, rows bottom first, drawn where <paramref name="isDrawn"/> says.</summary>
        private static Color32[] ImageOf(int width, int height, Func<int, int, bool> isDrawn)
        {
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    pixels[y * width + x] = isDrawn(x, y) ? Drawn : Clear;
                }
            }

            return pixels;
        }
    }
}
