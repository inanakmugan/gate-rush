using System;
using GateRush.Platform;

namespace GateRush.Runtime
{
    /// <summary>
    /// The save the editor tools asked the next Level scene to start from: a
    /// one-shot save text, kept in the editor's own <c>SessionState</c> so it
    /// survives the domain reload entering Play Mode may cause and is gone
    /// when Unity closes. Gate Rush > Dev > Capture All Screens sets it before
    /// every scene it loads, so the run plays from saves of its own and never
    /// reads or writes the player's <c>PlayerPrefs</c>.
    /// </summary>
    /// <remarks>
    /// Holds no field of its own: the store is the editor's. Outside the
    /// editor only <see cref="TakeStore"/> exists, and it always returns the
    /// player's own store, so a build carries no override.
    /// </remarks>
    public static class DevSaveOverride
    {
#if UNITY_EDITOR
        /// <summary>The one <c>SessionState</c> key the override is kept under.</summary>
        private const string SessionKey = "GateRush.DevSaveOverride";

        /// <summary>
        /// Asks the next Level scene to start from the save
        /// <paramref name="saveText"/>, kept in memory only, replacing any
        /// earlier request. Editor only.
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="saveText"/> is null or empty.</exception>
        public static void Set(string saveText)
        {
            if (string.IsNullOrEmpty(saveText))
            {
                throw new ArgumentException("The override needs the text of a save.", nameof(saveText));
            }

            UnityEditor.SessionState.SetString(SessionKey, saveText);
        }

        /// <summary>Drops a request nobody took. Editor only.</summary>
        public static void Clear()
        {
            UnityEditor.SessionState.EraseString(SessionKey);
        }

        /// <summary>True while a request waits to be taken. Editor only.</summary>
        public static bool IsPending => UnityEditor.SessionState.GetString(SessionKey, string.Empty).Length > 0;
#endif

        /// <summary>
        /// The store the bootstrap keeps the save in, once: with a request,
        /// a new <see cref="SeededSaveStore"/> holding its text, and taking
        /// clears the request; otherwise the player's own: in the web build a
        /// <see cref="LocalStorageSaveStore"/> (Module 52, D86), anywhere else
        /// a <see cref="PlayerPrefsSaveStore"/>.
        /// </summary>
        public static ISaveStore TakeStore()
        {
#if UNITY_EDITOR
            var stored = UnityEditor.SessionState.GetString(SessionKey, string.Empty);
            UnityEditor.SessionState.EraseString(SessionKey);
            if (stored.Length > 0)
            {
                return new SeededSaveStore(stored);
            }
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            return new LocalStorageSaveStore(new WebLocalStorage(), new PlayerPrefsSaveStore(), UnityEngine.Debug.LogWarning);
#else
            return new PlayerPrefsSaveStore();
#endif
        }
    }
}
