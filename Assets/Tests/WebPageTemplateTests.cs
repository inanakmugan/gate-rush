using System.IO;
using System.Linq;
using GateRush.Capture.Editor;
using GateRush.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's web page (D87) as far as it goes without a browser:
    /// the template is whole, the setting names it, the page and the game agree
    /// on the signal between them, a build asks about another page first, and
    /// the name field reads a phone's keyboard the way the page relies on.
    /// </summary>
    public class WebPageTemplateTests
    {
        private const string StylePath = WebPageTemplate.Folder + "/TemplateData/style.css";
        private const string LogoPath = WebPageTemplate.Folder + "/TemplateData/logo.png";
        private const string PluginPath = "Assets/Plugins/WebGL/WebPage.jslib";
        private const string ProfilePath = "Assets/Prefabs/UI/Profile Overlay.prefab";
        private const string Signal = "window.gateRushGameShown";
        private const string OtherTemplate = "APPLICATION:Default";

        [TestCase(WebPageTemplate.PagePath)]
        [TestCase(StylePath)]
        [TestCase(LogoPath)]
        public void Template_File_Exists(string path)
        {
            Assert.IsTrue(File.Exists(path), path);
        }

        [Test]
        public void Setting_NamesTheTemplatesFolder()
        {
            Assert.AreEqual("PROJECT:" + Path.GetFileName(WebPageTemplate.Folder), WebPageTemplate.Setting);
        }

        [TestCase("LOADER_FILENAME")]
        [TestCase("DATA_FILENAME")]
        [TestCase("FRAMEWORK_FILENAME")]
        [TestCase("CODE_FILENAME")]
        [TestCase("SYMBOLS_FILENAME")]
        [TestCase("PRODUCT_NAME")]
        [TestCase("JSON.stringify(COMPANY_NAME)")]
        [TestCase("JSON.stringify(PRODUCT_NAME)")]
        [TestCase("JSON.stringify(PRODUCT_VERSION)")]
        public void Page_UnityVariable_IsFilledIn(string variable)
        {
            var page = File.ReadAllText(WebPageTemplate.PagePath);

            StringAssert.Contains("{{{ " + variable + " }}}", page);
        }

        [Test]
        public void Page_Conditions_AreEachClosed()
        {
            var lines = File.ReadAllLines(WebPageTemplate.PagePath).Select(line => line.Trim()).ToList();

            var opened = lines.Count(line => line.StartsWith("#if "));
            var closed = lines.Count(line => line == "#endif");

            Assert.That(opened, Is.GreaterThan(0));
            Assert.AreEqual(opened, closed);
        }

        [Test]
        public void Page_Signal_IsTheOneTheGameCalls()
        {
            var page = File.ReadAllText(WebPageTemplate.PagePath);
            var plugin = File.ReadAllText(PluginPath);

            StringAssert.Contains(Signal + " = ", page);
            StringAssert.Contains(Signal + "()", plugin);
        }

        [Test]
        public void IsChosen_AnotherTemplate_IsFalse()
        {
            Assert.IsTrue(WebPageTemplate.IsChosen(WebPageTemplate.Setting));
            Assert.IsFalse(WebPageTemplate.IsChosen(OtherTemplate));
        }

        [Test]
        public void QuestionBeforeBuild_OwnTemplateAndWebActive_IsNull()
        {
            Assert.IsNull(WebPageTemplate.QuestionBeforeBuild(WebPageTemplate.Setting, null));
        }

        [Test]
        public void QuestionBeforeBuild_AnotherTemplate_NamesIt()
        {
            StringAssert.Contains(OtherTemplate, WebPageTemplate.QuestionBeforeBuild(OtherTemplate, null));
        }

        [Test]
        public void QuestionBeforeBuild_AnotherPlatform_NamesItAndNoTemplate()
        {
            var question = WebPageTemplate.QuestionBeforeBuild(WebPageTemplate.Setting, "Android");

            StringAssert.Contains("Android", question);
            StringAssert.DoesNotContain(WebPageTemplate.Setting, question);
        }

        [Test]
        public void QuestionBeforeBuild_BothDiffer_NamesBoth()
        {
            var question = WebPageTemplate.QuestionBeforeBuild(OtherTemplate, "Android");

            StringAssert.Contains(OtherTemplate, question);
            StringAssert.Contains("Android", question);
        }

        /// <summary>
        /// With either switch on, TextMeshPro stops watching a browser's
        /// keyboard: Done would no longer end the edit, and Escape would stay
        /// the field's. The properties answer for the platform, so the saved
        /// values are read.
        /// </summary>
        [TestCase("m_HideMobileInput")]
        [TestCase("m_HideSoftKeyboard")]
        public void NameField_KeyboardSwitch_IsOff(string property)
        {
            var profile = AssetDatabase.LoadAssetAtPath<GameObject>(ProfilePath);
            Assert.IsNotNull(profile, ProfilePath);
            var overlay = new SerializedObject(profile.GetComponent<ProfileOverlay>());
            var field = (TMP_InputField)overlay.FindProperty("nameField").objectReferenceValue;

            var isOn = new SerializedObject(field).FindProperty(property).boolValue;

            Assert.IsFalse(isOn);
        }
    }
}
