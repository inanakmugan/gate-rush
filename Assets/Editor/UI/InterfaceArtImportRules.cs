using System;
using System.Collections.Generic;
using UnityEngine;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// How the interface art of Module 45 (D77) is imported, as data: the
    /// three folders — the sprites, the paintings and, since the Module 45
    /// follow-up, the avatars — their largest texture size, the pixels per
    /// unit the builder's slice multipliers assume, and no 9-slice border:
    /// the sliced shapes are baked by Build UI Art with their own borders.
    /// <see cref="InterfaceArtImporter"/> applies it on import, so no one
    /// sets these by hand.
    /// </summary>
    /// <remarks>
    /// Only PNG files directly in one of the three folders have a rule; a
    /// subfolder, another folder or another file type is left alone.
    /// </remarks>
    public static class InterfaceArtImportRules
    {
        /// <summary>The interface's sprites: buttons, frames and full-colour icons.</summary>
        public const string SpriteFolder = "Assets/Art/Sprites/UI";

        /// <summary>The front end's painted backgrounds.</summary>
        public const string BackgroundFolder = "Assets/Art/Backgrounds";

        /// <summary>The avatars a player chooses from, one disc per avatar id.</summary>
        public const string AvatarFolder = "Assets/Art/Sprites/Avatars";

        /// <summary>The largest size an interface sprite is imported at.</summary>
        public const int SpriteMaxSize = 512;

        /// <summary>The largest size a background is imported at: the paintings are 1024 by 1536.</summary>
        public const int BackgroundMaxSize = 2048;

        /// <summary>The largest size an avatar is imported at: the discs are 256 by 256.</summary>
        public const int AvatarMaxSize = 256;

        /// <summary>
        /// Pixels per unit for every folder: Unity's default, set explicitly
        /// because every Pixels Per Unit Multiplier the UI builder uses assumes
        /// it.
        /// </summary>
        public const float PixelsPerUnit = 100f;

        private const string PngExtension = ".png";

        /// <summary>
        /// The rule for <paramref name="assetPath"/>: false unless it is a PNG
        /// directly in <see cref="SpriteFolder"/>, <see cref="BackgroundFolder"/>
        /// or <see cref="AvatarFolder"/>.
        /// </summary>
        public static bool TryGetRule(string assetPath, out ImportRule rule)
        {
            rule = default;
            if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(PngExtension, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var slash = assetPath.LastIndexOf('/');
            if (slash < 0)
            {
                return false;
            }

            var folder = assetPath.Substring(0, slash);
            if (string.Equals(folder, SpriteFolder, StringComparison.Ordinal))
            {
                rule = new ImportRule(SpriteMaxSize, Vector4.zero);
                return true;
            }

            if (string.Equals(folder, BackgroundFolder, StringComparison.Ordinal))
            {
                rule = new ImportRule(BackgroundMaxSize, Vector4.zero);
                return true;
            }

            if (string.Equals(folder, AvatarFolder, StringComparison.Ordinal))
            {
                rule = new ImportRule(AvatarMaxSize, Vector4.zero);
                return true;
            }

            return false;
        }

        /// <summary>What one file is imported with: its largest size and its border (zero for none).</summary>
        public readonly struct ImportRule
        {
            public ImportRule(int maxSize, Vector4 border)
            {
                MaxSize = maxSize;
                Border = border;
            }

            public int MaxSize { get; }
            public Vector4 Border { get; }
        }
    }
}
