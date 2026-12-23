using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GateRush.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// The interface's font (Module 50): Baloo 2 ExtraBold as a static
    /// TextMeshPro font asset with its kerning, made by <i>Build UI Art</i>
    /// through <see cref="StaticFontAsset"/>. Every interface text uses it;
    /// the logo keeps Fredoka (<see cref="LogoFont"/>) and the board's labels
    /// keep Lilita One. Nunito, its fallback, draws the characters outside
    /// the asset, such as those of a player's name.
    /// </summary>
    /// <remarks>
    /// <para><b>One scale.</b> Baloo 2's capitals are low for their size, so
    /// the asset's face carries <see cref="Scale"/>, and every font size in
    /// the builder and the configs keeps its meaning. TextMeshPro applies a
    /// face's scale wherever it lays text out: the mesh, the preferred values,
    /// the line height and auto size.</para>
    /// <para><b>The line box.</b> TextMeshPro centres a line by the face's
    /// ascent and descent, not by the capitals, and advances lines by its line
    /// height. Baloo 2's own box is a third taller than Fredoka's, so both
    /// are written into the face from the Fredoka face the interface was laid
    /// out in (<see cref="FaceFor"/>): the line box in font-size units is
    /// Fredoka's, so line pitch and every preferred height are too, and it is
    /// placed so the capitals stand off its centre by the same share of their
    /// height as Fredoka's do. Every glyph of the asset, the accents on
    /// capitals and the descenders included, stays inside that box, so a mask
    /// round a line clips none.</para>
    /// <para><b>The characters.</b> The ranges of <see cref="CharacterRanges"/>,
    /// the Turkish letters among them, and every character of every string in
    /// the configs and of every text in the UI prefabs, collected each run, so
    /// a new text is picked up without a list to edit. A character Baloo 2
    /// lacks is left to the fallback; one neither font has stops the build by
    /// name.</para>
    /// <para><b>The fallback's size.</b> Nunito's face gets the scale that
    /// stands its capitals as tall as Baloo 2's (<see cref="FallbackScaleFor"/>),
    /// compared before it is written. Nothing else uses that asset.</para>
    /// </remarks>
    public static class InterfaceFont
    {
        /// <summary>Where the font asset is written.</summary>
        public const string AssetPath = "Assets/Art/Fonts/Baloo2-ExtraBold SDF.asset";

        /// <summary>The font it is made from.</summary>
        public const string SourceFontPath = "Assets/ThirdParty/Fonts/Baloo2/Baloo2-ExtraBold.ttf";

        /// <summary>The font's licence, beside it.</summary>
        public const string LicencePath = "Assets/ThirdParty/Fonts/Baloo2/OFL.txt";

        /// <summary>The fallback font asset, for the characters the interface font's asset does not hold.</summary>
        public const string FallbackAssetPath = "Assets/ThirdParty/Fonts/Nunito/Nunito-ExtraBold SDF.asset";

        /// <summary>The fallback's own font file, asked which characters it has without adding any to its asset.</summary>
        public const string FallbackFontPath = "Assets/ThirdParty/Fonts/Nunito/Nunito-ExtraBold.ttf";

        /// <summary>The font the interface was laid out in, whose line box the face keeps: Fredoka Bold, which stays for the logo.</summary>
        public const string ReferenceFontPath = LogoFont.SourceFontPath;

        /// <summary>The shader of the interface's text: the full distance-field shader, which the outlined material's underlay needs.</summary>
        public const string ShaderPath = "Assets/TextMesh Pro/Shaders/TMP_SDF.shader";

        /// <summary>
        /// The face's scale: Baloo 2's capitals are low for their size, so it
        /// is drawn a little larger than every font size says. Lines then run
        /// about 5 percent wider than Fredoka's, and the interface's texts fit
        /// their boxes.
        /// </summary>
        public const float Scale = 1.04f;

        /// <summary>
        /// The size the glyphs are sampled at, in points. At <see cref="Scale"/>
        /// 98 would give a drawn em as many atlas pixels as Fredoka's 94, but
        /// its characters do not all fit the one page with their padding; 92
        /// gives about 6 percent fewer, fills about 80 percent of the page and
        /// leaves room for a few more characters.
        /// </summary>
        public const int SamplingPointSize = 92;

        /// <summary>
        /// The atlas pixels round each glyph: on screen about 6 percent farther
        /// than Fredoka's 7 at 94 points, so the outlined material's values draw
        /// nearly as they did.
        /// </summary>
        public const int Padding = 7;

        /// <summary>The atlas's side, in pixels: one page holds every character.</summary>
        public const int AtlasSize = 1024;

        /// <summary>The characters the asset always holds: ASCII, Latin-1 and the Turkish letters outside it, as hexadecimal ranges.</summary>
        public const string CharacterRanges = "20-7E,A0-FF,11E-11F,130-131,15E-15F";

        /// <summary>The folder whose config assets' strings are collected.</summary>
        public const string ConfigFolder = "Assets/Config";

        /// <summary>The folder whose prefabs' texts are collected: the hand-made prefabs and those Build UI Prefabs writes.</summary>
        public const string PrefabFolder = UiPrefabBuilder.MenuOutputFolder;

        // A face read only to ask which characters a font has: small, so
        // every glyph fits its page.
        private const int CoverageProbePointSize = 16;
        private const int CoverageProbePadding = 1;
        private const int CoverageProbeAtlasSize = 1024;

        // A face read only for its measures, which do not depend on the
        // sampling size's atlas.
        private const int MeasureProbePadding = 1;

        // TextMeshPro draws these without a glyph: control characters and the
        // zero-width space its input field holds.
        private const char FirstDrawnCharacter = ' ';
        private const char DeleteCharacter = '\u007F';
        private const char ZeroWidthSpace = '\u200B';

        private const char RangeSeparator = ',';
        private const char RangeDash = '-';

        /// <summary>The characters of <see cref="CharacterRanges"/>, in order.</summary>
        public static string RangeCharacters()
        {
            var characters = new List<char>();
            foreach (var range in CharacterRanges.Split(RangeSeparator))
            {
                var ends = range.Split(RangeDash);
                var first = int.Parse(ends[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                var last = int.Parse(ends[ends.Length - 1], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                for (var code = first; code <= last; code++)
                {
                    characters.Add((char)code);
                }
            }

            return new string(characters.ToArray());
        }

        /// <summary>True for a character TextMeshPro draws with a glyph, so one the font must hold.</summary>
        public static bool NeedsGlyph(char character) =>
            character >= FirstDrawnCharacter && character != DeleteCharacter && character != ZeroWidthSpace && !char.IsSurrogate(character);

        /// <summary>
        /// Every character the asset is asked to hold: <see cref="CharacterRanges"/>,
        /// every string in the config assets under <see cref="ConfigFolder"/>,
        /// every text in the prefabs under <see cref="PrefabFolder"/>, and
        /// <paramref name="extra"/>; each once, in code order, those
        /// TextMeshPro draws without a glyph left out.
        /// </summary>
        public static string WantedCharacters(IEnumerable<char> extra)
        {
            var set = new SortedSet<char>(RangeCharacters());
            foreach (var text in ConfigStrings().Concat(PrefabTexts()))
            {
                set.UnionWith(text);
            }

            if (extra != null)
            {
                set.UnionWith(extra);
            }

            return new string(set.Where(NeedsGlyph).ToArray());
        }

        /// <summary>Every string value of every config asset under <see cref="ConfigFolder"/>.</summary>
        public static IEnumerable<string> ConfigStrings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { ConfigFolder }))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null)
                {
                    continue;
                }

                using (var serialized = new SerializedObject(asset))
                {
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType == SerializedPropertyType.String && !string.IsNullOrEmpty(property.stringValue))
                        {
                            yield return property.stringValue;
                        }
                    }
                }
            }
        }

        /// <summary>Every text of every TextMeshPro label in the prefabs under <see cref="PrefabFolder"/>.</summary>
        public static IEnumerable<string> PrefabTexts()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab == null)
                {
                    continue;
                }

                foreach (var label in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!string.IsNullOrEmpty(label.text))
                    {
                        yield return label.text;
                    }
                }
            }
        }

        /// <summary>
        /// Baloo 2's face for the interface, from its own face
        /// <paramref name="own"/> and the reference face
        /// <paramref name="reference"/>, each at its own point size: the
        /// scale <paramref name="scale"/>; the reference's line height and
        /// line box in font-size units; the box placed so the capitals' centre
        /// stands below its centre by the share of the capitals' height the
        /// reference's did.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">A point size, cap line or the scale is not positive.</exception>
        public static FaceInfo FaceFor(FaceInfo own, FaceInfo reference, float scale)
        {
            if (!(own.pointSize > 0f) || !(reference.pointSize > 0f) || !(own.capLine > 0f) || !(reference.capLine > 0f) || !(scale > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(own), "The point sizes, the cap lines and the scale must be positive.");
            }

            var referenceAscent = reference.ascentLine / reference.pointSize;
            var referenceDescent = reference.descentLine / reference.pointSize;
            var referenceCap = reference.capLine / reference.pointSize;
            var referenceLine = reference.lineHeight / reference.pointSize;
            var capsBelowCentre = ((referenceAscent + referenceDescent) / 2f - referenceCap / 2f) / referenceCap;

            // In font-size units: the capitals' height, the box's centre and
            // half its height.
            var cap = scale * own.capLine / own.pointSize;
            var centre = cap / 2f + capsBelowCentre * cap;
            var halfBox = (referenceAscent - referenceDescent) / 2f;

            // Back into the face's own units: points at its sampling size,
            // before its scale.
            var perUnit = own.pointSize / scale;
            var face = own;
            face.scale = scale;
            face.ascentLine = (centre + halfBox) * perUnit;
            face.descentLine = (centre - halfBox) * perUnit;
            face.lineHeight = referenceLine * perUnit;
            return face;
        }

        /// <summary>
        /// The scale that stands the fallback's capitals as tall as the
        /// interface font's: the interface's cap height in font-size units,
        /// <paramref name="scale"/> × its cap share, over the fallback's
        /// own cap share.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">A point size or cap line is not positive.</exception>
        public static float FallbackScaleFor(FaceInfo own, FaceInfo fallback, float scale)
        {
            if (!(own.pointSize > 0f) || !(fallback.pointSize > 0f) || !(own.capLine > 0f) || !(fallback.capLine > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(own), "The point sizes and the cap lines must be positive.");
            }

            return scale * (own.capLine / own.pointSize) / (fallback.capLine / fallback.pointSize);
        }

        /// <summary>
        /// Makes the font asset at <see cref="AssetPath"/>, or brings the one
        /// there to what it should hold, with <paramref name="extra"/>
        /// characters besides the ones collected; then gives the fallback its
        /// scale. Returns one line for the build's report.
        /// </summary>
        /// <exception cref="InvalidOperationException">A font, the fallback or the shader is missing, or a character is in neither font; nothing was written.</exception>
        public static string Build(IEnumerable<char> extra)
        {
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackAssetPath)
                ?? throw new InvalidOperationException($"{FallbackAssetPath} is missing; the interface font falls back on it. Nothing was written.");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath)
                ?? throw new InvalidOperationException($"{ShaderPath} is missing; the interface's text is drawn with it. Nothing was written.");

            var wanted = WantedCharacters(extra);
            FaceInfo own;
            FaceInfo reference;
            string lacking;
            using (var coverage = new Coverage())
            {
                lacking = new string(wanted.Where(c => !coverage.InterfaceHas(c)).ToArray());
                var inNeither = new string(lacking.Where(c => !coverage.FallbackHas(c)).ToArray());
                if (inNeither.Length > 0)
                {
                    throw new InvalidOperationException(
                        $"Neither {SourceFontPath} nor {FallbackFontPath} has '{inNeither}' ({StaticFontAsset.Codes(inNeither)}), " +
                        "which a config or a prefab shows. Nothing was written.");
                }

                own = coverage.InterfaceFace;
                reference = MeasureFace(ReferenceFontPath);
            }

            var outcome = StaticFontAsset.Build(new StaticFontSpec
            {
                SourceFontPath = SourceFontPath,
                AssetPath = AssetPath,
                SamplingPointSize = SamplingPointSize,
                Padding = Padding,
                AtlasSize = AtlasSize,
                Characters = new string(wanted.Where(c => lacking.IndexOf(c) < 0).ToArray()),
                IncludesFontFeatures = true,
                Face = face => FaceFor(face, reference, Scale),
                Fallbacks = new[] { fallback },
                Shader = shader,
            });

            var fallbackWritten = WriteFallbackScale(fallback, own);
            var covered = lacking.Length == 0 ? "none" : $"'{lacking}' ({StaticFontAsset.Codes(lacking)})";
            return $"{AssetPath} {(outcome == UiArtImport.Outcome.Written ? "written" : "unchanged")}, {wanted.Length - lacking.Length} characters; " +
                   $"drawn by the fallback: {covered}; {FallbackAssetPath}'s scale {(fallbackWritten ? "written" : "unchanged")}.";
        }

        /// <summary>The face <paramref name="sourceFontPath"/> gives at <see cref="SamplingPointSize"/>, read from a probe.</summary>
        private static FaceInfo MeasureFace(string sourceFontPath)
        {
            var probe = StaticFontAsset.Probe(StaticFontAsset.LoadFont(sourceFontPath), SamplingPointSize, MeasureProbePadding, CoverageProbeAtlasSize);
            try
            {
                return probe.faceInfo;
            }
            finally
            {
                StaticFontAsset.Destroy(probe);
            }
        }

        /// <summary>Gives the fallback's face the scale <see cref="FallbackScaleFor"/> works out, when it differs; true when written.</summary>
        private static bool WriteFallbackScale(TMP_FontAsset fallback, FaceInfo own)
        {
            var face = fallback.faceInfo;
            var scale = FallbackScaleFor(own, face, Scale);
            if (Mathf.Approximately(face.scale, scale))
            {
                return false;
            }

            face.scale = scale;
            fallback.faceInfo = face;
            EditorUtility.SetDirty(fallback);
            AssetDatabase.SaveAssetIfDirty(fallback);
            return true;
        }

        /// <summary>
        /// Which characters Baloo 2's and Nunito's font files have, asked of
        /// faces made in memory, so neither asset gains a glyph by the asking.
        /// Disposed, it destroys them.
        /// </summary>
        public sealed class Coverage : IDisposable
        {
            private readonly TMP_FontAsset interfaceProbe;
            private readonly TMP_FontAsset fallbackProbe;

            /// <summary>Reads both font files.</summary>
            /// <exception cref="InvalidOperationException">Either is missing or unreadable.</exception>
            public Coverage()
            {
                interfaceProbe = StaticFontAsset.Probe(
                    StaticFontAsset.LoadFont(SourceFontPath), CoverageProbePointSize, CoverageProbePadding, CoverageProbeAtlasSize);
                try
                {
                    fallbackProbe = StaticFontAsset.Probe(
                        StaticFontAsset.LoadFont(FallbackFontPath), CoverageProbePointSize, CoverageProbePadding, CoverageProbeAtlasSize);
                }
                catch
                {
                    StaticFontAsset.Destroy(interfaceProbe);
                    throw;
                }

                InterfaceFace = MeasureFace(SourceFontPath);
            }

            /// <summary>Baloo 2's own face at <see cref="SamplingPointSize"/>, before the interface's changes.</summary>
            public FaceInfo InterfaceFace { get; }

            /// <summary>True when Baloo 2's font file has <paramref name="character"/>.</summary>
            public bool InterfaceHas(char character) => interfaceProbe.HasCharacter(character, false, true);

            /// <summary>True when Nunito's font file has <paramref name="character"/>.</summary>
            public bool FallbackHas(char character) => fallbackProbe.HasCharacter(character, false, true);

            /// <inheritdoc />
            public void Dispose()
            {
                StaticFontAsset.Destroy(interfaceProbe);
                StaticFontAsset.Destroy(fallbackProbe);
            }
        }
    }
}
