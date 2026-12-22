using System;
using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// The Home logo's font (Module 50): a static TextMeshPro font asset of
    /// Fredoka Bold holding only the logo's letters, sampled large with a
    /// padding wide enough for the logo's thick outline and its drop, and its
    /// own material: the outline and the underlay drop in one blue, the same
    /// in every theme. <i>Build UI Art</i> writes it; the UI builder sets the
    /// two lines with it. Every measure is in units of the 1080 x 1920
    /// reference canvas.
    /// </summary>
    /// <remarks>
    /// <para><b>The outline grows inward too.</b> TMP's outline is centred on
    /// the face's edge, so half of it covers the letters. The face is dilated
    /// by as much (<see cref="MaterialLook.FaceDilate"/> equals
    /// <see cref="MaterialLook.OutlineWidth"/>), which moves its edge out by
    /// what the outline covers: the strokes keep the font's own weight and
    /// the outline lies wholly outside them.</para>
    /// <para><b>The padding.</b> TMP measures every material value in
    /// shares of the atlas padding: a dilate or a half outline of 1 moves an
    /// edge by the padding in atlas pixels. The underlay's share of that
    /// range is what is left after the face's dilate and TMP's bold weight,
    /// which TMP subtracts whether or not the text is bold. So the padding is
    /// the outline's reach and the drop together, in atlas pixels, divided by
    /// what the weight leaves (<see cref="PaddingFor"/>).</para>
    /// <para>Compared before writing: an asset that already holds the same
    /// letters, atlas and material is left untouched. One that differs is
    /// written in place, its texture and material sub-assets kept, so the
    /// prefabs' references to it stay.</para>
    /// </remarks>
    public static class LogoFont
    {
        /// <summary>Where the font asset is written.</summary>
        public const string AssetPath = "Assets/Art/Fonts/Fredoka-Bold SDF Logo.asset";

        /// <summary>The font it is made from.</summary>
        public const string SourceFontPath = "Assets/ThirdParty/Fonts/Fredoka/Fredoka-Bold.ttf";

        /// <summary>The logo's lines, top to bottom.</summary>
        public static readonly IReadOnlyList<string> Lines = Array.AsReadOnly(new[] { "GATE", "RUSH" });

        /// <summary>The size the glyphs are sampled at, in points.</summary>
        public const int SamplingPointSize = 96;

        /// <summary>The atlas's side, in pixels: the logo's few letters fit one small atlas.</summary>
        public const int AtlasSize = 512;

        /// <summary>The height of a capital on the canvas.</summary>
        public const float CapHeight = 140f;

        /// <summary>From one line's baseline to the next's.</summary>
        public const float LineDistance = 170f;

        /// <summary>The logo's top, the outline's, below the Home page's top on the reference canvas.</summary>
        public const float LogoTop = 314f;

        /// <summary>How far the outline reaches outside the letters.</summary>
        public const float OutlineReach = 16f;

        /// <summary>How far below the outline its drop falls.</summary>
        public const float DropDistance = 14f;

        /// <summary>The outline's and the drop's colour, the same in every theme.</summary>
        public const string OutlineColorHex = "#1D3E96";

        /// <summary>The first line's colour at its capitals' top.</summary>
        public const string FirstLineTopHex = "#FFFFFF";

        /// <summary>The first line's colour at its baseline.</summary>
        public const string FirstLineBottomHex = "#CFE4FF";

        /// <summary>The second line's colour at its capitals' top.</summary>
        public const string SecondLineTopHex = "#FFE884";

        /// <summary>The second line's colour at its baseline.</summary>
        public const string SecondLineBottomHex = "#FFB017";

        // The atlas pixels kept clear beyond the farthest reach, so the
        // anti-aliased edge of the drop never meets the padding's end.
        private const int AntiAliasMarginPixels = 1;

        // TMP divides the larger of its normal and bold style weights by
        // this to reach a share of the padding (TMP_ShaderUtilities).
        private const float StyleWeightDivisor = 4f;

        private const string OutlineColorProperty = "_OutlineColor";
        private const string OutlineWidthProperty = "_OutlineWidth";
        private const string FaceDilateProperty = "_FaceDilate";
        private const string UnderlayColorProperty = "_UnderlayColor";
        private const string UnderlayOffsetXProperty = "_UnderlayOffsetX";
        private const string UnderlayOffsetYProperty = "_UnderlayOffsetY";
        private const string UnderlayDilateProperty = "_UnderlayDilate";
        private const string UnderlaySoftnessProperty = "_UnderlaySoftness";
        private const string OutlineKeyword = "OUTLINE_ON";
        private const string UnderlayKeyword = "UNDERLAY_ON";

        /// <summary>Every character of <see cref="Lines"/>, once each, in the order they first appear.</summary>
        public static string Characters => new string(string.Concat(Lines).Distinct().ToArray());

        /// <summary>
        /// The font size whose capitals stand <see cref="CapHeight"/> tall, for
        /// a face whose cap line is <paramref name="capLine"/> at
        /// <paramref name="pointSize"/>.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">A measure is not positive.</exception>
        public static float FontSize(float capLine, float pointSize)
        {
            if (!(capLine > 0f) || !(pointSize > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(capLine), $"The cap line {capLine} and the point size {pointSize} must be positive.");
            }

            return CapHeight * pointSize / capLine;
        }

        /// <summary>
        /// The padding, in atlas pixels, that holds the outline's reach and
        /// the drop for a logo drawn at <paramref name="fontSize"/> from glyphs
        /// sampled at <see cref="SamplingPointSize"/>, where TMP's style weight
        /// takes <paramref name="weightShare"/> of the range.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="weightShare"/> leaves no range.</exception>
        public static int PaddingFor(float fontSize, float weightShare)
        {
            if (!(weightShare >= 0f && weightShare < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(weightShare), weightShare, "The style weight must leave part of the range.");
            }

            var atlasPerUnit = SamplingPointSize / fontSize;
            var reach = (OutlineReach + DropDistance) * atlasPerUnit;
            return Mathf.CeilToInt(reach / (1f - weightShare)) + AntiAliasMarginPixels;
        }

        /// <summary>The share of the padding TMP's style weight takes for a font asset with these styles.</summary>
        public static float WeightShare(float normalStyle, float boldStyle) => Mathf.Max(normalStyle, boldStyle) / StyleWeightDivisor;

        /// <summary>
        /// The colours to give a line's two gradient rows so its capitals'
        /// top shows <paramref name="top"/> and its baseline
        /// <paramref name="bottom"/>: TMP spreads a vertex gradient over the
        /// glyph's quad, which reaches <paramref name="quadPadding"/> beyond
        /// the capitals of <paramref name="capHeight"/> at each end, so the
        /// colours are carried that far beyond them, each channel kept within
        /// 0 and 1 as a vertex colour holds it.
        /// </summary>
        public static (Color top, Color bottom) GradientStops(Color top, Color bottom, float capHeight, float quadPadding)
        {
            var share = quadPadding / (capHeight + 2f * quadPadding);
            var reach = share / (1f - 2f * share);
            var step = bottom - top;
            var quadTop = top - step * reach;
            var quadBottom = bottom + step * reach;
            return (Clamp(quadTop), Clamp(quadBottom));

            Color Clamp(Color c) => new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), Mathf.Clamp01(c.a));
        }

        /// <summary>
        /// Makes the font asset at <paramref name="assetPath"/>, or brings the
        /// one there to what it should hold. Returns whether it was written.
        /// </summary>
        /// <exception cref="InvalidOperationException">The source font is missing, a letter is not in it, or the asset at the path is not a whole font asset; nothing was written.</exception>
        public static UiArtImport.Outcome Build(string assetPath)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font == null)
            {
                throw new InvalidOperationException($"{SourceFontPath} is missing; the logo's font is made from it.");
            }

            var built = Create(font);
            try
            {
                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                if (existing == null)
                {
                    if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                    {
                        throw new InvalidOperationException($"{assetPath} is not a font asset. Nothing was written.");
                    }

                    Save(built, assetPath);
                    built = null;
                    return UiArtImport.Outcome.Written;
                }

                if (IsSame(existing, built))
                {
                    return UiArtImport.Outcome.Unchanged;
                }

                WriteInto(existing, built);
                return UiArtImport.Outcome.Written;
            }
            finally
            {
                if (built != null)
                {
                    DestroyCreated(built);
                }
            }
        }

        /// <summary>A static font asset of the logo's letters, its material set, in memory only.</summary>
        private static TMP_FontAsset Create(Font font)
        {
            // The face's measures do not depend on the padding, so a first
            // asset made at any padding gives the cap line the padding needs.
            var probe = TMP_FontAsset.CreateFontAsset(
                font, SamplingPointSize, AntiAliasMarginPixels, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (probe == null)
            {
                throw new InvalidOperationException($"{SourceFontPath} could not be read as a font face; turn on Include Font Data in its import settings.");
            }

            var face = probe.faceInfo;
            var weightShare = WeightShare(probe.normalStyle, probe.boldStyle);
            DestroyCreated(probe);

            var fontSize = FontSize(face.capLine, face.pointSize);
            var padding = PaddingFor(fontSize, weightShare);
            var asset = TMP_FontAsset.CreateFontAsset(
                font, SamplingPointSize, padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (!asset.TryAddCharacters(Characters, out var missing) || !string.IsNullOrEmpty(missing))
            {
                DestroyCreated(asset);
                throw new InvalidOperationException($"{SourceFontPath} lacks the logo's characters '{missing}'. Nothing was written.");
            }

            // Static: the atlas holds the letters added above and never grows,
            // so the source font is not needed at runtime.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            var name = System.IO.Path.GetFileNameWithoutExtension(AssetPath);
            asset.name = name;
            asset.atlasTextures[0].name = $"{name} Atlas";
            asset.material.name = $"{name} Material";

            var look = MaterialLook.Of(padding, fontSize, weightShare);
            ApplyLook(asset.material, look);
            return asset;
        }

        private static void ApplyLook(Material material, MaterialLook look)
        {
            var blue = ParseColor(OutlineColorHex);
            material.SetColor(OutlineColorProperty, blue);
            material.SetFloat(OutlineWidthProperty, look.OutlineWidth);
            material.SetFloat(FaceDilateProperty, look.FaceDilate);
            material.SetColor(UnderlayColorProperty, blue);
            material.SetFloat(UnderlayOffsetXProperty, 0f);
            material.SetFloat(UnderlayOffsetYProperty, look.UnderlayOffsetY);
            material.SetFloat(UnderlayDilateProperty, look.UnderlayDilate);
            material.SetFloat(UnderlaySoftnessProperty, 0f);
            material.EnableKeyword(OutlineKeyword);
            material.EnableKeyword(UnderlayKeyword);
            ShaderUtilities.UpdateShaderRatios(material);
        }

        private static void Save(TMP_FontAsset asset, string path)
        {
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.SaveAssets();
        }

        /// <summary>True when <paramref name="existing"/> holds what <paramref name="built"/> holds: the settings, the letters, the atlas's bytes and the material's look.</summary>
        private static bool IsSame(TMP_FontAsset existing, TMP_FontAsset built)
        {
            var existingAtlas = existing.atlasTextures == null || existing.atlasTextures.Length == 0 ? null : existing.atlasTextures[0];
            if (existingAtlas == null || existing.material == null)
            {
                return false;
            }

            if (existing.atlasPadding != built.atlasPadding || existing.atlasWidth != built.atlasWidth || existing.atlasHeight != built.atlasHeight
                || existing.atlasRenderMode != built.atlasRenderMode || existing.atlasPopulationMode != built.atlasPopulationMode
                || !Mathf.Approximately(existing.faceInfo.pointSize, built.faceInfo.pointSize))
            {
                return false;
            }

            var existingLetters = existing.characterTable.Select(c => c.unicode).OrderBy(u => u);
            var builtLetters = built.characterTable.Select(c => c.unicode).OrderBy(u => u);
            if (!existingLetters.SequenceEqual(builtLetters))
            {
                return false;
            }

            var builtAtlas = built.atlasTextures[0];
            if (existingAtlas.width != builtAtlas.width || existingAtlas.height != builtAtlas.height || existingAtlas.format != builtAtlas.format
                || !existingAtlas.GetRawTextureData<byte>().SequenceEqual(builtAtlas.GetRawTextureData<byte>()))
            {
                return false;
            }

            return HasSameLook(existing.material, built.material);
        }

        private static bool HasSameLook(Material a, Material b)
        {
            if (a.shader != b.shader || !a.shaderKeywords.OrderBy(k => k).SequenceEqual(b.shaderKeywords.OrderBy(k => k)))
            {
                return false;
            }

            foreach (var property in new[]
                     {
                         OutlineWidthProperty, FaceDilateProperty, UnderlayOffsetXProperty, UnderlayOffsetYProperty, UnderlayDilateProperty,
                         UnderlaySoftnessProperty,
                     })
            {
                if (!Mathf.Approximately(a.GetFloat(property), b.GetFloat(property)))
                {
                    return false;
                }
            }

            return a.GetColor(OutlineColorProperty) == b.GetColor(OutlineColorProperty) && a.GetColor(UnderlayColorProperty) == b.GetColor(UnderlayColorProperty);
        }

        /// <summary>
        /// Brings <paramref name="existing"/> to <paramref name="built"/>,
        /// keeping its own texture and material sub-assets, so every
        /// reference to the asset and to its material stays.
        /// </summary>
        private static void WriteInto(TMP_FontAsset existing, TMP_FontAsset built)
        {
            var atlas = existing.atlasTextures == null || existing.atlasTextures.Length == 0 ? null : existing.atlasTextures[0];
            var material = existing.material;
            if (atlas == null || material == null)
            {
                throw new InvalidOperationException(
                    $"{AssetPath} has lost its atlas or its material. Delete it, and Build UI Art makes it again. Nothing was written.");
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

        private static void DestroyCreated(TMP_FontAsset asset)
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

        private static Color ParseColor(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var color))
            {
                throw new InvalidOperationException($"'{hex}' is not a colour.");
            }

            return color;
        }

        /// <summary>
        /// The logo material's values, in TMP's shares of the padding, for a
        /// logo drawn at a font size from glyphs sampled with a padding.
        /// </summary>
        public readonly struct MaterialLook
        {
            private MaterialLook(float outlineWidth, float faceDilate, float underlayDilate, float underlayOffsetY)
            {
                OutlineWidth = outlineWidth;
                FaceDilate = faceDilate;
                UnderlayDilate = underlayDilate;
                UnderlayOffsetY = underlayOffsetY;
            }

            /// <summary>The outline's width: half of it on each side of the dilated edge.</summary>
            public float OutlineWidth { get; }

            /// <summary>The face's dilate: as much as the outline covers inside it, so the strokes keep their weight.</summary>
            public float FaceDilate { get; }

            /// <summary>The drop's dilate, so it covers the face and the outline.</summary>
            public float UnderlayDilate { get; }

            /// <summary>The drop's offset; negative is down.</summary>
            public float UnderlayOffsetY { get; }

            /// <summary>
            /// The values for <paramref name="padding"/> atlas pixels, glyphs
            /// drawn at <paramref name="fontSize"/>, and TMP's style weight
            /// taking <paramref name="weightShare"/>. In TMP's shader a face
            /// dilate or a half outline of 1 moves an edge by the padding; the
            /// drop's values are scaled by what the face's dilate and the
            /// weight leave of it (ScaleRatioC).
            /// </summary>
            public static MaterialLook Of(int padding, float fontSize, float weightShare)
            {
                var atlasPerUnit = SamplingPointSize / fontSize;
                var reach = OutlineReach * atlasPerUnit;
                var drop = DropDistance * atlasPerUnit;

                // The outline reaches its half beyond the dilated edge, which
                // is itself moved out by the dilate: half and half.
                var outline = reach / (2f * padding);
                var dilate = outline;

                // What ScaleRatioC leaves of the padding for the drop, in
                // atlas pixels, while its offset and dilate stay within 1.
                var dropRange = padding * (1f - weightShare - dilate);
                var underlayDilate = (reach - dilate * padding) / dropRange;
                var offset = -drop / dropRange;
                return new MaterialLook(outline, dilate, underlayDilate, offset);
            }
        }
    }
}
