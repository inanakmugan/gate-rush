using GateRush.Capture.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="NativeClasses"/> (Module 53): the classes a build
    /// registers are read with and without their namespace, a missing one is
    /// a warning that names it and its maker, and a build that left no list
    /// is reported as not checked, never as fine.
    /// </summary>
    public class NativeClassesTests
    {
        // Declared, never registered: that alone is not in the build. The
        // Transform is there because every component requires one.
        private const string WithoutTheMask =
            "template <typename T> void RegisterUnityClass(const char*);\n"
            + "class SpriteMask; template <> void RegisterUnityClass<SpriteMask>(const char*);\n"
            + "\t//0. Transform\n\tRegisterUnityClass<Transform>(\"Core\");\n"
            + "\t//1. Canvas\n\tRegisterUnityClass<UI::Canvas>(\"UI\");\n";

        private const string All = WithoutTheMask + "\t//2. SpriteMask\n\tRegisterUnityClass<SpriteMask>(\"SpriteMask\");\n";

        // Never run, only read.
        private static class Maker
        {
            public static void Clip(GameObject owner) => owner.AddComponent<SpriteMask>();
        }

        private static CodeMadeClasses Made => CodeMadeClasses.OfTypes(new[] { typeof(Maker) });

        [Test]
        public void In_RegisteredClasses_AreReadWithoutTheirNamespace()
        {
            CollectionAssert.AreEquivalent(new[] { "Transform", "Canvas", "SpriteMask" }, NativeClasses.In(All));
        }

        [Test]
        public void Check_EveryClassHeld_IsFine()
        {
            var text = NativeClasses.Check(All, Made, out var isFine);

            Assert.IsTrue(isFine, text);
        }

        [Test]
        public void Check_AClassTheBuildLacks_IsAWarningThatNamesItAndItsMaker()
        {
            var text = NativeClasses.Check(WithoutTheMask, Made, out var isFine);

            Assert.IsFalse(isFine);
            StringAssert.StartsWith(NativeClasses.WarningStart, text);
            StringAssert.Contains(nameof(SpriteMask), text);
            StringAssert.Contains(nameof(Maker.Clip), text);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("another format")]
        public void Check_NoListToRead_IsNeitherFineNorAWarning(string registration)
        {
            var text = NativeClasses.Check(registration, Made, out var isFine);

            Assert.IsFalse(isFine);
            StringAssert.StartsWith("not checked", text);
        }
    }
}
