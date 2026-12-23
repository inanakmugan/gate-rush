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
    /// game without a development build, quickly with the project's own
    /// settings or as small as it gets (Module 53), and writes its total size,
    /// every output file's and the largest assets' to a text file, with the
    /// change against the file before. A build that fails writes nothing. One
    /// that lacks an engine class the code makes says so in the file and in
    /// the dialog (<see cref="NativeClasses"/>).
    /// </summary>
    /// <remarks>
    /// Unity builds for the web only as the active platform and switches to it
    /// by itself, importing the assets again. When that would happen, or when
    /// the Player Settings choose another page than the project's own
    /// (<see cref="WebPageTemplate"/>), the command says so first and can be
    /// cancelled; the platform is not switched back, which would take as long
    /// again, and the page is not changed. The smallest build changes one
    /// setting for itself alone (<see cref="WebBuildKinds"/>). It is not offered
    /// with a Build Profile for the web, which has a code optimization of its
    /// own that this command does not reach.
    /// </remarks>
    internal static class BuildSizesCommand
    {
        private const string Title = "Build Web And Save Sizes";
        private const string MenuPath = "Gate Rush/Dev/Build Web And Save Sizes";
        private const string DatedPrefix = "build-sizes-";
        private const string LatestName = "latest-build-sizes.txt";
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";
        private const string EveryFile = "*";

        // What DisplayDialogComplex answers for its first and its third button.
        private const int QuickAnswer = 0;
        private const int SmallestAnswer = 2;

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
            var concern = WebPageTemplate.QuestionBeforeBuild(
                PlayerSettings.WebGL.template, active == BuildTarget.WebGL ? null : active.ToString());
            var profile = WebProfile();
            var projectValue = ReadOptimization();
            var chosen = profile == null ? AskKind(concern, projectValue) : AskProfile(concern, profile.name);
            if (chosen == null)
            {
                return;
            }

            var kind = chosen.Value;
            var folder = Path.GetFullPath(Path.Combine(PlayRun.ProjectFolder, settings.WebBuildFolder));
            BuildReport report;
            try
            {
                report = WebBuildKinds.Run(kind, ReadOptimization, WriteOptimization, () => Run(folder, profile));
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogException(exception);
                Tell(exception.Message + Platform());
                return;
            }

            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                Tell($"The build did not succeed ({(report == null ? "no report" : report.summary.result.ToString())}). "
                     + "The Console has the reason. No sizes were written." + Platform());
                return;
            }

            var kindText = profile == null
                ? WebBuildKinds.Text(kind, projectValue)
                : $"with the Build Profile '{profile.name}' and its own code optimization";
            Save(report, folder, settings, kindText);
        }

        // Quick, smallest or, for null, none.
        private static WebBuildKind? AskKind(string concern, string projectValue)
        {
            var question = $"Quick builds with the project's own code optimization ({WebBuildKinds.ValueText(projectValue)}). "
                           + $"Smallest builds with {WebBuildKinds.SmallestValue}: the smallest download, but the build takes much longer. "
                           + "It is for the build you upload, and the project's setting is put back afterwards.";
            var answer = EditorUtility.DisplayDialogComplex(Title, Joined(concern, question), "Quick build", "Cancel", "Smallest build");
            return answer == QuickAnswer ? WebBuildKind.Quick : answer == SmallestAnswer ? WebBuildKind.Smallest : (WebBuildKind?)null;
        }

        private static WebBuildKind? AskProfile(string concern, string profileName)
        {
            var question = $"The active Build Profile '{profileName}' has a code optimization of its own, so the smallest build is not offered. "
                           + "For it, make the plain Web platform active first.";
            return EditorUtility.DisplayDialog(Title, Joined(concern, question), "Build with the profile", "Cancel")
                ? WebBuildKind.Quick
                : (WebBuildKind?)null;
        }

        private static string Joined(string concern, string question) => concern == null ? question : concern + "\n\n" + question;

        private static string ReadOptimization() =>
            EditorUserBuildSettings.GetPlatformSettings(WebBuildKinds.Platform, WebBuildKinds.Setting);

        private static void WriteOptimization(string value) =>
            EditorUserBuildSettings.SetPlatformSettings(WebBuildKinds.Platform, WebBuildKinds.Setting, value);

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
        private static BuildProfile WebProfile() =>
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL ? BuildProfile.GetActiveBuildProfile() : null;

        private static BuildReport Run(string folder, BuildProfile profile)
        {
            if (profile != null)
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

        private static void Save(BuildReport build, string folder, MeasureSettings settings, string kindText)
        {
            var now = DateTime.Now;
            var report = new NumberReport();
            report.AddFact(NumberReport.DateFact, now.ToString(DateFormat, CultureInfo.InvariantCulture));
            report.AddCondition("Unity", Application.unityVersion);
            report.AddCondition("compression", PlayerSettings.WebGL.compressionFormat.ToString());
            report.AddFact("web page template", PlayerSettings.WebGL.template);
            report.AddCondition("build kind", kindText);
            report.AddFact("build", "a release build for the web");
            var classes = CheckClasses(out var areClassesFine);
            report.AddFact("engine classes", classes);
            BuildSizesReport.Add(report, Files(folder), (long)build.summary.totalSize, Packed(build), settings.LargestAssets);

            var output = Path.GetFullPath(Path.Combine(PlayRun.ProjectFolder, settings.OutputFolder));
            var concern = areClassesFine ? string.Empty : $"Engine classes: {classes}\n\n";
            Tell(concern + (NumberReport.TryWrite(report, output, DatedPrefix, LatestName, now, out var path, out var error)
                ? $"Built into {folder}. The sizes are in {path} and {LatestName}." + Platform()
                : $"Built into {folder}, but the sizes could not be written: {error}" + Platform()));
        }

        // Whether the build holds every engine class the code makes. Whatever
        // goes wrong here is only reported: the build is done, and its sizes
        // are not to be lost over the check.
        private static string CheckClasses(out bool isFine)
        {
            try
            {
                var path = Path.Combine(PlayRun.ProjectFolder, NativeClasses.RegistrationPath);
                return NativeClasses.Check(File.Exists(path) ? File.ReadAllText(path) : null, CodeMadeClasses.OfTheGame(), out isFine);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                isFine = false;
                return $"not checked: {exception.Message}";
            }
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
