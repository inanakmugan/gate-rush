using System;
using System.IO;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Reads a PNG's size without decoding it, and only once the file is
    /// complete: Unity writes a screenshot some time after it is asked for,
    /// so a half-written file must not count as saved. Plain System.IO.
    /// </summary>
    public static class PngFile
    {
        // The signature (8), the IHDR chunk's length and type (8), then width
        // and height, big-endian.
        private const int WidthOffset = 16;
        private const int HeightOffset = 20;
        private const int HeaderLength = 24;

        // The last chunk: length 0, "IEND" and its fixed checksum.
        private const int EndChunkLength = 12;

        private static ReadOnlySpan<byte> Signature => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private static ReadOnlySpan<byte> EndChunk => new byte[] { 0, 0, 0, 0, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 };

        /// <summary>The size of the complete PNG at <paramref name="path"/>; false while it is missing, locked, cut off or no PNG.</summary>
        public static bool TryReadSize(string path, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                return File.Exists(path) && TryReadSize(File.ReadAllBytes(path), out width, out height);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>The size of the complete PNG in <paramref name="bytes"/>; false when it is cut off or no PNG.</summary>
        public static bool TryReadSize(byte[] bytes, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (bytes == null || bytes.Length < HeaderLength + EndChunkLength
                || !bytes.AsSpan(0, Signature.Length).SequenceEqual(Signature)
                || !bytes.AsSpan(bytes.Length - EndChunkLength).SequenceEqual(EndChunk))
            {
                return false;
            }

            width = ReadInt(bytes, WidthOffset);
            height = ReadInt(bytes, HeightOffset);
            return true;
        }

        private static int ReadInt(byte[] bytes, int offset) =>
            (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
    }
}
