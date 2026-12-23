using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Gate Rush > Dev > Build Web And Save Sizes (Module 52): builds the web
    /// game as it ships, with the project's own settings and no development
    /// build, and writes its total size, every output file's and the largest
    /// assets' to a text file, with the change against the file before. A
    /// build that fails writes nothing.
    /// </summary>
    /// <remarks>
    /// Unity builds for the web only as the active platform and switches to it
    /// by itself, importing the assets again. When that would happen, or when
    /// the Player Settings choose another page than the project's own
    /// (<see cref="WebPageTemplate"/>), the command says so first and can be
    /// cancelled; the platform is not switched back, which would take as long
    /// again, and the page is not changed.
    /// </remarks>
    internal static class BuildSizesCommand
    {
        private const string Title = "Build Web And Save Sizes";
        private const string MenuPath = "Gate Rush/Dev/Build Web And Save Sizes";
        private const string DatedPrefix = "build-sizes-";
        private const string LatestName = "latest-build-sizes.txt";
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";
        private const string EveryFile = "*";

        [MenuItem(MenuPath)]
        private static void Build()
        {
            var settings = MeasureSettings.GetOrCreate();
            var refusal = PlayRun.EditorRefusal() ?? Refusal(settings);
            if (refusal != null)
            {
                Tell(refusal);
                return;
            }

            var active = EditorUserBuildSettings.activeBuildTarget;
            var question = WebPageTemplate.QuestionBeforeBuild(
                PlayerSettings.WebGL.template, active == BuildTarget.WebGL ? null : active.ToString());
            if (question != null && !EditorUtility.DisplayDialog(Title, question, "Build anyway", "Cancel"))
            {
                return;
            }

            var folder = Path.GetFullPath(Path.Combine(PlayRun.ProjectFolder, settings.WebBuildFolder));
            var report = Run(folder);
            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                Tell($"The build did not succeed ({(report == null ? "no report" : report.summary.result.ToString())}). "
                     + "The Console has the reason. No sizes were written." + Platform());
                return;
            }

            Save(report, folder, settings);
        }

        private static string Refusal(MeasureSettings settings)
        {
            var problems = settings.Problems();
            if (problems.Count > 0)
            {
                return $"{MeasureSettings.AssetPath} has problems:\n" + string.Join("\n", problems);
            }

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                return "This Unity has no Web build support. Add it in the Unity Hub, then run the command again.";
            }

            return Scenes().Length == 0 ? "The Build Settings have no enabled scene." : null;
        }

        // An active Build Profile for the web holds the settings the shipped
        // build is made with; without one, or with one for another platform,
        // the project's own do.
        private static BuildReport Run(string folder)
        {
            var profile = BuildProfile.GetActiveBuildProfile();
            if (profile != null && EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL)
            {
                return BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
                {
                    buildProfile = profile,
                    locationPathName = folder,
                    options = BuildOptions.None
                });
            }

            return BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = folder,
                targetGroup = BuildTargetGroup.WebGL,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
        }

        private static string[] Scenes() => EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes);

        private static void Save(BuildReport build, string folder, MeasureSettings settings)
        {
            var now = DateTime.Now;
            var report = new NumberReport();
            report.AddFact(NumberReport.DateFact, now.ToString(DateFormat, CultureInfo.InvariantCulture));
            report.AddCondition("Unity", Application.unityVersion);
            report.AddCondition("compression", PlayerSettings.WebGL.compressionFormat.ToString());
            report.AddFact("web page template", PlayerSettings.WebGL.template);
            report.AddFact("build", "a release build for the web with the project's own settings");
            BuildSizesReport.Add(report, Files(folder), (long)build.summary.totalSize, Packed(build), settings.LargestAssets);

            var output = Path.GetFullPath(Path.Combine(PlayRun.ProjectFolder, settings.OutputFolder));
            Tell(NumberReport.TryWrite(report, output, DatedPrefix, LatestName, now, out var path, out var error)
                ? $"Built into {folder}. The sizes are in {path} and {LatestName}." + Platform()
                : $"Built into {folder}, but the sizes could not be written: {error}" + Platform());
        }

        private static IReadOnlyList<KeyValuePair<string, long>> Files(string folder)
        {
            var files = new List<KeyValuePair<string, long>>();
            foreach (var path in Directory.GetFiles(folder, EveryFile, SearchOption.AllDirectories))
            {
                var name = path.Substring(folder.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                files.Add(new KeyValuePair<string, long>(name.Replace('\\', '/'), new FileInfo(path).Length));
            }

            return files;
        }

        private static IEnumerable<KeyValuePair<string, long>> Packed(BuildReport build)
        {
            foreach (var pack in build.packedAssets)
            {
                foreach (var part in pack.contents)
                {
                    yield return new KeyValuePair<string, long>(part.sourceAssetPath, (long)part.packedSize);
                }
            }
        }

        private static string Platform() => $"\n\nThe active platform is now {EditorUserBuildSettings.activeBuildTarget}.";

        private static void Tell(string message)
        {
            Debug.Log($"{Title}: {message}");
            EditorUtility.DisplayDialog(Title, message, "OK");
        }
    }
}
