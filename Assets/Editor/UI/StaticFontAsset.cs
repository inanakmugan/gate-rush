using System;
using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// What <see cref="StaticFontAsset.Build"/> makes (Module 50): a static
    /// TextMeshPro font asset of one font file, its characters, its atlas,
    /// and the parts a caller sets on it.
    /// </summary>
    public sealed class StaticFontSpec
    {
        /// <summary>The font file the glyphs are drawn from.</summary>
        public string SourceFontPath { get; set; }

        /// <summary>Where the font asset is written.</summary>
        public string AssetPath { get; set; }

        /// <summary>The size the glyphs are sampled at, in points.</summary>
        public int SamplingPointSize { get; set; }

        /// <summary>The atlas pixels kept round each glyph.</summary>
        public int Padding { get; set; }

        /// <summary>The atlas's side, in pixels: one square page.</summary>
        public int AtlasSize { get; set; }

        /// <summary>The characters the asset holds.</summary>
        public string Characters { get; set; }

        /// <summary>When true, the font's kerning pairs and other features for those characters are imported too.</summary>
        public bool IncludesFontFeatures { get; set; }

        /// <summary>The face info to give the asset, from the font's own; null keeps the font's.</summary>
        public Func<FaceInfo, FaceInfo> Face { get; set; }

        /// <summary>The fallback font assets, in order; empty for none.</summary>
        public IReadOnlyList<TMP_FontAsset> Fallbacks { get; set; } = Array.Empty<TMP_FontAsset>();

        /// <summary>The material's shader; null keeps the one TextMeshPro gives a new asset.</summary>
        public Shader Shader { get; set; }

        /// <summary>Sets the material's look after the shader; null leaves TextMeshPro's.</summary>
        public Action<Material> ApplyLook { get; set; }

        /// <summary>The float properties of the material that the look sets, compared before writing.</summary>
        public IReadOnlyList<string> LookFloats { get; set; } = Array.Empty<string>();

        /// <summary>The colour properties of the material that the look sets, compared before writing.</summary>
        public IReadOnlyList<string> LookColors { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// Makes a static TextMeshPro font asset from a <see cref="StaticFontSpec"/>
    /// (Module 50), the part the logo's font and the interface's font
    /// share: the asset made from the font file, the characters added and
    /// any the font lacks or the one atlas page cannot hold refused by name,
    /// the atlas made static, then compared with the asset on disk and
    /// written in place only when it differs.
    /// </summary>
    /// <remarks>
    /// Written in place, the asset keeps its own texture and material
    /// sub-assets, so every prefab, config and material that refers to the
    /// asset or to its material keeps the reference. The comparison covers
    /// the atlas's settings and bytes, the characters, the face info, the
    /// fallbacks, the kerning pairs and the material's shader, keywords and
    /// look, so a second run over the same inputs writes nothing.
    /// </remarks>
    public static class StaticFontAsset
    {
        // TMP's own material values, set from the atlas: compared with the
        // caller's so a change of padding or atlas is seen.
        private static readonly string[] AtlasFloats =
        {
            "_GradientScale", "_TextureWidth", "_TextureHeight", "_WeightNormal", "_WeightBold",
        };

        /// <summary>
        /// Makes the asset <paramref name="spec"/> describes, or brings the
        /// one at its path to it. Returns whether it was written.
        /// </summary>
        /// <exception cref="InvalidOperationException">The font is missing or unreadable, a character is not in it or does not fit, or the asset at the path is not a whole font asset; nothing was written.</exception>
        public static UiArtImport.Outcome Build(StaticFontSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var built = Create(spec);
            try
            {
                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.AssetPath);
                if (existing == null)
                {
                    if (AssetDatabase.LoadMainAssetAtPath(spec.AssetPath) != null)
                    {
                        throw new InvalidOperationException($"{spec.AssetPath} is not a font asset. Nothing was written.");
                    }

                    Save(built, spec.AssetPath);
                    built = null;
                    return UiArtImport.Outcome.Written;
                }

                if (IsSame(existing, built, spec))
                {
                    return UiArtImport.Outcome.Unchanged;
                }

                WriteInto(existing, built, spec.AssetPath);
                return UiArtImport.Outcome.Written;
            }
            finally
            {
                if (built != null)
                {
                    Destroy(built);
                }
            }
        }

        /// <summary>
        /// The font at <paramref name="sourceFontPath"/>; throws naming it when
        /// it is missing.
        /// </summary>
        /// <exception cref="InvalidOperationException">No font at the path.</exception>
        public static Font LoadFont(string sourceFontPath)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(sourceFontPath);
            if (font == null)
            {
                throw new InvalidOperationException($"{sourceFontPath} is missing; a font asset is made from it.");
            }

            return font;
        }

        /// <summary>
        /// A dynamic font asset of <paramref name="font"/>, in memory only, to
        /// read its face or ask which characters it has: the caller destroys
        /// it with <see cref="Destroy"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The font cannot be read as a face.</exception>
        public static TMP_FontAsset Probe(Font font, int samplingPointSize, int padding, int atlasSize)
        {
            var probe = TMP_FontAsset.CreateFontAsset(
                font, samplingPointSize, padding, GlyphRenderMode.SDFAA, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, false);
            if (probe == null)
            {
                throw new InvalidOperationException(
                    $"{AssetDatabase.GetAssetPath(font)} could not be read as a font face; turn on Include Font Data in its import settings.");
            }

            return probe;
        }

        /// <summary>Destroys an asset made in memory, with its atlas and material.</summary>
        public static void Destroy(TMP_FontAsset asset)
        {
            if (asset.atlasTextures != null)
            {
                foreach (var texture in asset.atlasTextures)
                {
                    if (texture != null)
                    {
                        Object.DestroyImmediate(texture);
                    }
                }
            }

            if (asset.material != null)
            {
                Object.DestroyImmediate(asset.material);
            }

            Object.DestroyImmediate(asset);
        }

        /// <summary>The asset <paramref name="spec"/> describes, in memory only.</summary>
        private static TMP_FontAsset Create(StaticFontSpec spec)
        {
            var font = LoadFont(spec.SourceFontPath);
            var asset = Probe(font, spec.SamplingPointSize, spec.Padding, spec.AtlasSize);
            if (!asset.TryAddCharacters(spec.Characters, out var missing, spec.IncludesFontFeatures) || !string.IsNullOrEmpty(missing))
            {
                Destroy(asset);
                throw new InvalidOperationException(
                    $"{spec.SourceFontPath} lacks, or its {spec.AtlasSize} x {spec.AtlasSize} atlas at {spec.SamplingPointSize} points cannot hold, " +
                    $"the characters '{missing}' ({Codes(missing)}). Nothing was written.");
            }

            // Static: the atlas holds the characters added above and never
            // grows, so the font file is not needed at runtime.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            DropPairsOfGlyphsNotHeld(asset);
            if (spec.Face != null)
            {
                asset.faceInfo = spec.Face(asset.faceInfo);
            }

            asset.fallbackFontAssetTable = new List<TMP_FontAsset>(spec.Fallbacks);

            var name = System.IO.Path.GetFileNameWithoutExtension(spec.AssetPath);
            asset.name = name;
            asset.atlasTextures[0].name = $"{name} Atlas";
            asset.material.name = $"{name} Material";
            if (spec.Shader != null)
            {
                asset.material.shader = spec.Shader;
            }

            spec.ApplyLook?.Invoke(asset.material);
            ShaderUtilities.UpdateShaderRatios(asset.material);
            return asset;
        }

        /// <summary>
        /// Removes every kerning pair whose first or second glyph the asset
        /// does not hold, then rebuilds TextMeshPro's pair lookup from the
        /// list, so the two agree.
        /// </summary>
        /// <remarks>
        /// TextMeshPro asks the font engine for the pairs of each newly added
        /// glyph (TMP_FontAsset.UpdateGlyphAdjustmentRecords) and keeps every
        /// record it returns, checking only that the pair is not already
        /// there (AddPairAdjustmentRecords). The engine returns the pairs a
        /// new glyph takes part in with any glyph of the font, so pairs that
        /// name a glyph the asset never holds are kept too. Called once the
        /// asset is static, so the rebuild re-imports nothing, and before it
        /// is renamed, so TextMeshPro's name lookups are left as they were.
        /// </remarks>
        private static void DropPairsOfGlyphsNotHeld(TMP_FontAsset asset)
        {
            var records = asset.fontFeatureTable?.glyphPairAdjustmentRecords;
            if (records == null || records.Count == 0)
            {
                return;
            }

            var held = new HashSet<uint>(asset.glyphTable.Select(glyph => glyph.index));
            var removed = records.RemoveAll(record =>
                !held.Contains(record.firstAdjustmentRecord.glyphIndex) || !held.Contains(record.secondAdjustmentRecord.glyphIndex));
            if (removed > 0)
            {
                asset.ReadFontAssetDefinition();
            }
        }

        /// <summary>Each character of <paramref name="characters"/> as U+ and its hexadecimal code, for a message.</summary>
        public static string Codes(string characters) =>
            string.Join(", ", (characters ?? string.Empty).Select(c => $"U+{(int)c:X4}"));

        private static void Save(TMP_FontAsset asset, string path)
        {
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.SaveAssets();
        }

        /// <summary>True when <paramref name="existing"/> holds what <paramref name="built"/> holds.</summary>
        private static bool IsSame(TMP_FontAsset existing, TMP_FontAsset built, StaticFontSpec spec)
        {
            var existingAtlas = existing.atlasTextures == null || existing.atlasTextures.Length == 0 ? null : existing.atlasTextures[0];
            if (existingAtlas == null || existing.material == null)
            {
                return false;
            }

            if (existing.atlasPadding != built.atlasPadding || existing.atlasWidth != built.atlasWidth || existing.atlasHeight != built.atlasHeight
                || existing.atlasRenderMode != built.atlasRenderMode || existing.atlasPopulationMode != built.atlasPopulationMode
                || !IsSameFace(existing.faceInfo, built.faceInfo))
            {
                return false;
            }

            var existingLetters = existing.characterTable.Select(c => c.unicode).OrderBy(u => u);
            var builtLetters = built.characterTable.Select(c => c.unicode).OrderBy(u => u);
            if (!existingLetters.SequenceEqual(builtLetters))
            {
                return false;
            }

            var existingFallbacks = existing.fallbackFontAssetTable ?? new List<TMP_FontAsset>();
            if (!existingFallbacks.SequenceEqual(built.fallbackFontAssetTable))
            {
                return false;
            }

            if (!PairKeys(existing).SequenceEqual(PairKeys(built)))
            {
                return false;
            }

            var builtAtlas = built.atlasTextures[0];
            if (existingAtlas.width != builtAtlas.width || existingAtlas.height != builtAtlas.height || existingAtlas.format != builtAtlas.format
                || !existingAtlas.GetRawTextureData<byte>().SequenceEqual(builtAtlas.GetRawTextureData<byte>()))
            {
                return false;
            }

            return HasSameLook(existing.material, built.material, spec);
        }

        /// <summary>The face's measures TextMeshPro lays text out by.</summary>
        private static bool IsSameFace(FaceInfo a, FaceInfo b) =>
            Mathf.Approximately(a.pointSize, b.pointSize) && Mathf.Approximately(a.scale, b.scale)
            && Mathf.Approximately(a.lineHeight, b.lineHeight) && Mathf.Approximately(a.ascentLine, b.ascentLine)
            && Mathf.Approximately(a.descentLine, b.descentLine) && Mathf.Approximately(a.capLine, b.capLine)
            && Mathf.Approximately(a.meanLine, b.meanLine) && Mathf.Approximately(a.baseline, b.baseline);

        /// <summary>Every kerning pair, its two glyphs and its four adjustments, in a stable order.</summary>
        private static IEnumerable<string> PairKeys(TMP_FontAsset asset)
        {
            var records = asset.fontFeatureTable?.glyphPairAdjustmentRecords;
            if (records == null)
            {
                return Enumerable.Empty<string>();
            }

            return records
                .Select(record => $"{record.firstAdjustmentRecord.glyphIndex}:{record.secondAdjustmentRecord.glyphIndex}:" +
                                  $"{Values(record.firstAdjustmentRecord.glyphValueRecord)}:{Values(record.secondAdjustmentRecord.glyphValueRecord)}")
                .OrderBy(key => key, StringComparer.Ordinal);

            string Values(GlyphValueRecord value) =>
                $"{value.xPlacement:R},{value.yPlacement:R},{value.xAdvance:R},{value.yAdvance:R}";
        }

        private static bool HasSameLook(Material a, Material b, StaticFontSpec spec)
        {
            if (a.shader != b.shader || !a.shaderKeywords.OrderBy(k => k).SequenceEqual(b.shaderKeywords.OrderBy(k => k)))
            {
                return false;
            }

            foreach (var property in AtlasFloats.Concat(spec.LookFloats))
            {
                if (a.HasProperty(property) != b.HasProperty(property)
                    || (b.HasProperty(property) && !Mathf.Approximately(a.GetFloat(property), b.GetFloat(property))))
                {
                    return false;
                }
            }

            return spec.LookColors.All(property => a.GetColor(property) == b.GetColor(property));
        }

        /// <summary>
        /// Brings <paramref name="existing"/> to <paramref name="built"/>,
        /// keeping its own texture and material sub-assets, so every
        /// reference to the asset and to its material stays.
        /// </summary>
        private static void WriteInto(TMP_FontAsset existing, TMP_FontAsset built, string assetPath)
        {
            var atlas = existing.atlasTextures == null || existing.atlasTextures.Length == 0 ? null : existing.atlasTextures[0];
            var material = existing.material;
            if (atlas == null || material == null)
            {
                throw new InvalidOperationException(
                    $"{assetPath} has lost its atlas or its material. Delete it, and Build UI Art makes it again. Nothing was written.");
            }

            var builtAtlas = built.atlasTextures[0];
            atlas.Reinitialize(builtAtlas.width, builtAtlas.height, builtAtlas.format, false);
            atlas.SetPixelData(builtAtlas.GetRawTextureData<byte>(), 0);
            atlas.Apply(false, false);

            material.shader = built.material.shader;
            material.CopyPropertiesFromMaterial(built.material);
            material.shaderKeywords = built.material.shaderKeywords;
            material.SetTexture(ShaderUtilities.ID_MainTex, atlas);

            var name = existing.name;
            EditorUtility.CopySerialized(built, existing);
            existing.name = name;
            existing.atlasTextures = new[] { atlas };
            existing.material = material;
            existing.ReadFontAssetDefinition();

            EditorUtility.SetDirty(atlas);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
        }
    }
}
