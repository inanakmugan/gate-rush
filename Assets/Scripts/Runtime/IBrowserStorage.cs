namespace GateRush.Runtime
{
    /// <summary>
    /// The browser's own key and text storage, which may be missing, blocked
    /// or full at any call (Module 52). Behind an interface so
    /// <see cref="LocalStorageSaveStore"/>'s rules are tested without a
    /// browser.
    /// </summary>
    public interface IBrowserStorage
    {
        /// <summary>Reads <paramref name="key"/>. False, with a null <paramref name="value"/>, when it is not held or cannot be read.</summary>
        bool TryRead(string key, out string value);

        /// <summary>Writes <paramref name="value"/> under <paramref name="key"/>. False when the browser refuses; what was held before may still be.</summary>
        bool TryWrite(string key, string value);

        /// <summary>Removes <paramref name="key"/>. True when it is certain not to be held any more.</summary>
        bool TryRemove(string key);
    }
}
