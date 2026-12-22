using System.Linq;
using GateRush.Editor;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="DevRetiredFiles"/> (Module 50): a listed file that
    /// another asset still refers to refuses the run, naming both; a listed
    /// file already gone is skipped; a path outside Assets and a folder are
    /// refused; an unreferenced file is deleted; and every path of the real
    /// list is a file path under Assets, outside the board's art, and none
    /// of the fonts still used: the logo's Fredoka, the interface's Titan
    /// One and its Nunito fallback.
    /// </summary>
    /// <remarks>
    /// The check runs over temporary assets in a folder of their own, which
    /// each test removes. Nothing is deleted by these tests but those
    /// assets: they call the check, never the menu command.
    /// </remarks>
    public class DevRetiredFilesTests
    {
        private const string Parent = "Assets";
        private const string FolderName = "DevRetiredFilesTests_Temp";
        private const string Folder = Parent + "/" + FolderName;
        private const string TexturePath = Folder + "/retired.asset";
        private const string MaterialPath = Folder + "/user.mat";
        private const string GonePath = Folder + "/gone.png";
        private const int TextureSide = 4;

        // The board's own generated art and the level data, which the list
        // may never touch.
        private static readonly string[] BoardFolders = { "Assets/Art/Generated/", "Assets/Resources/Levels/" };

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.CreateFolder(Parent, FolderName);
            AssetDatabase.CreateAsset(new Texture2D(TextureSide, TextureSide), TexturePath);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void Check_FileAnotherAssetRefersTo_RefusesNamingBoth()
        {
            var material = new Material(Shader.Find("Sprites/Default"))
            {
                mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath)
            };
            AssetDatabase.CreateAsset(material, MaterialPath);
            AssetDatabase.SaveAssets();

            var check = DevRetiredFiles.Check(new[] { TexturePath });

            Assert.That(check.Refusals, Has.Some.Contains(MaterialPath).And.Contains(TexturePath));
        }

        [Test]
        public void Check_ReferringAssetIsListedToo_IsNoRefusal()
        {
            var material = new Material(Shader.Find("Sprites/Default"))
            {
                mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath)
            };
            AssetDatabase.CreateAsset(material, MaterialPath);
            AssetDatabase.SaveAssets();

            var check = DevRetiredFiles.Check(new[] { TexturePath, MaterialPath });

            Assert.IsEmpty(check.Refusals);
            CollectionAssert.AreEquivalent(new[] { TexturePath, MaterialPath }, check.Present);
        }

        [Test]
        public void Check_UnreferencedFile_IsToBeDeleted()
        {
            var check = DevRetiredFiles.Check(new[] { TexturePath });

            Assert.IsEmpty(check.Refusals);
            CollectionAssert.AreEqual(new[] { TexturePath }, check.Present);
        }

        [Test]
        public void Check_FileAlreadyGone_IsSkipped()
        {
            var check = DevRetiredFiles.Check(new[] { GonePath, TexturePath });

            Assert.IsEmpty(check.Refusals);
            CollectionAssert.AreEqual(new[] { GonePath }, check.Missing);
            CollectionAssert.AreEqual(new[] { TexturePath }, check.Present);
        }

        [TestCase("Packages/com.unity.ugui/package.json")]
        [TestCase("ProjectSettings/ProjectSettings.asset")]
        [TestCase("Assets/../ProjectSettings/ProjectSettings.asset")]
        public void Check_PathOutsideAssets_IsRefused(string path)
        {
            var check = DevRetiredFiles.Check(new[] { path, TexturePath });

            Assert.That(check.Refusals, Has.Some.Contains(path));
        }

        [Test]
        public void Check_Folder_IsRefused()
        {
            var check = DevRetiredFiles.Check(new[] { Folder });

            Assert.That(check.Refusals, Has.Some.Contains(Folder).And.Contains("folder"));
        }

        [Test]
        public void Paths_Every_IsAFileUnderAssetsOutsideTheBoardsArt()
        {
            var paths = DevRetiredFiles.Paths;

            Assert.That(paths, Is.Not.Empty);
            Assert.That(paths, Is.Unique);
            foreach (var path in paths)
            {
                Assert.That(path, Does.StartWith("Assets/"), path);
                Assert.IsFalse(AssetDatabase.IsValidFolder(path), $"{path} is a file");
                Assert.IsFalse(BoardFolders.Any(path.StartsWith), $"{path} is not the board's");
            }
        }

        [Test]
        public void Paths_FontsStillUsed_AreNotListed()
        {
            var kept = new[]
            {
                LogoFont.SourceFontPath, LogoFont.AssetPath, InterfaceFont.SourceFontPath, InterfaceFont.AssetPath,
                InterfaceFont.FallbackAssetPath, InterfaceFont.FallbackFontPath, InterfaceFont.LicencePath,
            };

            var listed = DevRetiredFiles.Paths;

            foreach (var path in kept)
            {
                CollectionAssert.DoesNotContain(listed, path, $"{path} is still used");
            }
        }
    }
}
