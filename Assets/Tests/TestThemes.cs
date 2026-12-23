using GateRush.Runtime;
using GateRush.UI.Editor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Builds a <see cref="ThemeConfig"/> of a test's own, not saved, holding
    /// the spec's themes as <see cref="ThemeDefaults"/> writes them: their
    /// start levels, paintings and colours. The baked sprites stay empty. The
    /// caller destroys it.
    /// </summary>
    public static class TestThemes
    {
        /// <summary>The day theme's index.</summary>
        public const int Day = 0;

        /// <summary>The sunset theme's index.</summary>
        public const int Sunset = 1;

        /// <summary>The night theme's index.</summary>
        public const int Night = 2;

        /// <summary>A new, unsaved config holding the default themes.</summary>
        public static ThemeConfig CreateDefaults()
        {
            var config = ScriptableObject.CreateInstance<ThemeConfig>();
            ThemeDefaults.Write(config);
            return config;
        }
    }
}
