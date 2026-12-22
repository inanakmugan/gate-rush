using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// Writes one of Module 50's painted images as a sprite asset: the PNG
    /// only when its bytes differ from the file's, and the import settings
    /// only where one differs, so writing the same image twice changes
    /// nothing the second time.
    /// </summary>
    public static class UiArtImport
    {
        /// <summary>What writing one image did.</summary>
        public enum Outcome
        {
            /// <summary>The bytes and the settings were already right.</summary>
            Unchanged,

            /// <summary>The PNG was written.</summary>
            Written,

            /// <summary>Only the import settings changed.</summary>
            Reimported
        }

        /// <summary>
        /// Writes <paramref name="image"/> to <paramref name="path"/> and brings
        /// its importer to a sprite of <paramref name="pixelsPerUnit"/>, the
        /// image's border, no mipmaps, bilinear, clamped, uncompressed, sRGB, at
        /// most <paramref name="maxSize"/>, with a full-rect mesh so it can be
        /// drawn sliced.
        /// </summary>
        public static Outcome Write(string path, ArtImage image, float pixelsPerUnit, int maxSize)
        {
            var bytes = ArtPainter.EncodePng(image);
            var isWritten = !File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes);
            if (isWritten)
            {
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var isReimported = ApplyImportSettings(path, image.Border, pixelsPerUnit, maxSize);
            return isWritten ? Outcome.Written : isReimported ? Outcome.Reimported : Outcome.Unchanged;
        }

        /// <summary>Creates <paramref name="folder"/> and every missing folder above it.</summary>
        /// <exception cref="ArgumentException"><paramref name="folder"/> is not under Assets.</exception>
        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            if (slash <= 0)
            {
                throw new ArgumentException($"{folder} is not a folder under Assets.", nameof(folder));
            }

            var parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        private static bool ApplyImportSettings(string path, Vector4 border, float pixelsPerUnit, int maxSize)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            var isChanged = false;
            isChanged |= Apply(settings.textureType, TextureImporterType.Sprite, v => settings.textureType = v);
            isChanged |= Apply(settings.spriteMode, (int)SpriteImportMode.Single, v => settings.spriteMode = v);
            isChanged |= Apply(settings.spritePixelsPerUnit, pixelsPerUnit, v => settings.spritePixelsPerUnit = v);
            isChanged |= Apply(settings.spriteAlignment, (int)SpriteAlignment.Center, v => settings.spriteAlignment = v);
            isChanged |= Apply(settings.spriteBorder, border, v => settings.spriteBorder = v);
            isChanged |= Apply(settings.spriteMeshType, SpriteMeshType.FullRect, v => settings.spriteMeshType = v);
            isChanged |= Apply(settings.spriteGenerateFallbackPhysicsShape, false, v => settings.spriteGenerateFallbackPhysicsShape = v);
            isChanged |= Apply(settings.mipmapEnabled, false, v => settings.mipmapEnabled = v);
            isChanged |= Apply(settings.filterMode, FilterMode.Bilinear, v => settings.filterMode = v);
            isChanged |= Apply(settings.wrapMode, TextureWrapMode.Clamp, v => settings.wrapMode = v);
            isChanged |= Apply(settings.alphaSource, TextureImporterAlphaSource.FromInput, v => settings.alphaSource = v);
            isChanged |= Apply(settings.alphaIsTransparency, true, v => settings.alphaIsTransparency = v);
            isChanged |= Apply(settings.sRGBTexture, true, v => settings.sRGBTexture = v);
            isChanged |= Apply(settings.readable, false, v => settings.readable = v);
            isChanged |= Apply(settings.npotScale, TextureImporterNPOTScale.None, v => settings.npotScale = v);

            if (isChanged)
            {
                importer.SetTextureSettings(settings);
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                isChanged = true;
            }

            if (importer.maxTextureSize != maxSize)
            {
                importer.maxTextureSize = maxSize;
                isChanged = true;
            }

            if (isChanged)
            {
                importer.SaveAndReimport();
            }

            return isChanged;
        }

        private static bool Apply<T>(T current, T desired, Action<T> set)
        {
            if (EqualityComparer<T>.Default.Equals(current, desired))
            {
                return false;
            }

            set(desired);
            return true;
        }
    }
}
