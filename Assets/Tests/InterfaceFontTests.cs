using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Runtime;
using GateRush.UI.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="InterfaceFont"/> (Module 50): the face it gives Baloo
    /// 2, from made-up faces; the fallback's scale; and, by reading the
    /// project's assets after <i>Rebuild All UI</i>, the asset itself — static,
    /// sampled as specified, with its kerning, its face at the scale with
    /// Fredoka's line box, every glyph inside that box, Nunito behind it at
    /// the matching scale — the characters it and its fallback hold, every
    /// Turkish letter in the asset itself, and every interface text drawn in
    /// it.
    /// </summary>
    public class InterfaceFontTests
    {
        private const float Tolerance = 0.0005f;
        private const float FaceTolerance = 0.01f;
        private const string UiPrefabFolder = "Assets/Prefabs/UI";
        private const string RuntimeConfigPath = "Assets/Config/RuntimeConfig.asset";

        // ASCII, Latin-1 and the Turkish letters outside it: 95 + 96 + 2 + 2 + 2.
        private const int RangeCharacterCount = 197;

        // The Turkish letters outside ASCII, the capital dotted I included.
        private const string TurkishLetters = "\u00C7\u00E7\u011E\u011F\u0130\u0131\u00D6\u00F6\u015E\u015F\u00DC\u00FC";

        // Probes read only for their faces.
        private const int ProbePadding = 1;
        private const int ProbeAtlasSize = 256;

        // Made-up faces at their own point sizes: a reference like Fredoka's
        // and an own face like Baloo 2's, its box much the taller.
        private static FaceInfo Reference => new FaceInfo
        {
            pointSize = 100, ascentLine = 93.4f, descentLine = -23.6f, capLine = 70f, lineHeight = 121f, scale = 1f,
        };

        private static FaceInfo Own => new FaceInfo
        {
            pointSize = 80, ascentLine = 86.2f, descentLine = -41.9f, capLine = 49.4f, lineHeight = 128.2f, scale = 1f,
        };

        [Test]
        public void FaceFor_AnyFaces_KeepsTheReferencesLineBoxAndLineHeightInFontSizeUnits()
        {
            var reference = Reference;

            var face = InterfaceFont.FaceFor(Own, reference, InterfaceFont.Scale);

            var perUnit = face.scale / face.pointSize;
            Assert.AreEqual(InterfaceFont.Scale, face.scale, Tolerance);
            Assert.AreEqual(
                (reference.ascentLine - reference.descentLine) / reference.pointSize, (face.ascentLine - face.descentLine) * perUnit, Tolerance,
                "the line box");
            Assert.AreEqual(reference.lineHeight / reference.pointSize, face.lineHeight * perUnit, Tolerance, "the line height");
        }

        [Test]
        public void FaceFor_AnyFaces_StandsTheCapitalsOffTheBoxsCentreByTheReferencesShare()
        {
            var reference = Reference;
            var own = Own;

            var face = InterfaceFont.FaceFor(own, reference, InterfaceFont.Scale);

            var referenceShare = ((reference.ascentLine + reference.descentLine) / 2f - reference.capLine / 2f) / reference.capLine;
            var ownShare = ((face.ascentLine + face.descentLine) / 2f - own.capLine / 2f) / own.capLine;
            Assert.AreEqual(referenceShare, ownShare, Tolerance);
        }

        [Test]
        public void FaceFor_AnyFaces_KeepsTheOwnFacesGlyphMeasures()
        {
            var own = Own;

            var face = InterfaceFont.FaceFor(own, Reference, InterfaceFont.Scale);

            Assert.AreEqual(own.pointSize, face.pointSize);
            Assert.AreEqual(own.capLine, face.capLine);
            Assert.AreEqual(own.baseline, face.baseline);
        }

        [Test]
        public void FaceFor_NonPositiveScale_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InterfaceFont.FaceFor(Own, Reference, 0f));
        }

        [Test]
        public void FallbackScaleFor_AnyFaces_StandsTheFallbacksCapitalsAsTallAsTheInterfaces()
        {
            var own = Own;
            var fallback = Reference;

            var scale = InterfaceFont.FallbackScaleFor(own, fallback, InterfaceFont.Scale);

            Assert.AreEqual(InterfaceFont.Scale * own.capLine / own.pointSize, scale * fallback.capLine / fallback.pointSize, Tolerance);
        }

        [Test]
        public void FallbackScaleFor_NoCapLine_Throws()
        {
            var fallback = Reference;
            fallback.capLine = 0f;

            Assert.Throws<ArgumentOutOfRangeException>(() => InterfaceFont.FallbackScaleFor(Own, fallback, InterfaceFont.Scale));
        }

        [Test]
        public void RangeCharacters_TheRanges_AreEveryCodeOnce()
        {
            var characters = InterfaceFont.RangeCharacters();

            Assert.AreEqual(RangeCharacterCount, characters.Length);
            Assert.That(characters, Is.Unique);
            foreach (var expected in new[] { ' ', '~', '\u00A0', '\u00FF', '\u011E', '\u011F', '\u0130', '\u0131', '\u015E', '\u015F' })
            {
                Assert.That(characters, Does.Contain(expected.ToString()), $"U+{(int)expected:X4}");
            }
        }

        [TestCase('\u0000', false)]
        [TestCase('\n', false)]
        [TestCase('\u007F', false)]
        [TestCase('\u200B', false)]
        [TestCase(' ', true)]
        [TestCase('A', true)]
        [TestCase('\u2026', true)]
        public void NeedsGlyph_Character_IsTrueOnlyForDrawnOnes(char character, bool expected)
        {
            var needs = InterfaceFont.NeedsGlyph(character);

            Assert.AreEqual(expected, needs);
        }

        [Test]
        public void Asset_Project_IsStaticAtTheSpecifiedSamplingWithItsKerning()
        {
            var font = LoadInterfaceFont();

            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode);
            Assert.AreEqual(InterfaceFont.SamplingPointSize, font.faceInfo.pointSize, Tolerance);
            Assert.AreEqual(InterfaceFont.Padding, font.atlasPadding);
            Assert.AreEqual(InterfaceFont.AtlasSize, font.atlasWidth);
            Assert.AreEqual(InterfaceFont.AtlasSize, font.atlasHeight);
            Assert.AreEqual(1, font.atlasTextures.Length, "one page");
            Assert.That(font.fontFeatureTable.glyphPairAdjustmentRecords, Is.Not.Empty, "the kerning pairs");
        }

        [Test]
        public void Asset_Project_EveryKerningPairNamesGlyphsTheAssetHolds()
        {
            var font = LoadInterfaceFont();
            var glyphs = new HashSet<uint>(font.glyphTable.Select(glyph => glyph.index));

            var records = font.fontFeatureTable.glyphPairAdjustmentRecords;

            Assert.That(records, Is.Not.Empty);
            foreach (var record in records)
            {
                Assert.That(glyphs, Does.Contain(record.firstAdjustmentRecord.glyphIndex));
                Assert.That(glyphs, Does.Contain(record.secondAdjustmentRecord.glyphIndex));
            }
        }

        [Test]
        public void Asset_Project_HoldsEveryTurkishLetterItself()
        {
            var font = LoadInterfaceFont();

            // Asked of the asset alone, without its fallback.
            var lacking = TurkishLetters.Where(letter => !font.HasCharacter(letter)).Select(letter => $"U+{(int)letter:X4}").ToList();

            Assert.IsEmpty(lacking, "Turkish letters left to the fallback");
        }

        [Test]
        public void Asset_Project_EveryGlyphStaysInsideTheLineBox()
        {
            var font = LoadInterfaceFont();
            var face = font.faceInfo;

            var outside = font.characterTable
                .Where(character => character.glyph.metrics.horizontalBearingY > face.ascentLine
                    || character.glyph.metrics.horizontalBearingY - character.glyph.metrics.height < face.descentLine)
                .Select(character => $"U+{character.unicode:X4}")
                .ToList();

            Assert.That(font.characterTable, Is.Not.Empty);
            Assert.IsEmpty(outside, "characters a mask round their line would clip: an accent above it or a descender below it");
        }

        [Test]
        public void Asset_Project_FaceIsBaloo2sWithFredokasLineBoxAtTheScale()
        {
            var font = LoadInterfaceFont();
            var own = ProbeFace(InterfaceFont.SourceFontPath);
            var reference = ProbeFace(InterfaceFont.ReferenceFontPath);

            var expected = InterfaceFont.FaceFor(own, reference, InterfaceFont.Scale);

            var face = font.faceInfo;
            Assert.AreEqual(InterfaceFont.Scale, face.scale, Tolerance);
            Assert.AreEqual(expected.ascentLine, face.ascentLine, FaceTolerance, "the ascent");
            Assert.AreEqual(expected.descentLine, face.descentLine, FaceTolerance, "the descent");
            Assert.AreEqual(expected.lineHeight, face.lineHeight, FaceTolerance, "the line height");
            Assert.AreEqual(
                (reference.ascentLine - reference.descentLine) / reference.pointSize,
                (face.ascentLine - face.descentLine) * face.scale / face.pointSize, Tolerance,
                "Fredoka's line box, in font-size units");
        }

        [Test]
        public void Asset_Project_FallsBackOnNunitoAtTheScaleThatMatchesTheCapitals()
        {
            var font = LoadInterfaceFont();
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(InterfaceFont.FallbackAssetPath);
            Assert.IsNotNull(fallback, InterfaceFont.FallbackAssetPath);

            var expected = InterfaceFont.FallbackScaleFor(ProbeFace(InterfaceFont.SourceFontPath), fallback.faceInfo, InterfaceFont.Scale);

            CollectionAssert.AreEqual(new[] { fallback }, font.fallbackFontAssetTable);
            Assert.AreEqual(expected, fallback.faceInfo.scale, Tolerance);
        }

        [Test]
        public void WantedCharacters_Project_AreEachHeldByTheAssetOrDrawnByTheFallback()
        {
            var font = LoadInterfaceFont();
            var wanted = InterfaceFont.WantedCharacters(null);
            var inNeither = new List<string>();

            using (var coverage = new InterfaceFont.Coverage())
            {
                foreach (var character in wanted)
                {
                    if (font.HasCharacter(character))
                    {
                        continue;
                    }

                    if (coverage.InterfaceHas(character) || !coverage.FallbackHas(character))
                    {
                        inNeither.Add($"U+{(int)character:X4}");
                    }
                }
            }

            Assert.That(wanted.Length, Is.GreaterThanOrEqualTo(InterfaceFont.RangeCharacters().Count(InterfaceFont.NeedsGlyph)), "the ranges at least were checked");
            Assert.IsEmpty(inNeither, "characters Baloo 2 has that the asset lacks, or that neither font has");
        }

        [Test]
        public void UiPrefabs_EveryText_IsInTheInterfaceFontButTheLogos()
        {
            var font = LoadInterfaceFont();
            var logo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LogoFont.AssetPath);
            var offenders = new List<string>();
            var interfaceTexts = 0;

            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var label in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label.font == font)
                    {
                        interfaceTexts++;
                    }
                    else if (label.font != logo || logo == null)
                    {
                        offenders.Add($"{path}: '{label.name}' in {(label.font == null ? "no font" : AssetDatabase.GetAssetPath(label.font))}");
                    }
                }
            }

            Assert.That(interfaceTexts, Is.GreaterThan(0), "the interface's texts were read");
            Assert.IsEmpty(offenders, $"texts not in {InterfaceFont.AssetPath}");
        }

        [Test]
        public void Configs_IntroFontAndTmpDefault_AreTheInterfaceFont()
        {
            var font = LoadInterfaceFont();
            var runtime = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(RuntimeConfigPath);
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(UiArtCommand.TmpSettingsPath);
            Assert.IsNotNull(runtime, RuntimeConfigPath);
            Assert.IsNotNull(settings, UiArtCommand.TmpSettingsPath);

            using (var serialized = new SerializedObject(settings))
            {
                Assert.AreEqual(font, runtime.IntroFont, "the introduction cards' font");
                Assert.AreEqual(font, serialized.FindProperty("m_defaultFontAsset").objectReferenceValue, "TextMeshPro's default font");
            }
        }

        [Test]
        public void Licence_Baloo2_IsBesideTheFont()
        {
            var folder = Path.GetDirectoryName(InterfaceFont.SourceFontPath)?.Replace('\\', '/');

            var licenceFolder = Path.GetDirectoryName(InterfaceFont.LicencePath)?.Replace('\\', '/');

            Assert.AreEqual(folder, licenceFolder, "the licence sits in the font's folder");
            Assert.IsTrue(File.Exists(InterfaceFont.LicencePath), InterfaceFont.LicencePath);
            Assert.IsTrue(File.Exists(InterfaceFont.SourceFontPath), InterfaceFont.SourceFontPath);
        }

        private static TMP_FontAsset LoadInterfaceFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(InterfaceFont.AssetPath);
            Assert.IsNotNull(font, $"{InterfaceFont.AssetPath}: run Gate Rush → UI → Rebuild All UI");
            return font;
        }

        private static FaceInfo ProbeFace(string sourceFontPath)
        {
            var probe = StaticFontAsset.Probe(StaticFontAsset.LoadFont(sourceFontPath), InterfaceFont.SamplingPointSize, ProbePadding, ProbeAtlasSize);
            try
            {
                return probe.faceInfo;
            }
            finally
            {
                StaticFontAsset.Destroy(probe);
            }
        }
    }
}
