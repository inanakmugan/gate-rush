using System;
using GateRush.Platform;

namespace GateRush.Runtime
{
    /// <summary>
    /// The <see cref="ISaveStore"/> of the web build (Module 52, D86): the
    /// browser's <c>localStorage</c>, which a new upload of the game still
    /// finds, with another store behind it for a browser that has none, blocks
    /// it or is full.
    /// </summary>
    /// <remarks>
    /// <para><b>Reading.</b> The browser's storage first, then the fallback.</para>
    /// <para><b>A refused write</b> goes to the fallback, and then the older
    /// copy the browser still holds is removed, so it is not read back in the
    /// newer one's place. When it cannot be removed, a marker in the fallback
    /// says that the fallback's copy is the newer one. The marker is kept for
    /// each key on its own: the save and each unreadable backup are written
    /// separately, and one refused write says nothing about another key. The
    /// next write the browser accepts takes the marker back.</para>
    /// <para><b>Failures.</b> The browser's storage never stops the game: a
    /// call that throws counts as one that was refused. The fallback's
    /// exceptions pass through, so the caller hears that nothing was saved; it
    /// is written before the older copy is touched, so that copy is then still
    /// there.</para>
    /// </remarks>
    public sealed class LocalStorageSaveStore : ISaveStore
    {
        /// <summary>Put before a key for its marker in the fallback.</summary>
        public const string MarkerPrefix = "GateRush.NewerInFallback.";

        // ISaveStore cannot delete, so a marker is set and unset by its text.
        private const string MarkerSet = "1";
        private const string MarkerUnset = "0";

        private readonly IBrowserStorage browser;
        private readonly ISaveStore fallback;
        private readonly Action<string> warn;
        private bool hasWarned;

        /// <summary>A store over <paramref name="browser"/> with <paramref name="fallback"/> behind it.</summary>
        /// <param name="browser">The browser's storage.</param>
        /// <param name="fallback">Where a refused write goes.</param>
        /// <param name="warn">Told once, the first time a write has to go to the fallback.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LocalStorageSaveStore(IBrowserStorage browser, ISaveStore fallback, Action<string> warn)
        {
            this.browser = browser ?? throw new ArgumentNullException(nameof(browser));
            this.fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
            this.warn = warn ?? throw new ArgumentNullException(nameof(warn));
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentException"><paramref name="key"/> is null or empty.</exception>
        public bool TryLoad(string key, out string value)
        {
            RequireKey(key);
            if (IsMarked(key) && fallback.TryLoad(key, out value))
            {
                return true;
            }

            return TryReadBrowser(key, out value) || fallback.TryLoad(key, out value);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentException"><paramref name="key"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        public void Save(string key, string value)
        {
            RequireKey(key);
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (IsDone(() => browser.TryWrite(key, value)))
            {
                if (IsMarked(key))
                {
                    fallback.Save(MarkerPrefix + key, MarkerUnset);
                }

                return;
            }

            fallback.Save(key, value);
            if (!IsDone(() => browser.TryRemove(key)) && !IsMarked(key))
            {
                fallback.Save(MarkerPrefix + key, MarkerSet);
            }

            if (!hasWarned)
            {
                hasWarned = true;
                warn("The browser refused to store the save, so it went to PlayerPrefs. A new upload of the game may not find it.");
            }
        }

        private bool IsMarked(string key) =>
            fallback.TryLoad(MarkerPrefix + key, out var marker) && marker == MarkerSet;

        private bool TryReadBrowser(string key, out string value)
        {
            string read = null;
            var isRead = IsDone(() => browser.TryRead(key, out read) && read != null);
            value = isRead ? read : null;
            return isRead;
        }

        // The browser's storage may fail in ways that differ by browser and
        // setting; every one of them means the same here.
        private static bool IsDone(Func<bool> call)
        {
            try
            {
                return call();
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void RequireKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A save key may not be null or empty.", nameof(key));
            }
        }
    }
}
