using System;
using System.Collections.Generic;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Writes the sizes of a web build into a <see cref="NumberReport"/>
    /// (Module 52): the whole folder, every file in it, and the largest
    /// assets inside.
    /// </summary>
    public static class BuildSizesReport
    {
        /// <summary>The section of the sums.</summary>
        public const string TotalsSection = "totals";

        /// <summary>The section with every output file.</summary>
        public const string FilesSection = "output files, bytes on disk";

        /// <summary>The section with the largest assets.</summary>
        public const string AssetsSection = "largest assets, bytes before compression";

        /// <summary>The name the content without a source asset goes by.</summary>
        public const string NoSource = "(made by Unity, no source asset)";

        /// <summary>
        /// Adds the three sections.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <param name="files">Every output file, its path from the build's folder and its size.</param>
        /// <param name="unityTotal">The total size Unity's own build report gives.</param>
        /// <param name="packed">Every packed object, its source asset's path, null or empty for none, and its size.</param>
        /// <param name="largestCount">How many assets to list.</param>
        public static void Add(
            NumberReport report, IReadOnlyList<KeyValuePair<string, long>> files, long unityTotal,
            IEnumerable<KeyValuePair<string, long>> packed, int largestCount)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var total = 0L;
            foreach (var file in files)
            {
                total += file.Value;
            }

            report.AddSection(TotalsSection);
            report.AddNumber("all output files, bytes", total);
            report.AddNumber("the build report's own total, bytes", unityTotal);

            report.AddSection(FilesSection);
            foreach (var file in BySize(files))
            {
                report.AddNumber(file.Key, file.Value);
            }

            report.AddSection(AssetsSection);
            var assets = Largest(packed, largestCount);
            foreach (var asset in assets)
            {
                report.AddNumber(asset.Key, asset.Value);
            }

            if (assets.Count == 0)
            {
                report.AddNote("The build report lists no asset: Unity fills this in only when it packs the data anew.");
            }
        }

        /// <summary>
        /// The <paramref name="count"/> largest source assets of
        /// <paramref name="packed"/>, the parts of one asset added up, the
        /// largest first and equal ones by path.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, long>> Largest(IEnumerable<KeyValuePair<string, long>> packed, int count)
        {
            if (packed == null)
            {
                throw new ArgumentNullException(nameof(packed));
            }

            var sums = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var part in packed)
            {
                var path = string.IsNullOrEmpty(part.Key) ? NoSource : part.Key;
                sums.TryGetValue(path, out var sum);
                sums[path] = sum + part.Value;
            }

            var sorted = BySize(sums);
            return sorted.Count > count ? sorted.GetRange(0, count) : sorted;
        }

        private static List<KeyValuePair<string, long>> BySize(IEnumerable<KeyValuePair<string, long>> sizes)
        {
            var sorted = new List<KeyValuePair<string, long>>(sizes);
            sorted.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
            return sorted;
        }
    }
}
