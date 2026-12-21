using System;
using System.IO;
using GateRush.Capture.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>Capture All Screens counts a shot as saved only once its PNG is complete; its size is read from the header.</summary>
    public sealed class PngFileTests
    {
        // A complete 1x1 PNG.
        private const string OnePixel =
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

        [Test]
        public void TryReadSize_CompletePng_ReadsBigEndianSize()
        {
            var bytes = Convert.FromBase64String(OnePixel);

            // 1080x1920 in the header; the check reads the header, not the pixels.
            bytes[18] = 0x04;
            bytes[19] = 0x38;
            bytes[22] = 0x07;
            bytes[23] = 0x80;
            var isRead = PngFile.TryReadSize(bytes, out var width, out var height);

            Assert.IsTrue(isRead);
            Assert.AreEqual(1080, width);
            Assert.AreEqual(1920, height);
        }

        [Test]
        public void TryReadSize_CutOff_IsFalse()
        {
            var bytes = Convert.FromBase64String(OnePixel);
            var cut = new byte[bytes.Length - 1];
            Array.Copy(bytes, cut, cut.Length);

            var isRead = PngFile.TryReadSize(cut, out _, out _);

            Assert.IsFalse(isRead);
        }

        [Test]
        public void TryReadSize_NoSignatureOrEmpty_IsFalse()
        {
            var bytes = Convert.FromBase64String(OnePixel);
            bytes[0] = 0;

            var isUnsignedRead = PngFile.TryReadSize(bytes, out _, out _);
            var isEmptyRead = PngFile.TryReadSize(Array.Empty<byte>(), out _, out _);

            Assert.IsFalse(isUnsignedRead);
            Assert.IsFalse(isEmptyRead);
        }

        [Test]
        public void TryReadSize_MissingFile_IsFalse()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png");

            var isRead = PngFile.TryReadSize(path, out _, out _);

            Assert.IsFalse(isRead);
        }
    }
}
