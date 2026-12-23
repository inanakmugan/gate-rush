using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.Editor;
using UnityEditor;

namespace GateRush.UI.Editor
{
    /// <summary>One sprite atlas as it should be: where it is, what it packs and how its pages are stored.</summary>
    public sealed class AtlasPlan
    {
        /// <summary>Takes the plan as given.</summary>
        /// <param name="name">What the atlas is called in the command's report.</param>
        /// <param name="path">The atlas file, a <c>.spriteatlasv2</c> under Assets.</param>
        /// <param name="packables">The textures and folders it packs, as asset paths.</param>
        /// <param name="maxPageSize">The longest side of a page, in pixels.</param>
        /// <param name="isCompressed">Whether its pages are compressed.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public AtlasPlan(string name, string path, IReadOnlyList<string> packables, int maxPageSize, bool isCompressed)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Packables = packables ?? throw new ArgumentNullException(nameof(packables));
            MaxPageSize = maxPageSize;
            IsCompressed = isCompressed;
        }

        /// <summary>What the atlas is called in the command's report.</summary>
        public string Name { get; }

        /// <summary>The atlas file.</summary>
        public string Path { get; }

        /// <summary>The textures and folders it packs, as asset paths.</summary>
        public IReadOnlyList<string> Packables { get; }

        /// <summary>The longest side of a page, in pixels.</summary>
        public int MaxPageSize { get; }

        /// <summary>Whether its pages are compressed.</summary>
        public bool IsCompressed { get; }

        /// <summary>The format of its pages in the web build: DXT5, which keeps a smooth alpha, or none.</summary>
        public TextureImporterFormat WebFormat => IsCompressed ? TextureImporterFormat.DXT5 : TextureImporterFormat.RGBA32;

        /// <summary>The compression on every platform without a format of its own.</summary>
        public TextureImporterCompression Compression =>
            IsCompressed ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
    }

    /// <summary>
    /// Which sprite is packed in which atlas (Module 53), as data:
    /// <see cref="WebBuildSettings"/> makes the atlases so, and the tests read
    /// the same lists.
    /// </summary>
    /// <remarks>
    /// Split by content. The painted pictures compress without a visible loss
    /// and are most of the pixels; the ramps of the interface and the board
    /// would show bands, so they are not compressed.
    /// </remarks>
    public static class ArtAtlases
    {
        /// <summary>The interface's ramps and panels and its line icons.</summary>
        public const string InterfacePath = "Assets/Art/UI.spriteatlasv2";

        /// <summary>The avatars and the painted icons.</summary>
        public const string PicturesPath = "Assets/Art/Pictures.spriteatlasv2";

        /// <summary>The board's generated sprites.</summary>
        public const string BoardPath = "Assets/Art/Board.spriteatlasv2";

        /// <summary>Pixels between two sprites of a page. Unity repeats a sprite's edge into them, so tiles that touch on the board show no seam.</summary>
        public const int Padding = 4;

        /// <summary>The longest side of an uncompressed page.</summary>
        public const int RampPageSize = 1024;

        /// <summary>The longest side of a compressed page: the pictures are 256 pixels wide, and a 1024 page holds only nine of them.</summary>
        public const int PicturePageSize = 2048;

        private const string PngPattern = "*.png";

        /// <summary>
        /// The generated sprites that stay textures of their own: the two
        /// largest, drawn once for each shutter or elevator. With them the
        /// others would no longer fit one page.
        /// </summary>
        public static IReadOnlyList<ArtSprite> LeftOutOfBoard { get; } =
            Array.AsReadOnly(new[] { ArtSprite.ShutterRim, ArtSprite.ElevatorRim });

        /// <summary>The line icons the interface atlas packs beside the drawn shapes.</summary>
        public static IReadOnlyList<string> LineIcons { get; } = Array.AsReadOnly(new[]
        {
            "Assets/ThirdParty/Kenney/GameIcons/cross.png",
            "Assets/ThirdParty/Kenney/GameIcons/plus.png",
            "Assets/ThirdParty/Kenney/GameIcons/home.png",
            "Assets/ThirdParty/Kenney/GameIcons/checkmark.png",
        });

        /// <summary>The painted icons: every PNG directly in the interface's sprite folder, by path.</summary>
        public static IReadOnlyList<string> PaintedIcons() => PngsIn(InterfaceArtImportRules.SpriteFolder);

        /// <summary>Every picture of the compressed atlas: the painted icons and the avatars.</summary>
        public static IReadOnlyList<string> Pictures() =>
            PaintedIcons().Concat(PngsIn(InterfaceArtImportRules.AvatarFolder)).ToList();

        /// <summary>The generated sprites the board atlas packs, by path.</summary>
        public static IReadOnlyList<string> BoardSprites() =>
            ArtPainter.All.Where(sprite => !LeftOutOfBoard.Contains(sprite)).Select(ArtGenerator.PathOf).ToList();

        /// <summary>
        /// The three atlases. The interface's comes first: it gives up the
        /// pictures before the second one takes them, so no sprite is ever in
        /// two atlases.
        /// </summary>
        public static IReadOnlyList<AtlasPlan> All() => new[]
        {
            new AtlasPlan("interface atlas", InterfacePath,
                LineIcons.Append(UiArtCommand.ShapesFolder).ToList(), RampPageSize, false),
            // The icons one by one: their folder holds the shapes' folder.
            new AtlasPlan("pictures atlas", PicturesPath,
                PaintedIcons().Append(InterfaceArtImportRules.AvatarFolder).ToList(), PicturePageSize, true),
            new AtlasPlan("board atlas", BoardPath, BoardSprites(), RampPageSize, false),
        };

        private static IReadOnlyList<string> PngsIn(string folder) =>
            Directory.GetFiles(folder, PngPattern)
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
    }
}
