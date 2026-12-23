using System;

namespace GateRush.Editor
{
    /// <summary>
    /// What the Level Editor does with its edits when it is asked to save or
    /// to discard them (Module 52), apart from the window and its dialogs so
    /// every outcome can be tested.
    /// </summary>
    public static class LevelSaveFlow
    {
        /// <summary>
        /// Saves to <paramref name="path"/>, or, when there is none yet, to
        /// the one <paramref name="askForPath"/> answers. False, with nothing
        /// saved, when asking was cancelled. An exception of
        /// <paramref name="save"/> passes through: the edits are then not
        /// saved either, and the caller must not say they are.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="askForPath"/> or <paramref name="save"/> is null.</exception>
        public static bool Save(string path, Func<string> askForPath, Action<string> save)
        {
            if (askForPath == null)
            {
                throw new ArgumentNullException(nameof(askForPath));
            }

            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }

            var target = string.IsNullOrEmpty(path) ? askForPath() : path;
            if (string.IsNullOrEmpty(target))
            {
                return false;
            }

            save(target);
            return true;
        }

        /// <summary>
        /// Goes back to the file at <paramref name="path"/> through
        /// <paramref name="tryLoad"/>, or to a new level through
        /// <paramref name="startNew"/> when there is no file, it is gone, or
        /// it no longer loads. Never throws for the file's sake.
        /// </summary>
        /// <returns>True when the file is shown, false when a new level is.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tryLoad"/> or <paramref name="startNew"/> is null.</exception>
        public static bool Discard(string path, Func<string, bool> tryLoad, Action startNew)
        {
            if (tryLoad == null)
            {
                throw new ArgumentNullException(nameof(tryLoad));
            }

            if (startNew == null)
            {
                throw new ArgumentNullException(nameof(startNew));
            }

            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    if (tryLoad(path))
                    {
                        return true;
                    }
                }
                catch (Exception)
                {
                    // A file that cannot be read is treated as one that is gone.
                }
            }

            startNew();
            return false;
        }
    }
}
