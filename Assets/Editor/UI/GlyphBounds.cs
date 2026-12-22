using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// Where a glyph's drawn shape lies in its sprite, and the rect that
    /// draws that shape at a chosen height centred on a point (Module 50):
    /// how the level HUD sizes its home and round arrow glyphs on their
    /// faces, the X its cross and Settings its glyphs on their tiles,
    /// whatever margin each file leaves round its shape.
    /// </summary>
    public static class GlyphBounds
    {
        /// <summary>
        /// The share of a square box, with <paramref name="sprite"/> drawn in
        /// it whole at its own aspect, that its drawn shape fills at the
        /// shape's larger side: the shape's larger side over the sprite's
        /// larger side, both in the sprite's own pixels. Measured as
        /// <see cref="Of"/> measures, so it throws as that does.
        /// </summary>
        public static float Fraction(Sprite sprite)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            return Fraction(Of(sprite), sprite.rect.size);
        }

        /// <summary>
        /// The share <see cref="Fraction(Sprite)"/> gives, for a shape at
        /// <paramref name="bounds"/> (shares of the sprite's rect, as
        /// <see cref="Of"/> returns them) in a sprite
        /// <paramref name="spriteSize"/> large.
        /// </summary>
        public static float Fraction(Rect bounds, Vector2 spriteSize)
        {
            if (spriteSize.x <= 0f || spriteSize.y <= 0f || bounds.width <= 0f || bounds.height <= 0f)
            {
                throw new ArgumentException($"A shape of {bounds.size} in a sprite of {spriteSize} has no size.");
            }

            var shape = Mathf.Max(bounds.width * spriteSize.x, bounds.height * spriteSize.y);
            return shape / Mathf.Max(spriteSize.x, spriteSize.y);
        }

        /// <summary>
        /// The side of a square box that shows <paramref name="sprite"/>'s
        /// drawn shape <paramref name="shapeSize"/> across at its larger side.
        /// </summary>
        public static float BoxFor(Sprite sprite, float shapeSize) => shapeSize / Fraction(sprite);

        /// <summary>
        /// The box side <see cref="BoxFor(Sprite, float)"/> gives, for a shape
        /// at <paramref name="bounds"/> in a sprite <paramref name="spriteSize"/> large.
        /// </summary>
        public static float BoxFor(Rect bounds, Vector2 spriteSize, float shapeSize) => shapeSize / Fraction(bounds, spriteSize);

        /// <summary>A pixel counts as drawn from this alpha up, from 0 to 255: half covered.</summary>
        public const byte DrawnAlpha = 128;

        /// <summary>
        /// How far a sprite rect scaled to the file's pixels may lie from a
        /// whole pixel and still count as exact: float noise, not a fraction
        /// of a pixel.
        /// </summary>
        private const double WholePixelTolerance = 1e-3;

        /// <summary>
        /// The drawn shape's bounds in the whole of <paramref name="pixels"/>,
        /// as <see cref="Measure(IReadOnlyList{Color32}, int, int, RectInt)"/>
        /// gives them for a region that covers the image.
        /// </summary>
        public static Rect Measure(IReadOnlyList<Color32> pixels, int width, int height) =>
            Measure(pixels, width, height, new RectInt(0, 0, width, height));

        /// <summary>
        /// The drawn shape's bounds inside <paramref name="region"/> of
        /// <paramref name="pixels"/>, rows bottom first as Unity reads them,
        /// as shares of the region from its bottom left: x and y from 0 to 1,
        /// width and height up to 1. Pixels outside the region are not read.
        /// Throws when the pixels do not make the image, the region is empty
        /// or leaves the image, or nothing in the region is drawn.
        /// </summary>
        public static Rect Measure(IReadOnlyList<Color32> pixels, int width, int height, RectInt region)
        {
            if (pixels == null)
            {
                throw new ArgumentNullException(nameof(pixels));
            }

            if (width <= 0 || height <= 0 || pixels.Count != width * height)
            {
                throw new ArgumentException($"{pixels.Count} pixels do not make a {width} x {height} image.", nameof(pixels));
            }

            if (region.width <= 0 || region.height <= 0 || region.xMin < 0 || region.yMin < 0 || region.xMax > width || region.yMax > height)
            {
                throw new ArgumentException($"The region {region} is empty or leaves the {width} x {height} image.", nameof(region));
            }

            var minX = region.xMax;
            var minY = region.yMax;
            var maxX = -1;
            var maxY = -1;
            for (var y = region.yMin; y < region.yMax; y++)
            {
                for (var x = region.xMin; x < region.xMax; x++)
                {
                    if (pixels[y * width + x].a < DrawnAlpha)
                    {
                        continue;
                    }

                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }

            if (maxX < 0)
            {
                throw new ArgumentException($"The region {region} draws nothing.", nameof(pixels));
            }

            return new Rect(
                (float)(minX - region.xMin) / region.width, (float)(minY - region.yMin) / region.height,
                (float)(maxX - minX + 1) / region.width, (float)(maxY - minY + 1) / region.height);
        }

        /// <summary>
        /// A sprite's rect, given in the pixels of its imported texture
        /// (<paramref name="importedWidth"/> by <paramref name="importedHeight"/>,
        /// smaller than the file when the import scales it down), as whole
        /// pixels of the image file. Throws when a scaled edge falls between
        /// two file pixels, so the region cannot be read exactly, or when the
        /// rect leaves the file.
        /// </summary>
        public static RectInt ToFilePixels(Rect spriteRect, int importedWidth, int importedHeight, int fileWidth, int fileHeight)
        {
            if (importedWidth <= 0 || importedHeight <= 0 || fileWidth <= 0 || fileHeight <= 0)
            {
                throw new ArgumentException(
                    $"The imported size {importedWidth} x {importedHeight} and the file size {fileWidth} x {fileHeight} must both be positive.");
            }

            var scaleX = (double)fileWidth / importedWidth;
            var scaleY = (double)fileHeight / importedHeight;
            var xMin = ToWholePixel(spriteRect.xMin * scaleX, spriteRect);
            var yMin = ToWholePixel(spriteRect.yMin * scaleY, spriteRect);
            var xMax = ToWholePixel(spriteRect.xMax * scaleX, spriteRect);
            var yMax = ToWholePixel(spriteRect.yMax * scaleY, spriteRect);
            if (xMin < 0 || yMin < 0 || xMax > fileWidth || yMax > fileHeight || xMax <= xMin || yMax <= yMin)
            {
                throw new ArgumentException($"The sprite rect {spriteRect} is empty or leaves the {fileWidth} x {fileHeight} file.");
            }

            return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        /// <summary>
        /// <paramref name="value"/> as a whole pixel; throws when it lies
        /// between two, naming <paramref name="spriteRect"/>.
        /// </summary>
        private static int ToWholePixel(double value, Rect spriteRect)
        {
            var whole = Math.Round(value);
            if (Math.Abs(value - whole) > WholePixelTolerance)
            {
                throw new ArgumentException(
                    $"The sprite rect {spriteRect} does not fall on whole pixels of the file (an edge at {value:0.###}), so it cannot be measured exactly.");
            }

            return (int)whole;
        }

        /// <summary>
        /// The size and the centre, in the parent's units, of a rect at the
        /// sprite's <paramref name="spriteAspect"/> (width over height) whose
        /// drawn shape, lying at <paramref name="bounds"/> in it, is
        /// <paramref name="shapeHeight"/> high and centred on
        /// <paramref name="centre"/>.
        /// </summary>
        public static (Vector2 Size, Vector2 Centre) Fit(Rect bounds, float spriteAspect, float shapeHeight, Vector2 centre)
        {
            if (bounds.height <= 0f || spriteAspect <= 0f)
            {
                throw new ArgumentException("The shape must have a height and the sprite an aspect.");
            }

            var height = shapeHeight / bounds.height;
            var size = new Vector2(height * spriteAspect, height);
            var shapeCentre = new Vector2((bounds.center.x - 0.5f) * size.x, (bounds.center.y - 0.5f) * size.y);
            return (size, centre - shapeCentre);
        }

        /// <summary>
        /// The drawn shape's bounds in <paramref name="sprite"/>, as shares of
        /// <see cref="Sprite.rect"/>, read from the image file itself. The
        /// rect is in the pixels of the imported texture, the asset's main
        /// texture; it is converted to the file's pixels and only the pixels
        /// inside it are read, so a sprite that covers part of its file is
        /// measured as truly as one that covers all of it.
        /// <see cref="Sprite.texture"/> is not used: for a sprite packed in an
        /// atlas it is the atlas page. Throws, naming the file, when the file
        /// cannot be read, the rect does not fall on whole file pixels, or
        /// nothing inside it is drawn.
        /// </summary>
        public static Rect Of(Sprite sprite)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            var path = AssetDatabase.GetAssetPath(sprite);
            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (imported == null)
            {
                throw new InvalidOperationException($"{path} has no imported texture for its sprite {sprite.name}. Nothing was written.");
            }

            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!image.LoadImage(File.ReadAllBytes(path)))
                {
                    throw new InvalidOperationException($"{path} could not be read as an image. Nothing was written.");
                }

                try
                {
                    var region = ToFilePixels(sprite.rect, imported.width, imported.height, image.width, image.height);
                    return Measure(image.GetPixels32(), image.width, image.height, region);
                }
                catch (ArgumentException exception)
                {
                    throw new InvalidOperationException($"{path}'s sprite {sprite.name}: {exception.Message} Nothing was written.", exception);
                }
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }
    }
}
