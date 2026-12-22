using System;
using System.IO;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The output folders of Gate Rush > Dev > Capture All Screens. Before a run
    /// writes anything, &lt;screens&gt;/previous is emptied of its images and
    /// index, the images and index of &lt;screens&gt;/latest move into it, and
    /// latest is ready for the new run, so at most two runs are kept.
    /// </summary>
    /// <remarks>
    /// The guard: files are deleted only directly inside
    /// &lt;screens&gt;/previous, only .png and .txt files, never in a
    /// subfolder, never through a ".." path or a folder that is a link to
    /// somewhere else. Plain System.IO.
    /// </remarks>
    public static class CaptureFolders
    {
        /// <summary>The folder of the run being written.</summary>
        public const string LatestName = "latest";

        /// <summary>The folder of the run before it.</summary>
        public const string PreviousName = "previous";

        private const string PngExtension = ".png";
        private const string TextExtension = ".txt";
        private const string ParentSegment = "..";

        /// <summary>&lt;screens&gt;/latest.</summary>
        public static string LatestOf(string screensRoot) => Path.Combine(screensRoot, LatestName);

        /// <summary>&lt;screens&gt;/previous.</summary>
        public static string PreviousOf(string screensRoot) => Path.Combine(screensRoot, PreviousName);

        /// <summary>Whether <paramref name="path"/> is a file this tool writes, and so may move or delete: .png or .txt, any case.</summary>
        public static bool IsCaptureFile(string path)
        {
            var extension = Path.GetExtension(path ?? string.Empty);
            return string.Equals(extension, PngExtension, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(extension, TextExtension, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Whether <paramref name="folder"/> is exactly
        /// &lt;<paramref name="screensRoot"/>&gt;/previous: both rooted, no
        /// ".." segment in either, the same full path once resolved, and not a
        /// link when it exists.
        /// </summary>
        public static bool IsPreviousFolder(string screensRoot, string folder)
        {
            if (string.IsNullOrWhiteSpace(screensRoot) || string.IsNullOrWhiteSpace(folder)
                || !Path.IsPathRooted(screensRoot) || !Path.IsPathRooted(folder)
                || HasParentSegment(screensRoot) || HasParentSegment(folder))
            {
                return false;
            }

            string wanted;
            string given;
            try
            {
                wanted = Normalized(PreviousOf(screensRoot));
                given = Normalized(folder);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is NotSupportedException
                                              || exception is PathTooLongException || exception is System.Security.SecurityException)
            {
                return false;
            }

            if (!string.Equals(wanted, given, PathComparison))
            {
                return false;
            }

            return !IsLink(given);
        }

        /// <summary>
        /// Deletes the .png and .txt files directly inside
        /// <paramref name="folder"/>, which must be
        /// &lt;<paramref name="screensRoot"/>&gt;/previous
        /// (<see cref="IsPreviousFolder"/>); anything else deletes nothing and
        /// returns false with the reason. A missing folder has nothing to
        /// delete. Other files and subfolders stay.
        /// </summary>
        public static bool TryEmptyPrevious(string screensRoot, string folder, out string error)
        {
            if (!IsPreviousFolder(screensRoot, folder))
            {
                error = $"Refused to delete in {folder}: only {PreviousOf(screensRoot ?? string.Empty)} may be emptied.";
                return false;
            }

            var target = Normalized(folder);
            if (!Directory.Exists(target))
            {
                error = null;
                return true;
            }

            try
            {
                foreach (var file in Directory.GetFiles(target, "*", SearchOption.TopDirectoryOnly))
                {
                    // Checked again per file: the file must sit directly in the guarded folder.
                    if (IsCaptureFile(file) && string.Equals(Normalized(Path.GetDirectoryName(file)), target, PathComparison))
                    {
                        File.Delete(file);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"Could not empty {target}: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>
        /// Rotates the run folders under <paramref name="screensRoot"/>
        /// (created when missing): previous emptied of images and index, the
        /// images and index of latest moved into it, latest left empty of them
        /// and ready. False with the reason when a step fails; nothing is
        /// deleted outside previous.
        /// </summary>
        public static bool TryRotate(string screensRoot, out string error)
        {
            if (string.IsNullOrWhiteSpace(screensRoot) || !Path.IsPathRooted(screensRoot) || HasParentSegment(screensRoot))
            {
                error = $"The screens folder must be a full path without \"..\": {screensRoot}.";
                return false;
            }

            var root = Normalized(screensRoot);
            var previous = PreviousOf(root);
            var latest = LatestOf(root);
            try
            {
                Directory.CreateDirectory(root);
                if (IsLink(previous) || IsLink(latest))
                {
                    error = $"{previous} or {latest} is a link to another folder; nothing was changed.";
                    return false;
                }

                if (!TryEmptyPrevious(root, previous, out error))
                {
                    return false;
                }

                Directory.CreateDirectory(previous);
                if (Directory.Exists(latest))
                {
                    foreach (var file in Directory.GetFiles(latest, "*", SearchOption.TopDirectoryOnly))
                    {
                        if (IsCaptureFile(file))
                        {
                            File.Move(file, Path.Combine(previous, Path.GetFileName(file)));
                        }
                    }
                }

                Directory.CreateDirectory(latest);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"Could not prepare {root}: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }

        // Windows paths compare without case; elsewhere a different case is a different folder.
        private static StringComparison PathComparison =>
            Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private static string Normalized(string path) =>
            Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        private static bool HasParentSegment(string path)
        {
            foreach (var segment in path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            {
                if (segment == ParentSegment)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLink(string folder) =>
            Directory.Exists(folder) && (new DirectoryInfo(folder).Attributes & FileAttributes.ReparsePoint) != 0;
    }
}
