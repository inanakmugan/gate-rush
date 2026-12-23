using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Editor;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Sprites;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 53's <see cref="ArtAtlases"/>: every generated sprite is
    /// in the board atlas or on the list of those left out, every picture is
    /// in exactly one atlas, nothing drawn as a ramp is in the compressed one,
    /// and, in the project, the board and the pictures each fit one page and
    /// keep their size and border.
    /// </summary>
    /// <remarks>
    /// The tests of the packed atlases fail until
    /// <see cref="WebBuildSettings.CommandName"/> has run, and say so.
    /// </remarks>
    public class ArtAtlasesTests
    {
        private const string PngPattern = "*.png";
        private const string RunCommand = "run " + WebBuildSettings.CommandName;

        [Test]
        public void Board_EveryGeneratedSprite_IsPackedOrLeftOutOnPurpose()
        {
            var packed = PlanAt(ArtAtlases.BoardPath).Packables;

            foreach (var sprite in ArtPainter.All)
            {
                var isLeftOut = ArtAtlases.LeftOutOfBoard.Contains(sprite);
                Assert.AreEqual(!isLeftOut, packed.Contains(ArtGenerator.PathOf(sprite)), sprite.ToString());
            }
        }

        [Test]
        public void All_EveryPicture_IsInTheCompressedAtlasAndNoOther()
        {
            var pictures = ArtAtlases.Pictures();

            Assert.That(pictures, Is.Not.Empty);
            foreach (var picture in pictures)
            {
                var atlases = ArtAtlases.All().Where(plan => FilesOf(plan).Contains(picture)).Select(plan => plan.Path);
                CollectionAssert.AreEqual(new[] { ArtAtlases.PicturesPath }, atlases, picture);
            }
        }

        [Test]
        public void All_EveryFile_IsInOneAtlasAtMost()
        {
            var files = ArtAtlases.All().SelectMany(FilesOf).ToList();

            Assert.That(files, Is.Not.Empty);
            Assert.That(files, Is.Unique);
        }

        [Test]
        public void Compressed_OnlyThePictures_Are()
        {
            var compressed = ArtAtlases.All().Where(plan => plan.IsCompressed).ToList();

            CollectionAssert.AreEqual(new[] { ArtAtlases.PicturesPath }, compressed.Select(plan => plan.Path));
            CollectionAssert.AreEquivalent(ArtAtlases.Pictures(), FilesOf(compressed[0]), "no drawn shape and no board sprite");
        }

        [Test]
        public void Interface_DrawnShapesAndLineIcons_AreStillPacked()
        {
            var packed = PlanAt(ArtAtlases.InterfacePath).Packables;

            CollectionAssert.Contains(packed, UiArtCommand.ShapesFolder);
            CollectionAssert.IsSubsetOf(ArtAtlases.LineIcons, packed);
        }

        [Test]
        public void Packables_EveryOne_Exists()
        {
            foreach (var path in ArtAtlases.All().SelectMany(plan => plan.Packables))
            {
                Assert.IsTrue(File.Exists(path) || AssetDatabase.IsValidFolder(path), path);
            }
        }

        [TestCase(ArtAtlases.BoardPath)]
        [TestCase(ArtAtlases.PicturesPath)]
        public void Packed_Atlas_FitsOnePage(string path)
        {
            var sprites = PackedSprites(path);

            var pages = sprites.Select(sprite => SpriteUtility.GetSpriteTexture(sprite, true)).Distinct().ToList();

            Assert.AreEqual(1, pages.Count, $"pages of {path}; one is what lets its sprites be drawn together");
        }

        [TestCase(ArtAtlases.BoardPath)]
        [TestCase(ArtAtlases.PicturesPath)]
        public void Packed_EverySprite_KeepsItsSizeAndBorder(string path)
        {
            foreach (var sprite in PackedSprites(path))
            {
                var file = AssetDatabase.GetAssetPath(sprite);
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                importer.GetSourceTextureWidthAndHeight(out var width, out var height);
                var scale = Mathf.Min(1f, importer.maxTextureSize / (float)Mathf.Max(width, height));

                Assert.AreEqual(width * scale, sprite.rect.width, 1f, $"{file}, width");
                Assert.AreEqual(height * scale, sprite.rect.height, 1f, $"{file}, height");
                Assert.AreEqual(importer.spriteBorder, sprite.border, $"{file}, border");
            }
        }

        private static AtlasPlan PlanAt(string path) => ArtAtlases.All().Single(plan => plan.Path == path);

        // A folder is packed with everything below it.
        private static IReadOnlyList<string> FilesOf(AtlasPlan plan) =>
            plan.Packables.SelectMany(path => AssetDatabase.IsValidFolder(path)
                    ? Directory.GetFiles(path, PngPattern, SearchOption.AllDirectories).Select(file => file.Replace('\\', '/'))
                    : new[] { path })
                .ToList();

        private static IReadOnlyList<Sprite> PackedSprites(string path)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            Assert.IsNotNull(atlas, $"{path} is missing; {RunCommand}");
            var plan = PlanAt(path);
            CollectionAssert.AreEquivalent(plan.Packables, WebBuildSettings.PackablesIn(path), $"{path} packs something else; {RunCommand}");
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget, false);

            var sprites = FilesOf(plan).Select(AssetDatabase.LoadAssetAtPath<Sprite>).ToList();
            Assert.That(sprites, Is.Not.Empty);
            Assert.That(sprites, Has.None.Null);
            return sprites;
        }
    }
}
