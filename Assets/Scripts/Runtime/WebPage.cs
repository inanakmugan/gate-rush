#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GateRush.Runtime
{
    /// <summary>
    /// The page the web build runs in (Module 52, D87), reached through
    /// <c>Assets/Plugins/WebGL/WebPage.jslib</c>. In the Editor, in a build
    /// that is not a web build and in a page without the project's template it
    /// does nothing.
    /// </summary>
    public sealed class WebPage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void GateRushReportGameShown();
#endif

        /// <summary>
        /// Tells the page that the game's first screen has been drawn, so its
        /// loading page can go away without another colour showing between.
        /// </summary>
        public void ReportGameShown()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GateRushReportGameShown();
#endif
        }
    }
}
