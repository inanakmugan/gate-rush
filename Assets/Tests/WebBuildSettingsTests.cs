using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using GateRush.Editor;
using GateRush.Serialization;
using GateRush.UI.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers what makes the web build lighter (Module 53, D88, D89) where it
    /// can be read in the project: the settings the command applies, gzip
    /// without Decompression Fallback among them, HDR, post-processing and the
    /// SRP Batcher off, nothing of TextMesh Pro's samples in use, the types
    /// kept from stripping, and the packages the project names.
    /// </summary>
    /// <remarks>
    /// <see cref="Settings_Project_HaveTheirValues"/> fails until
    /// <see cref="WebBuildSettings.CommandName"/> has run, and says so.
    /// </remarks>
    public class WebBuildSettingsTests
    {
        private const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        private const string RendererPath = "Assets/Settings/Renderer2D.asset";
        private const string LinkPath = "Assets/link.xml";
        private const string ManifestPath = "Packages/manifest.json";
        private const string ScriptsFolder = "Assets/Scripts";
        private const string SerializationFolder = ScriptsFolder + "/Serialization/";
        private const string PostProcessingOn = "m_RenderPostProcessing: 1";
        private const string PostProcessingOff = "m_RenderPostProcessing: 0";
        private const string SpriteTag = "<sprite";
        private const string KeepAll = "all";

        [Test]
        public void Settings_Project_HaveTheirValues()
        {
            var wrong = WebBuildSettings.Settings()
                .Select(setting => (setting.Name, setting.Wanted, Now: setting.Read()))
                .Where(setting => setting.Now != setting.Wanted)
                .Select(setting => $"{setting.Name}: is {setting.Now}, should be {setting.Wanted}")
                .ToList();

            Assert.IsEmpty(wrong, $"settings of the web build; run {WebBuildSettings.CommandName}");
        }

        [Test]
        public void Settings_Compression_IsGzipWithoutFallback()
        {
            var wanted = WebBuildSettings.Settings().Select(setting => (setting.Name, setting.Wanted)).ToList();

            CollectionAssert.Contains(wanted, ("Web compression format", WebGLCompressionFormat.Gzip.ToString()));
            CollectionAssert.Contains(wanted, ("Decompression Fallback", false.ToString()));
        }

        [Test]
        public void PackablesIn_NoSuchFile_AreNone()
        {
            Assert.IsEmpty(WebBuildSettings.PackablesIn("Assets/NoSuchAtlas.spriteatlasv2"));
        }

        [Test]
        public void Pipeline_Project_HasNoHdr()
        {
            var pipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PipelinePath));

            Assert.IsFalse(pipeline.FindProperty("m_SupportsHDR").boolValue);
        }

        [Test]
        public void Pipeline_Project_HasTheSrpBatcherOff()
        {
            var pipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PipelinePath));

            Assert.IsFalse(
                pipeline.FindProperty("m_UseSRPBatcher").boolValue,
                "with it on, every sprite of the board is a draw call of its own: 832 instead of 44 on level 29, "
                + "and a draw call costs more in a browser than in the Editor (Module 53)");
        }

        [Test]
        public void Pipelines_QualityLevelsAndDefault_AreTheOneThatWasChecked()
        {
            var inUse = Enumerable.Range(0, QualitySettings.count)
                .Select(QualitySettings.GetRenderPipelineAssetAt)
                .Append(GraphicsSettings.defaultRenderPipeline)
                .Where(pipeline => pipeline != null)
                .Select(AssetDatabase.GetAssetPath)
                .ToList();

            Assert.That(inUse, Is.Not.Empty);
            Assert.That(inUse, Has.All.EqualTo(PipelinePath), "another pipeline asset brings its own HDR and SRP Batcher switches");
        }

        [Test]
        public void Renderer_Project_HasNoPostProcessData()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(RendererPath));

            Assert.IsNull(renderer.FindProperty("m_PostProcessData").objectReferenceValue, "its textures would ship");
        }

        [Test]
        public void Cameras_EveryBuiltScene_RenderWithoutPostProcessing()
        {
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => File.ReadAllText(scene.path)).ToList();

            Assert.That(scenes, Is.Not.Empty);
            Assert.IsTrue(scenes.Any(text => text.Contains(PostProcessingOff)), "the scenes' cameras were read");
            Assert.IsFalse(scenes.Any(text => text.Contains(PostProcessingOn)), "the renderer has no data for it");
        }

        [Test]
        public void TextMeshPro_Defaults_AreTheGamesFontAndNoSprites()
        {
            var font = AssetDatabase.GetAssetPath(TMP_Settings.defaultFontAsset);

            Assert.AreEqual(InterfaceFont.AssetPath, font, "what a new text in the Editor starts with");
            CollectionAssert.DoesNotContain(DevRetiredFiles.Paths, font);
            Assert.IsNull(TMP_Settings.defaultSpriteAsset);
        }

        [Test]
        public void TextMeshPro_SettingsVersion_IsThePackagesSoItDoesNotOfferItsResources()
        {
            var current = typeof(TMP_Settings).GetField("s_CurrentAssetVersion", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(current, "TextMesh Pro's current version");

            var version = new SerializedObject(TMP_Settings.instance).FindProperty("assetVersion").stringValue;

            Assert.AreEqual(current.GetValue(null), version, "another version opens its import window");
        }

        [Test]
        public void Texts_Project_UseNoSpriteTag()
        {
            var files = Directory.GetFiles("Assets/Prefabs", "*.prefab", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles("Assets/Config", "*.asset", SearchOption.AllDirectories))
                .Concat(Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories))
                .ToList();

            var users = files.Where(file => File.ReadAllText(file).Contains(SpriteTag)).ToList();

            Assert.That(files, Is.Not.Empty);
            Assert.IsEmpty(users, "the game ships no sprite asset for texts");
        }

        [Test]
        public void Link_EveryKeptType_Exists()
        {
            var assemblies = XDocument.Load(LinkPath).Root.Elements("assembly").ToList();

            Assert.That(assemblies, Is.Not.Empty);
            foreach (var element in assemblies)
            {
                var assembly = Assembly.Load(NameOf(element));
                foreach (var type in element.Elements("type"))
                {
                    // The linker writes a nested type with a slash, .NET with a plus.
                    Assert.IsNotNull(assembly.GetType(NameOf(type).Replace('/', '+')), NameOf(type));
                }
            }
        }

        [Test]
        public void Link_TheAssemblyOfTheDtos_IsKeptWhole()
        {
            var name = typeof(LevelSerializer).Assembly.GetName().Name;

            var kept = XDocument.Load(LinkPath).Root.Elements("assembly").Single(element => NameOf(element) == name);

            Assert.AreEqual(KeepAll, (string)kept.Attribute("preserve"));
        }

        [Test]
        public void JsonUtility_IsUsedOnlyWhereLinkXmlKeepsTheTypes()
        {
            var users = Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories)
                .Select(file => file.Replace('\\', '/'))
                .Where(file => File.ReadAllText(file).Contains("JsonUtility."))
                .ToList();

            Assert.That(users, Is.Not.Empty);
            Assert.That(users, Has.All.StartsWith(SerializationFolder), "a type it fills elsewhere could lose its fields in the web build");
        }

        // What the game, the Editor work or a kept package needs.
        [TestCase("com.unity.2d.sprite")]
        [TestCase("com.unity.ide.rider")]
        [TestCase("com.unity.inputsystem")]
        [TestCase("com.unity.recorder")]
        [TestCase("com.unity.render-pipelines.universal")]
        [TestCase("com.unity.test-framework")]
        [TestCase("com.unity.timeline")]
        [TestCase("com.unity.ugui")]
        [TestCase("com.unity.modules.audio")]
        [TestCase("com.unity.modules.imageconversion")]
        [TestCase("com.unity.modules.jsonserialize")]
        [TestCase("com.unity.modules.particlesystem")]
        [TestCase("com.unity.modules.physics")]
        [TestCase("com.unity.modules.physics2d")]
        // The board uses no tilemap, but SpriteMask's module depends on this
        // one: without it the web build has no SpriteMask to clip blocks with.
        [TestCase("com.unity.modules.tilemap")]
        public void Manifest_PackageInUse_IsNamed(string package)
        {
            Assert.IsTrue(Names(package), package);
        }

        [TestCase("com.unity.2d.animation")]
        [TestCase("com.unity.2d.tilemap")]
        [TestCase("com.unity.collab-proxy")]
        [TestCase("com.unity.ide.visualstudio")]
        [TestCase("com.unity.multiplayer.center")]
        [TestCase("com.unity.visualscripting")]
        [TestCase("com.unity.modules.unityanalytics")]
        [TestCase("com.unity.modules.unitywebrequest")]
        [TestCase("com.unity.modules.video")]
        [TestCase("com.unity.modules.xr")]
        public void Manifest_PackageNothingUses_IsNotNamed(string package)
        {
            Assert.IsFalse(Names(package), package);
        }

        private static bool Names(string package) =>
            File.ReadAllText(ManifestPath).IndexOf($"\"{package}\"", StringComparison.Ordinal) >= 0;

        private static string NameOf(XElement element) => (string)element.Attribute("fullname");
    }
}
