using System.IO;
using System.Linq;
using GateRush.Runtime;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Module 50: building the art or the prefabs a second time changes
    /// nothing. Each test builds into a temporary folder of its own under
    /// Assets, which <see cref="DeleteFolder"/> removes after it, whether it
    /// passed or failed, so no file is left behind.
    /// </summary>
    /// <remarks>
    /// Both are compared byte for byte, with the second build reporting
    /// nothing written: the art through its report, the prefabs through the
    /// list <see cref="UiPrefabBuilder.Build"/> returns, which names each
    /// prefab it saved and why.
    /// </remarks>
    public class BuildTwiceTests
    {
        private const string ArtFolder = "Assets/BuildTwiceArtTest";
        private const string PrefabFolder = "Assets/BuildTwicePrefabTest";
        private const string SkiesName = "Skies";
        private const string ShapesName = "Shapes";
        private const string PrefabFilter = "t:Prefab";

        private string folder;
        private ThemeConfig config;

        [TearDown]
        public void DeleteFolder()
        {
            if (folder != null && AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.DeleteAsset(folder);
            }

            if (config != null)
            {
                Object.DestroyImmediate(config);
            }

            Assert.IsFalse(folder != null && AssetDatabase.IsValidFolder(folder), $"{folder} is removed");
            folder = null;
        }

        [Test]
        public void BuildUiArt_Twice_WritesTheSameBytesAndNothingTheSecondTime()
        {
            folder = CreateFolder(ArtFolder);
            config = TestThemes.CreateDefaults();
            var folders = new UiArtCommand.ArtFolders(folder, $"{folder}/{SkiesName}", $"{folder}/{ShapesName}");
            var paths = UiArtCommand.Paths(folders).All;
            UiArtCommand.Build(config, folders);
            var first = paths.ToDictionary(path => path, File.ReadAllBytes);

            var report = UiArtCommand.Build(config, folders);

            Assert.AreEqual(0, report.Written, "no file written again");
            Assert.AreEqual(0, report.Reimported, "no import setting changed");
            Assert.IsFalse(report.IsConfigChanged, "the config already held the sprites");
            foreach (var path in paths)
            {
                CollectionAssert.AreEqual(first[path], File.ReadAllBytes(path), path);
            }
        }

        [Test]
        public void BuildUiPrefabs_Twice_SavesNoPrefabTheSecondTime()
        {
            folder = CreateFolder(PrefabFolder);
            var firstSaved = UiPrefabBuilder.Build(folder);
            var paths = AssetDatabase.FindAssets(PrefabFilter, new[] { folder }).Select(guid => AssetDatabase.GUIDToAssetPath(guid)).ToArray();
            var first = paths.ToDictionary(path => path, File.ReadAllBytes);

            var secondSaved = UiPrefabBuilder.Build(folder);

            Assert.AreEqual(paths.Length, firstSaved.Count, "the first build saves every prefab, as each is new");
            Assert.IsEmpty(
                secondSaved.Select(prefab => $"{prefab.Path} ({prefab.Reason})"),
                "the second build saves no prefab");
            foreach (var path in paths)
            {
                CollectionAssert.AreEqual(first[path], File.ReadAllBytes(path), $"{path} is left as it was");
            }
        }

        private static string CreateFolder(string wanted)
        {
            var path = AssetDatabase.GenerateUniqueAssetPath(wanted);
            var slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
            return path;
        }
    }
}
