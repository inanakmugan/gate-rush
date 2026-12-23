using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Which of Unity's engine modules a web build may hold (Module 53). A
    /// module with a package of its own is left out when the project lacks
    /// that package, and so is every module that depends on it, at any
    /// distance, although code uses its classes and link.xml keeps their
    /// types. SpriteMask was lost that way, with the Tilemap package.
    /// </summary>
    /// <remarks>
    /// Reads the text of the list Unity's own linker reads, modules.asset in
    /// the web build support's folder. The linker's rule was read from
    /// UnityLinker.dll of Unity 6000.3.25f1
    /// (<c>EngineStrippingAnnotations.IsForceExcludedModule</c>).
    /// </remarks>
    public sealed class EngineModules
    {
        /// <summary>The start of the name of every engine module's package.</summary>
        public const string PackagePrefix = "com.unity.modules.";

        private static readonly Regex NameLine = new Regex(@"^  - name: (\w+)$");
        private static readonly Regex DependencyLine = new Regex(@"^      - (\w+)$");
        private static readonly Regex PackageLine = new Regex(@"^    controlledByBuiltinPackage: 1$");

        // Each package entry of a lock file, not the names within its
        // dependencies, which are followed by a version.
        private static readonly Regex LockedPackage = new Regex("\"(" + Regex.Escape(PackagePrefix) + "\\w+)\":\\s*\\{");

        private readonly Dictionary<string, List<string>> dependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly HashSet<string> withPackage = new HashSet<string>(StringComparer.Ordinal);

        private EngineModules()
        {
        }

        /// <summary>How many modules the list has.</summary>
        public int Count => dependencies.Count;

        /// <summary>Reads the text of a modules.asset.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public static EngineModules Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var modules = new EngineModules();
            string current = null;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                var name = NameLine.Match(line);
                if (name.Success)
                {
                    current = name.Groups[1].Value;
                    modules.dependencies[current] = new List<string>();
                    continue;
                }

                if (current == null)
                {
                    continue;
                }

                var dependency = DependencyLine.Match(line);
                if (dependency.Success)
                {
                    modules.dependencies[current].Add(dependency.Groups[1].Value);
                }
                else if (PackageLine.IsMatch(line))
                {
                    modules.withPackage.Add(current);
                }
            }

            return modules;
        }

        /// <summary>The engine modules' packages a packages-lock.json holds, those other packages bring included.</summary>
        public static ISet<string> PackagesIn(string lockText)
        {
            var packages = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match match in LockedPackage.Matches(lockText))
            {
                packages.Add(match.Groups[1].Value);
            }

            return packages;
        }

        /// <summary>
        /// The package that is missing for <paramref name="module"/> to be in
        /// a build of a project with <paramref name="packages"/>; null when
        /// none is.
        /// </summary>
        /// <exception cref="ArgumentException">The list has no such module.</exception>
        public string MissingPackage(string module, ISet<string> packages)
        {
            if (!dependencies.ContainsKey(module))
            {
                throw new ArgumentException($"Unity's list of modules has no '{module}'.", nameof(module));
            }

            return MissingPackage(module, packages, new HashSet<string>(StringComparer.Ordinal));
        }

        private string MissingPackage(string module, ISet<string> packages, ISet<string> visited)
        {
            if (!visited.Add(module) || !dependencies.TryGetValue(module, out var needed))
            {
                return null;
            }

            var package = PackagePrefix + module.ToLowerInvariant();
            if (withPackage.Contains(module) && !packages.Contains(package))
            {
                return package;
            }

            foreach (var dependency in needed)
            {
                var missing = MissingPackage(dependency, packages, visited);
                if (missing != null)
                {
                    return missing;
                }
            }

            return null;
        }
    }
}
