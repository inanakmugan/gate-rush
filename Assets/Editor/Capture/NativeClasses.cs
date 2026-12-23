using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Compares the engine classes a web build holds with those the code
    /// makes (Module 53), so a class that engine stripping left out shows
    /// before anyone opens the browser.
    /// </summary>
    /// <remarks>
    /// The build writes what it holds as source code: one call per class in
    /// UnityClassRegistration.cpp, compiled into the game. A class without a
    /// call cannot be made in the browser. Unity's build system keeps the file
    /// from one build to the next and writes it again whenever what it is made
    /// from changes, so after a build that succeeded it is that build's, even
    /// when its date is older.
    /// </remarks>
    public static class NativeClasses
    {
        /// <summary>Where a web build leaves the file, from the project's folder.</summary>
        public const string RegistrationPath = "Library/Bee/artifacts/WebGL/il2cppOutput/UnityClassRegistration.cpp";

        /// <summary>How the text of a check that found a class missing starts.</summary>
        public const string WarningStart = "WARNING";

        // RegisterUnityClass<SpriteRenderer>("Core"); some with their namespace.
        private static readonly Regex Registered =
            new Regex(@"^\s*RegisterUnityClass<(?:\w+::)*(\w+)>\(""", RegexOptions.Multiline);

        /// <summary>The names of the classes <paramref name="registration"/> registers, without their namespace.</summary>
        public static ISet<string> In(string registration) =>
            new HashSet<string>(Registered.Matches(registration).Cast<Match>().Select(match => match.Groups[1].Value), StringComparer.Ordinal);

        /// <summary>
        /// One sentence on whether the build holds every class of
        /// <paramref name="made"/>.
        /// </summary>
        /// <param name="registration">The text of the build's file; null when there is none.</param>
        /// <param name="made">What the code makes.</param>
        /// <param name="isFine">Whether the build was checked and holds them all.</param>
        public static string Check(string registration, CodeMadeClasses made, out bool isFine)
        {
            isFine = false;
            var held = registration == null ? null : In(registration);
            if (held == null || held.Count == 0)
            {
                return $"not checked: the build left no list of its classes in {RegistrationPath}";
            }

            var missing = made.Types.Where(type => !held.Contains(type.Name)).ToList();
            if (missing.Count == 0)
            {
                isFine = true;
                return $"all {made.Types.Count} the code makes are in the build";
            }

            return $"{WarningStart}: the build lacks "
                   + string.Join(", ", missing.Select(type => $"{type.Name} ({made.MakerOf(type)})"))
                   + ". The game breaks in the browser where it makes one. Run the tests: EngineModulesTests names a package that is missing.";
        }
    }
}
