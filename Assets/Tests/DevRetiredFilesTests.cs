using System;
using System.Collections.Generic;
using System.IO;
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
    /// refused; an unreferenced file is deleted; a font's folder goes with
    /// its last file, and a folder outside the fonts and TextMesh Pro's
    /// resources does not; and every path of the real
    /// list is a file path under Assets, outside the board's art, none of
    /// the fonts still used — the logo's Fredoka, the interface's Baloo 2
    /// and its Nunito fallback — and with every file of Titan One's folder.
    /// Nothing in the project outside the real list refers to a file on it
    /// (Module 53).
    /// </summary>
    /// <remarks>
    /// The check and the deletion run over temporary assets in folders of
    /// their own, one of them among the fonts, which each test removes.
    /// Nothing is deleted by these tests but those assets: they never call
    /// the menu command or delete the real list.
    /// </remarks>
    public class DevRetiredFilesTests
    {
        private const string Parent = "Assets";
        private const string FolderName = "DevRetiredFilesTests_Temp";
        private const string Folder = Parent + "/" + FolderName;
        private const string TexturePath = Folder + "/retired.asset";
        private const string MaterialPath = Folder + "/user.mat";
        private const string GonePath = Folder + "/gone.png";
        private const string FontsParent = "Assets/ThirdParty/Fonts";
        private const string FontFolder = FontsParent + "/" + FolderName;
        private const string FontFilePath = FontFolder + "/retired.asset";
        private const string OtherFontFilePath = FontFolder + "/other.asset";
        private const string TitanOneFolder = FontsParent + "/TitanOne";
        private const string SettingsFolder = "ProjectSettings";
        private const string MetaExtension = ".meta";
        private const int TextureSide = 4;

        // The board's own generated art and the level data, which the list
        // may never touch.
        private static readonly string[] BoardFolders = { "Assets/Art/Generated/", "Assets/Resources/Levels/" };

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.DeleteAsset(FontFolder);
            AssetDatabase.CreateFolder(Parent, FolderName);
            AssetDatabase.CreateFolder(FontsParent, FolderName);
            AssetDatabase.CreateAsset(new Texture2D(TextureSide, TextureSide), TexturePath);
            AssetDatabase.CreateAsset(new Texture2D(TextureSide, TextureSide), FontFilePath);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.DeleteAsset(FontFolder);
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
        public void Delete_LastFileOfAFontsFolder_DeletesTheFolderTooAndSaysSo()
        {
            var check = DevRetiredFiles.Check(new[] { FontFilePath });

            var outcome = DevRetiredFiles.Delete(check);

            CollectionAssert.AreEqual(new[] { FontFolder }, check.EmptiedFolders, "announced before anything is deleted");
            CollectionAssert.AreEqual(new[] { FontFilePath }, outcome.Files);
            CollectionAssert.AreEqual(new[] { FontFolder }, outcome.Folders);
            Assert.IsEmpty(outcome.Failed);
            Assert.IsFalse(File.Exists(FontFilePath), "the file is gone");
            Assert.IsFalse(Directory.Exists(FontFolder), "and its folder");
            Assert.IsTrue(Directory.Exists(FontsParent), "but not the folder of all the fonts");
        }

        [Test]
        public void Delete_FontsFolderStillHoldsAFile_KeepsTheFolder()
        {
            AssetDatabase.CreateAsset(new Texture2D(TextureSide, TextureSide), OtherFontFilePath);
            var check = DevRetiredFiles.Check(new[] { FontFilePath });

            var outcome = DevRetiredFiles.Delete(check);

            Assert.IsEmpty(check.EmptiedFolders);
            Assert.IsEmpty(outcome.Folders);
            Assert.IsFalse(File.Exists(FontFilePath), "the listed file is gone");
            Assert.IsTrue(File.Exists(OtherFontFilePath), "the other stays, and its folder");
        }

        [Test]
        public void Delete_FileAddedToTheFolderAfterTheCheck_KeepsTheFolder()
        {
            var check = DevRetiredFiles.Check(new[] { FontFilePath });
            AssetDatabase.CreateAsset(new Texture2D(TextureSide, TextureSide), OtherFontFilePath);

            var outcome = DevRetiredFiles.Delete(check);

            Assert.IsEmpty(outcome.Folders);
            Assert.IsTrue(File.Exists(OtherFontFilePath), "nothing unlisted is deleted");
        }

        [Test]
        public void Delete_LastFileOfAFolderOutsideTheFonts_KeepsTheFolder()
        {
            var check = DevRetiredFiles.Check(new[] { TexturePath });

            var outcome = DevRetiredFiles.Delete(check);

            Assert.IsEmpty(check.EmptiedFolders);
            CollectionAssert.AreEqual(new[] { TexturePath }, outcome.Files);
            Assert.IsEmpty(outcome.Folders);
            Assert.IsTrue(Directory.Exists(Folder), "only a folder among the fonts or TextMesh Pro's resources goes with its last file");
        }

        [Test]
        public void Delete_FontsFolderLeftEmptyByAnEarlierRun_DeletesTheFolder()
        {
            AssetDatabase.DeleteAsset(FontFilePath);
            var check = DevRetiredFiles.Check(new[] { FontFilePath });

            var outcome = DevRetiredFiles.Delete(check);

            CollectionAssert.AreEqual(new[] { FontFilePath }, check.Missing);
            CollectionAssert.AreEqual(new[] { FontFolder }, outcome.Folders);
            Assert.IsFalse(Directory.Exists(FontFolder));
        }

        [Test]
        public void Delete_RefusedCheck_ThrowsAndDeletesNothing()
        {
            var check = DevRetiredFiles.Check(new[] { Folder, FontFilePath });

            Assert.Throws<InvalidOperationException>(() => DevRetiredFiles.Delete(check));

            Assert.IsTrue(File.Exists(FontFilePath));
        }

        [Test]
        public void Paths_TitanOnesFolder_EveryFileIsListedSoTheFolderGoesWithThem()
        {
            var listed = DevRetiredFiles.Paths;

            // Once the command has run, the folder is gone and holds nothing.
            var unlisted = Directory.Exists(TitanOneFolder)
                ? Directory.GetFileSystemEntries(TitanOneFolder)
                    .Select(entry => entry.Replace('\\', '/'))
                    .Where(entry => !entry.EndsWith(MetaExtension, StringComparison.Ordinal) && !listed.Contains(entry))
                    .ToList()
                : new List<string>();

            Assert.IsTrue(listed.Any(path => path.StartsWith(TitanOneFolder + "/", StringComparison.Ordinal)), "its files are listed");
            Assert.IsEmpty(unlisted, "files that would keep the folder");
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

        // The command's own check, so a refusal shows here first. Once the
        // files are gone nothing can refer to them, and both tests pass.
        [Test]
        public void Check_TheRealList_RefusesNothing()
        {
            var check = DevRetiredFiles.Check(DevRetiredFiles.Paths);

            Assert.IsEmpty(check.Refusals, "Delete Retired Files would refuse and delete nothing");
        }

        // The command looks at Assets alone. A setting can hold a file too: a
        // shader that is always included, for instance.
        [Test]
        public void Paths_Every_IsInNoProjectSetting()
        {
            var guids = DevRetiredFiles.Paths.Where(File.Exists).ToDictionary(path => path, AssetDatabase.AssetPathToGUID);
            var settings = Directory.GetFiles(SettingsFolder, "*.asset");

            var users = settings
                .Select(setting => (Path: setting, Text: File.ReadAllText(setting)))
                .SelectMany(setting => guids
                    .Where(file => setting.Text.Contains(file.Value))
                    .Select(file => $"{setting.Path} refers to {file.Key}"))
                .ToList();

            Assert.That(settings, Is.Not.Empty);
            Assert.That(guids.Values, Has.None.Empty, "every file still there is imported");
            Assert.IsEmpty(users);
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
