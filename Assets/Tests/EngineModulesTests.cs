using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Capture.Editor;
using NUnit.Framework;
using UnityEditor;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="EngineModules"/> (Module 53): a module is out when
    /// its own package or one of a module it depends on is missing; and every
    /// engine class the game's code makes is in a module the web build may
    /// hold, with the packages the project has.
    /// </summary>
    /// <remarks>
    /// Being in a scene, a prefab or link.xml is not what decides. The
    /// linker keeps a class that code names, but never one of a module that
    /// is out. So the last test asks for the package, and names the class.
    /// </remarks>
    public class EngineModulesTests
    {
        private const string LockPath = "Packages/packages-lock.json";
        private const string ListName = "modules.asset";
        private const string TilemapPackage = EngineModules.PackagePrefix + "tilemap";

        // Fewer would mean the list or the code was not read: the board, the
        // sounds, the interface and the texts alone need more.
        private const int FewestClasses = 10;
        private const int FewestModules = 40;

        private const string List =
            "PlatformModuleSetup:\r\n"
            + "  modules:\r\n"
            + "  - name: Core\r\n    dependencies: []\r\n    strippable: 1\r\n    controlledByBuiltinPackage: 0\r\n"
            + "  - name: Tilemap\r\n    dependencies:\r\n      - Core\r\n    strippable: 1\r\n    controlledByBuiltinPackage: 1\r\n"
            + "  - name: Mask\r\n    dependencies:\r\n      - Core\r\n      - Tilemap\r\n    strippable: 1\r\n    controlledByBuiltinPackage: 0\r\n"
            + "  - name: Far\r\n    dependencies:\r\n      - Mask\r\n    strippable: 1\r\n    controlledByBuiltinPackage: 0\r\n";

        [TestCase("Core", null)]
        [TestCase("Tilemap", TilemapPackage)]
        [TestCase("Mask", TilemapPackage)]
        [TestCase("Far", TilemapPackage)]
        public void MissingPackage_WithoutThePackage_IsNamedForEveryModuleThatDependsOnIt(string module, string expected)
        {
            Assert.AreEqual(expected, EngineModules.Parse(List).MissingPackage(module, new HashSet<string>()));
        }

        [Test]
        public void MissingPackage_WithThePackage_IsNone()
        {
            Assert.IsNull(EngineModules.Parse(List).MissingPackage("Far", new HashSet<string> { TilemapPackage }));
        }

        [Test]
        public void MissingPackage_AModuleTheListLacks_Throws()
        {
            Assert.Throws<ArgumentException>(() => EngineModules.Parse(List).MissingPackage("Nowhere", new HashSet<string>()));
        }

        [Test]
        public void PackagesIn_ALockFile_AreItsEntriesNotTheNamesOthersDependOn()
        {
            const string text = "{ \"com.unity.modules.ui\": { \"version\": \"1.0.0\", \"dependencies\": { \"com.unity.modules.xr\": \"1.0.0\" } } }";

            CollectionAssert.AreEqual(new[] { "com.unity.modules.ui" }, EngineModules.PackagesIn(text));
        }

        [Test]
        public void MissingPackage_EveryEngineClassTheGamesCodeMakes_IsNone()
        {
            var modules = WebModules();
            var packages = EngineModules.PackagesIn(File.ReadAllText(LockPath));
            var made = CodeMadeClasses.OfTheGame();

            var lost = made.Types
                .Select(type => (Type: type, Package: modules.MissingPackage(CodeMadeClasses.ModuleOf(type), packages)))
                .Where(found => found.Package != null)
                .Select(found => $"{found.Type.FullName}, made by {made.MakerOf(found.Type)}, needs {found.Package} in Packages/manifest.json")
                .ToList();

            Assert.GreaterOrEqual(made.Types.Count, FewestClasses, "the engine classes found in the code");
            Assert.IsEmpty(lost, "engine classes the web build would leave out, which only the browser shows");
        }

        private static EngineModules WebModules()
        {
            var folder = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.WebGL, BuildOptions.None);
            var path = Path.Combine(folder, ListName);
            Assert.IsTrue(File.Exists(path), $"Unity's Web build support, which holds {ListName}, is installed");

            var modules = EngineModules.Parse(File.ReadAllText(path));
            Assert.GreaterOrEqual(modules.Count, FewestModules, $"the modules read from {ListName}");
            return modules;
        }
    }
}
