using UnityEditor;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Gate Rush > Dev > Use Web Page Template (Module 52, D87): chooses the
    /// project's own page for web builds in the Player Settings. Compares
    /// first and saves only a change, so a second run does nothing.
    /// </summary>
    internal static class WebPageTemplateCommand
    {
        private const string Title = "Use Web Page Template";
        private const string MenuPath = "Gate Rush/Dev/Use Web Page Template";

        [MenuItem(MenuPath)]
        private static void Use()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Tell("Play Mode is running. Stop it, then run the command again.");
                return;
            }

            if (AssetDatabase.LoadMainAssetAtPath(WebPageTemplate.PagePath) == null)
            {
                Tell($"{WebPageTemplate.PagePath} is missing. Nothing was changed.");
                return;
            }

            var before = PlayerSettings.WebGL.template;
            if (WebPageTemplate.IsChosen(before))
            {
                Tell($"The web page template is already '{before}'. Nothing was changed.");
                return;
            }

            PlayerSettings.WebGL.template = WebPageTemplate.Setting;
            // The Player Settings are no asset of the Assets folder; this is
            // the call that writes them to disk.
            AssetDatabase.SaveAssets();

            var after = PlayerSettings.WebGL.template;
            Tell(WebPageTemplate.IsChosen(after)
                ? $"The web page template was '{before}' and is now '{after}'. No other setting was changed."
                : $"The web page template could not be changed: it is '{after}'.");
        }

        private static void Tell(string message)
        {
            Debug.Log($"{Title}: {message}");
            EditorUtility.DisplayDialog(Title, message, "OK");
        }
    }
}
