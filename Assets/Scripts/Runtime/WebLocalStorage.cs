#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace GateRush.Runtime
{
    /// <summary>
    /// <see cref="IBrowserStorage"/> over <c>window.localStorage</c>, reached
    /// through <c>Assets/Plugins/WebGL/LocalStorage.jslib</c> (Module 52).
    /// Exists in the web build only.
    /// </summary>
    /// <remarks>
    /// The text a read returns is allocated by the script and freed by the
    /// marshalling code Unity generates for a returned <c>string</c>; a null
    /// pointer arrives as null, which means that the key is not held.
    /// </remarks>
    public sealed class WebLocalStorage : IBrowserStorage
    {
        [DllImport("__Internal")]
        private static extern string GateRushStorageRead(string key);

        [DllImport("__Internal")]
        private static extern int GateRushStorageWrite(string key, string value);

        [DllImport("__Internal")]
        private static extern int GateRushStorageRemove(string key);

        /// <inheritdoc />
        public bool TryRead(string key, out string value)
        {
            value = GateRushStorageRead(key);
            return value != null;
        }

        /// <inheritdoc />
        public bool TryWrite(string key, string value) => GateRushStorageWrite(key, value) != 0;

        /// <inheritdoc />
        public bool TryRemove(string key) => GateRushStorageRemove(key) != 0;
    }
}
#endif
