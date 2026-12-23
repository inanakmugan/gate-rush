// The web build's save (Module 52, D86): WebLocalStorage calls these through
// DllImport("__Internal"). Even reading window.localStorage throws in a browser
// that blocks it, so every access is inside the try. The two that change
// something answer 1 when it is done and 0 when it is not.
mergeInto(LibraryManager.library, {
    // The text held under the key, or 0 (null in C#) when there is none or it
    // cannot be read. The text is allocated here and freed by the marshalling
    // code Unity generates for a returned string.
    GateRushStorageRead__deps: ['$UTF8ToString', '$stringToNewUTF8'],
    GateRushStorageRead: function (key) {
        try {
            var value = window.localStorage.getItem(UTF8ToString(key));
            return value === null ? 0 : stringToNewUTF8(value);
        } catch (e) {
            return 0;
        }
    },

    GateRushStorageWrite__deps: ['$UTF8ToString'],
    GateRushStorageWrite: function (key, value) {
        try {
            window.localStorage.setItem(UTF8ToString(key), UTF8ToString(value));
            return 1;
        } catch (e) {
            return 0;
        }
    },

    GateRushStorageRemove__deps: ['$UTF8ToString'],
    GateRushStorageRemove: function (key) {
        try {
            window.localStorage.removeItem(UTF8ToString(key));
            return 1;
        } catch (e) {
            return 0;
        }
    }
});
