using System;
using GateRush.UI.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="LogoFont"/> (Module 50): the font size that makes
    /// the capitals <see cref="LogoFont.CapHeight"/> tall; the padding that
    /// holds the outline's reach and the drop; the material's values, the
    /// face dilated by as much as the outline covers inside it so the strokes
    /// keep their weight; the gradient stops carried past the capitals; and
    /// the asset Build UI Art wrote, in the one blue in every theme.
    /// </summary>
    public class LogoFontTests
    {
        private const float Tolerance = 1e-4f;
        private const float SomeCapLine = 70f;
        private const float SomePointSize = 100f;
        private const float SomeWeightShare = 0.25f;
        private const float ColourTolerance = 1f / 255f;

        [Test]
        public void FontSize_CapLineAtPointSize_MakesTheCapitalsCapHeightTall()
        {
            var size = LogoFont.FontSize(SomeCapLine, SomePointSize);

            Assert.AreEqual(LogoFont.CapHeight, size * SomeCapLine / SomePointSize, Tolerance);
        }

        [TestCase(0f, 100f)]
        [TestCase(70f, 0f)]
        [TestCase(-1f, 100f)]
        public void FontSize_NonPositiveMeasure_Throws(float capLine, float pointSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LogoFont.FontSize(capLine, pointSize));
        }

        [Test]
        public void PaddingFor_Weight_HoldsTheOutlinesReachAndTheDropInWhatTheWeightLeaves()
        {
            var fontSize = LogoFont.FontSize(SomeCapLine, SomePointSize);
            var needed = (LogoFont.OutlineReach + LogoFont.DropDistance) * LogoFont.SamplingPointSize / fontSize;

            var padding = LogoFont.PaddingFor(fontSize, SomeWeightShare);

            Assert.That(padding * (1f - SomeWeightShare), Is.GreaterThanOrEqualTo(needed));
        }

        [TestCase(1f)]
        [TestCase(-0.1f)]
        public void PaddingFor_WeightLeavingNoRange_Throws(float weightShare)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LogoFont.PaddingFor(LogoFont.CapHeight, weightShare));
        }

        [Test]
        public void MaterialLookOf_Padding_DilatesTheFaceByWhatTheOutlineCoversInsideIt()
        {
            var fontSize = LogoFont.FontSize(SomeCapLine, SomePointSize);
            var padding = LogoFont.PaddingFor(fontSize, SomeWeightShare);
            var reach = LogoFont.OutlineReach * LogoFont.SamplingPointSize / fontSize;

            var look = LogoFont.MaterialLook.Of(padding, fontSize, SomeWeightShare);

            Assert.AreEqual(look.OutlineWidth, look.FaceDilate, Tolerance, "the outline's inner edge stays on the letters' own edge");
            Assert.AreEqual(reach, (look.FaceDilate + look.OutlineWidth) * padding, Tolerance, "the outline's outer edge reaches the spec's distance");
            Assert.That(look.UnderlayOffsetY, Is.LessThan(0f), "the drop falls below");
            Assert.That(look.UnderlayOffsetY, Is.GreaterThanOrEqualTo(-1f), "within the range TMP draws");
            Assert.That(look.UnderlayDilate, Is.InRange(0f, 1f), "within the range TMP draws");
        }

        [Test]
        public void GradientStops_NoPadding_AreTheColoursThemselves()
        {
            var top = new Color(1f, 0.9f, 0.5f);
            var bottom = new Color(1f, 0.7f, 0.1f);

            var (quadTop, quadBottom) = LogoFont.GradientStops(top, bottom, LogoFont.CapHeight, 0f);

            Assert.AreEqual(top, quadTop);
            Assert.AreEqual(bottom, quadBottom);
        }

        [Test]
        public void GradientStops_Padding_ShowTheColoursAtTheCapitalsTopAndBaseline()
        {
            var top = new Color(0.6f, 0.6f, 0.6f);
            var bottom = new Color(0.4f, 0.4f, 0.4f);
            var padding = 20f;
            var quad = LogoFont.CapHeight + 2f * padding;

            var (quadTop, quadBottom) = LogoFont.GradientStops(top, bottom, LogoFont.CapHeight, padding);
            var atCapitalsTop = Color.Lerp(quadTop, quadBottom, padding / quad);
            var atBaseline = Color.Lerp(quadTop, quadBottom, (padding + LogoFont.CapHeight) / quad);

            Assert.AreEqual(top.r, atCapitalsTop.r, Tolerance);
            Assert.AreEqual(bottom.r, atBaseline.r, Tolerance);
        }

        [Test]
        public void Characters_Lines_AreEachLetterOnceInOrder()
        {
            var characters = LogoFont.Characters;

            Assert.AreEqual("GATERUSH", characters);
        }

        [Test]
        public void Asset_BuiltByBuildUiArt_HoldsTheLettersInTheOneBlueWithThePaddingTheyNeed()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LogoFont.AssetPath);
            Assert.IsNotNull(font, $"{LogoFont.AssetPath}: run Gate Rush > UI > Build UI Art");
            Assert.IsTrue(ColorUtility.TryParseHtmlString(LogoFont.OutlineColorHex, out var blue));
            var material = font.material;
            var fontSize = LogoFont.FontSize(font.faceInfo.capLine, font.faceInfo.pointSize);
            var weightShare = LogoFont.WeightShare(font.normalStyle, font.boldStyle);

            foreach (var letter in LogoFont.Characters)
            {
                Assert.IsTrue(font.HasCharacter(letter), $"the logo font holds '{letter}'");
            }

            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode, "the atlas never grows at runtime");
            Assert.AreEqual(LogoFont.PaddingFor(fontSize, weightShare), font.atlasPadding, "the padding holds the outline and the drop");
            AssertColourNear(blue, material.GetColor("_OutlineColor"), "the outline");
            AssertColourNear(blue, material.GetColor("_UnderlayColor"), "the drop");
            Assert.IsTrue(material.IsKeywordEnabled("OUTLINE_ON"));
            Assert.IsTrue(material.IsKeywordEnabled("UNDERLAY_ON"));
            Assert.AreEqual(material.GetFloat("_OutlineWidth"), material.GetFloat("_FaceDilate"), Tolerance, "the strokes keep their weight");
        }

        private static void AssertColourNear(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, ColourTolerance, $"{what}: red");
            Assert.AreEqual(expected.g, actual.g, ColourTolerance, $"{what}: green");
            Assert.AreEqual(expected.b, actual.b, ColourTolerance, $"{what}: blue");
        }
    }
}
