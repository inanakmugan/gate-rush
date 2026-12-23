using System;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The project's own page for the web build (Module 52, D87): where it
    /// is, the name the Player Settings choose it by, and what Build Web And
    /// Save Sizes asks before a build.
    /// </summary>
    public static class WebPageTemplate
    {
        /// <summary>The template's folder.</summary>
        public const string Folder = "Assets/WebGLTemplates/GateRush";

        /// <summary>The page itself, which Unity fills in when it builds.</summary>
        public const string PagePath = Folder + "/index.html";

        /// <summary>
        /// The Player Settings' WebGL template when this one is chosen: Unity
        /// names a template of the project by its folder.
        /// </summary>
        public const string Setting = "PROJECT:GateRush";

        /// <summary>Whether <paramref name="chosen"/>, the Player Settings' WebGL template, is this one.</summary>
        public static bool IsChosen(string chosen) => string.Equals(chosen, Setting, StringComparison.Ordinal);

        /// <summary>
        /// What must be agreed to before a web build starts; null when there
        /// is nothing to ask.
        /// </summary>
        /// <param name="chosenTemplate">The Player Settings' WebGL template.</param>
        /// <param name="platformToLeave">The active platform when Unity has to switch to Web first; null when Web is active.</param>
        public static string QuestionBeforeBuild(string chosenTemplate, string platformToLeave)
        {
            var template = IsChosen(chosenTemplate)
                ? null
                : $"The Player Settings choose the web page template '{chosenTemplate}', not the project's own '{Setting}'. "
                  + "The build would come out with that page. To change it, cancel and run Gate Rush > Dev > Use Web Page Template first.";
            var platform = platformToLeave == null
                ? null
                : $"The active platform is {platformToLeave}. Unity will switch to Web first and import the assets again, "
                  + "which can take long, and will stay on Web afterwards.";

            return template == null || platform == null ? template ?? platform : template + "\n\n" + platform;
        }
    }
}
