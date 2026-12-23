using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 50's editor menu: every menu command of the project's
    /// assemblies sits at one of the spec's paths, and every one of those
    /// paths has its command, so the groups hold nothing else and lack
    /// nothing.
    /// </summary>
    /// <remarks>
    /// Assets → Create entries and shader names also start with "Gate Rush",
    /// but they are not menu commands, so they are not read.
    /// </remarks>
    public class MenuGroupsTests
    {
        private const string ProjectAssemblyPrefix = "GateRush";

        // The spec's list, Module 50, Editor commands, Module 51's one, Module 52's three and Module 53's one.
        private static readonly string[] SpecPaths =
        {
            "Gate Rush/Level Editor",
            "Gate Rush/Play Level…",
            "Gate Rush/UI/Rebuild All UI",
            "Gate Rush/UI/Apply Theme Defaults",
            "Gate Rush/UI/Build UI Art",
            "Gate Rush/UI/Apply Hand-Made Prefab Settings",
            "Gate Rush/UI/Build UI Prefabs",
            "Gate Rush/UI/Fill Avatar Catalog",
            "Gate Rush/Art/Generate Art",
            "Gate Rush/Art/Comparisons/Lighting",
            "Gate Rush/Art/Comparisons/Effects",
            "Gate Rush/Art/Comparisons/Mechanics",
            "Gate Rush/Art/Comparisons/Time Bonus",
            "Gate Rush/Dev/Capture All Screens",
            "Gate Rush/Dev/Run Tests And Save Results",
            "Gate Rush/Dev/Move Campaign To Last Level",
            "Gate Rush/Dev/Delete Retired Files",
            "Gate Rush/Dev/Add Missing Sound Cues",
            "Gate Rush/Dev/Measure Performance",
            "Gate Rush/Dev/Build Web And Save Sizes",
            "Gate Rush/Dev/Use Web Page Template",
            "Gate Rush/Dev/Apply Web Build Settings",
        };

        [Test]
        public void MenuItems_ProjectAssemblies_AreExactlyTheSpecsPaths()
        {
            var found = ProjectMenuPaths();

            var outside = found.Except(SpecPaths, StringComparer.Ordinal).ToList();
            var missing = SpecPaths.Except(found, StringComparer.Ordinal).ToList();

            Assert.That(found, Is.Not.Empty, "the project's menu commands were read");
            Assert.IsEmpty(outside, "menu commands outside the spec's groups");
            Assert.IsEmpty(missing, "spec paths with no menu command");
        }

        [Test]
        public void MenuItems_ProjectAssemblies_EachPathHasOneCommand()
        {
            var duplicates = ProjectMenuItems()
                .GroupBy(item => item.menuItem, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            Assert.IsEmpty(duplicates);
        }

        /// <summary>Every command's menu attribute in the project's assemblies; validators are not commands.</summary>
        private static List<MenuItem> ProjectMenuItems() =>
            TypeCache.GetMethodsWithAttribute<MenuItem>()
                .Where(method => IsProjectAssembly(method.DeclaringType))
                .SelectMany(method => method.GetCustomAttributes<MenuItem>())
                .Where(item => !item.validate)
                .ToList();

        private static HashSet<string> ProjectMenuPaths() =>
            new HashSet<string>(ProjectMenuItems().Select(item => item.menuItem), StringComparer.Ordinal);

        private static bool IsProjectAssembly(Type type) =>
            type != null && type.Assembly.GetName().Name.StartsWith(ProjectAssemblyPrefix, StringComparison.Ordinal)
                         && !string.Equals(type.Assembly.GetName().Name, typeof(MenuGroupsTests).Assembly.GetName().Name, StringComparison.Ordinal);
    }
}
