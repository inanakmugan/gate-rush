using System.Linq;
using GateRush.Runtime;
using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers what <see cref="ThemeDefaults"/> writes into the Runtime Config
    /// (Module 50): the link to the theme config and the floor's thin line,
    /// 0.035 cells, each compared before it is written, so a second run
    /// changes nothing.
    /// </summary>
    public class ThemeDefaultsTests
    {
        private const string FloorUnderlayField = "floorUnderlayCells";
        private const string ThemeConfigField = "themeConfig";
        private const float FloorUnderlayCells = 0.035f;
        private const float OldFloorUnderlayCells = 0.2f;

        // How the Runtime Config's problems name the field.
        private const string FloorUnderlayName = "Floor Underlay";

        private RuntimeConfig runtime;
        private ThemeConfig themes;

        [SetUp]
        public void CreateConfigs()
        {
            runtime = ScriptableObject.CreateInstance<RuntimeConfig>();
            themes = TestThemes.CreateDefaults();
        }

        [TearDown]
        public void DestroyConfigs()
        {
            Object.DestroyImmediate(runtime);
            Object.DestroyImmediate(themes);
        }

        [Test]
        public void DefaultFloorUnderlayCells_IsTheSpecsThinLine()
        {
            Assert.AreEqual(FloorUnderlayCells, RuntimeConfig.DefaultFloorUnderlayCells);
        }

        [Test]
        public void WriteRuntime_OldFloorLine_WritesTheThinLineAndTheLink()
        {
            SetFloorUnderlay(OldFloorUnderlayCells);

            var isChanged = ThemeDefaults.WriteRuntime(runtime, themes);

            Assert.IsTrue(isChanged);
            Assert.AreEqual(FloorUnderlayCells, runtime.FloorUnderlayCells, "the floor reaches 0.035 cells past the grid");
            using (var serialized = new SerializedObject(runtime))
            {
                Assert.AreEqual(themes, serialized.FindProperty(ThemeConfigField).objectReferenceValue, "linked to the theme config");
            }
        }

        [Test]
        public void WriteRuntime_SecondRun_ChangesNothing()
        {
            SetFloorUnderlay(OldFloorUnderlayCells);
            ThemeDefaults.WriteRuntime(runtime, themes);

            var isChanged = ThemeDefaults.WriteRuntime(runtime, themes);

            Assert.IsFalse(isChanged);
        }

        [Test]
        public void WriteRuntime_ThinLine_RaisesNoFloorProblem()
        {
            ThemeDefaults.WriteRuntime(runtime, themes);

            var problems = runtime.Problems();

            Assert.That(problems.Where(problem => problem.Contains(FloorUnderlayName)), Is.Empty, "the thin line is within the floor's rules");
        }

        private void SetFloorUnderlay(float value)
        {
            using (var serialized = new SerializedObject(runtime))
            {
                serialized.FindProperty(FloorUnderlayField).floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
