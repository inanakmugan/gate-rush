// The web build's word to its page (Module 52, D87): WebPage calls this through
// DllImport("__Internal"). The page of Assets/WebGLTemplates/GateRush has the
// function and takes its loading page away; in any other page nothing happens.
mergeInto(LibraryManager.library, {
    GateRushReportGameShown: function () {
        if (typeof window.gateRushGameShown === 'function') {
            window.gateRushGameShown();
        }
    }
});
