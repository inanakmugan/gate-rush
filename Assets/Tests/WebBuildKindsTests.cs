using System;
using GateRush.Capture.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 53's <see cref="WebBuildKinds"/> without building: the
    /// quick build touches no setting, the smallest one runs with its own and
    /// puts the earlier value back, also when the build throws, and nothing is
    /// built when the setting is not taken.
    /// </summary>
    public class WebBuildKindsTests
    {
        private const string Before = "BuildTimes";
        private const string Built = "built";

        private string value;
        private string valueWhileBuilding;

        [SetUp]
        public void SetUp()
        {
            value = Before;
            valueWhileBuilding = null;
        }

        [Test]
        public void Run_Quick_BuildsWithTheProjectsValueAndWritesNothing()
        {
            var result = WebBuildKinds.Run(WebBuildKind.Quick, () => value, _ => Assert.Fail("written"), Build);

            Assert.AreEqual(Built, result);
            Assert.AreEqual(Before, valueWhileBuilding);
        }

        [TestCase(Before)]
        [TestCase("")]
        public void Run_Smallest_BuildsWithItsValueAndPutsTheEarlierBack(string before)
        {
            value = before;

            var result = WebBuildKinds.Run(WebBuildKind.Smallest, () => value, next => value = next, Build);

            Assert.AreEqual(Built, result);
            Assert.AreEqual(WebBuildKinds.SmallestValue, valueWhileBuilding);
            Assert.AreEqual(before, value);
        }

        [Test]
        public void Run_BuildThrows_PutsTheEarlierValueBack()
        {
            Assert.Throws<ArithmeticException>(() => WebBuildKinds.Run<string>(
                WebBuildKind.Smallest, () => value, next => value = next, () => throw new ArithmeticException()));

            Assert.AreEqual(Before, value);
        }

        [Test]
        public void Run_SettingNotTaken_BuildsNothing()
        {
            Assert.Throws<InvalidOperationException>(() => WebBuildKinds.Run(
                WebBuildKind.Smallest, () => value, _ => { }, Build));

            Assert.IsNull(valueWhileBuilding);
        }

        [Test]
        public void Text_TheTwoKinds_AreToldApart()
        {
            var quick = WebBuildKinds.Text(WebBuildKind.Quick, Before);
            var smallest = WebBuildKinds.Text(WebBuildKind.Smallest, Before);

            Assert.That(quick, Does.Contain(Before));
            Assert.That(smallest, Does.Contain(WebBuildKinds.SmallestValue));
            Assert.AreNotEqual(quick, smallest, "so a file says when it is compared with the other kind");
        }

#if UNITY_WEBGL
        [Test]
        public void SmallestValue_IsANameUnityHas()
        {
            Assert.AreEqual(nameof(UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO), WebBuildKinds.SmallestValue);
        }
#endif

        private string Build()
        {
            valueWhileBuilding = value;
            return Built;
        }
    }
}
