using System;
using System.Collections.Generic;
using GateRush.Core;
using GateRush.Editor;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 51's rule that a Rocket reads over everything it can fly
    /// over: the flame, the ring and a new puff, as painted and in the
    /// project's tints, each have a part that stands out from every block
    /// colour, from ice and from the empty cells of every theme. Blended as
    /// the game blends, in linear light.
    /// </summary>
    public class JokerEffectColorsTests
    {
        // The ratio of the lighter to the darker of two luminances, each
        // raised by the offset, as WCAG defines contrast.
        private const float LeastContrast = 2f;
        private const float LuminanceOffset = 0.05f;

        private ArtRecipe recipe;

        [SetUp]
        public void SetUp()
        {
            recipe = ScriptableObject.CreateInstance<ArtRecipe>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(recipe);
        }

        [TestCase(ArtSprite.Flame)]
        [TestCase(ArtSprite.ImpactRing)]
        [TestCase(ArtSprite.Puff)]
        public void Paint_JokerPieceInItsTint_StandsOutFromEverythingUnderIt(ArtSprite sprite)
        {
            var config = ProjectConfig();
            var image = ArtPainter.Paint(recipe, sprite);
            var tint = TintOf(config, sprite).linear;
            var checkedBackgrounds = 0;

            foreach (var (name, color) in Backgrounds(config))
            {
                var under = color.linear;
                var best = 0f;
                for (var x = 0; x < image.Width; x++)
                {
                    Color painted = image.Pixels[image.Height / 2 * image.Width + x];
                    var over = painted.linear * tint;
                    var opacity = painted.a * tint.a;
                    best = Mathf.Max(best, Contrast(Luminance(over) * opacity + Luminance(under) * (1f - opacity), Luminance(under)));
                }

                Assert.GreaterOrEqual(best, LeastContrast, $"{sprite} over {name}");
                checkedBackgrounds++;
            }

            Assert.Greater(checkedBackgrounds, Enum.GetValues(typeof(BlockColor)).Length, "ice and the themes were checked too");
        }

        private static IEnumerable<(string name, Color color)> Backgrounds(RuntimeConfig config)
        {
            var palette = new SerializedObject(config).FindProperty("blockPalette");
            for (var i = 0; i < palette.arraySize; i++)
            {
                yield return ($"{(BlockColor)i}", palette.GetArrayElementAtIndex(i).colorValue);
            }

            yield return ("ice", config.IceColor);
            yield return ("ice's tint", config.IceTintColor);
            yield return ("white frost", Color.white);
            for (var i = 0; i < config.ThemeConfig.Themes.Count; i++)
            {
                yield return ($"theme {i}'s cells", config.ThemeConfig.Themes[i].Cell);
            }
        }

        private static Color TintOf(RuntimeConfig config, ArtSprite sprite)
        {
            switch (sprite)
            {
                case ArtSprite.Flame:
                    return config.RocketFlameColor;
                case ArtSprite.ImpactRing:
                    return config.RocketRingColor;
                case ArtSprite.Puff:
                    return config.RocketPuffColor;
                default:
                    throw new ArgumentOutOfRangeException(nameof(sprite), sprite, "Not a tinted piece of the Rocket's.");
            }
        }

        /// <summary>The luminance of a colour already in linear light.</summary>
        private static float Luminance(Color linear) => 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;

        private static float Contrast(float a, float b) =>
            (Mathf.Max(a, b) + LuminanceOffset) / (Mathf.Min(a, b) + LuminanceOffset);

        private static RuntimeConfig ProjectConfig()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(RuntimeConfig)}");
            Assert.AreEqual(1, guids.Length, "the project has one Runtime Config");
            var config = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            Assert.IsNotNull(config.ThemeConfig, "the Runtime Config has a Theme Config: run Gate Rush → UI → Rebuild All UI");
            return config;
        }
    }
}
