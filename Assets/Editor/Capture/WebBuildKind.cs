using System;

namespace GateRush.Capture.Editor
{
    /// <summary>How Build Web And Save Sizes builds (Module 53).</summary>
    public enum WebBuildKind
    {
        /// <summary>With the project's own code optimization, the quickest to build.</summary>
        Quick,

        /// <summary>With the code optimized for its size on disk and link time optimization, which takes much longer.</summary>
        Smallest
    }

    /// <summary>
    /// The one setting a <see cref="WebBuildKind"/> changes, the web's code
    /// optimization, set for one build and put back.
    /// </summary>
    /// <remarks>
    /// It is read and written by its name, as Unity's own
    /// <c>UnityEditor.WebGL.UserBuildSettings</c> does, so this compiles in an
    /// Editor without Web support as well, and an unset value goes back to
    /// unset.
    /// </remarks>
    public static class WebBuildKinds
    {
        /// <summary>The platform the setting belongs to.</summary>
        public const string Platform = "WebGL";

        /// <summary>The setting's name.</summary>
        public const string Setting = "CodeOptimization";

        /// <summary>Its value for the smallest build.</summary>
        public const string SmallestValue = "DiskSizeLTO";

        private const string Unset = "Unity's default";

        /// <summary>
        /// Runs <paramref name="build"/> with the setting <paramref name="kind"/>
        /// needs and puts the earlier value back, also when the build throws.
        /// </summary>
        /// <param name="kind">The kind of build.</param>
        /// <param name="read">The setting's value now.</param>
        /// <param name="write">Sets it.</param>
        /// <param name="build">The build.</param>
        /// <exception cref="InvalidOperationException">The setting did not take its value; nothing was built.</exception>
        public static T Run<T>(WebBuildKind kind, Func<string> read, Action<string> write, Func<T> build)
        {
            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            if (write == null)
            {
                throw new ArgumentNullException(nameof(write));
            }

            if (build == null)
            {
                throw new ArgumentNullException(nameof(build));
            }

            if (kind == WebBuildKind.Quick)
            {
                return build();
            }

            var before = read();
            try
            {
                write(SmallestValue);
                if (read() != SmallestValue)
                {
                    throw new InvalidOperationException($"The code optimization could not be set to {SmallestValue}; nothing was built.");
                }

                return build();
            }
            finally
            {
                write(before);
            }
        }

        /// <summary>The kind as the sizes file names it, with the optimization it was built with.</summary>
        /// <param name="kind">The kind of build.</param>
        /// <param name="projectValue">The project's own code optimization; empty or null when unset.</param>
        public static string Text(WebBuildKind kind, string projectValue) =>
            kind == WebBuildKind.Smallest ? $"smallest, {SmallestValue}" : $"quick, {ValueText(projectValue)}";

        /// <summary><paramref name="value"/>, or words for one that is not set.</summary>
        public static string ValueText(string value) => string.IsNullOrEmpty(value) ? Unset : value;
    }
}
