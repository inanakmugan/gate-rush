#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Platform;

namespace GateRush.Runtime
{
    /// <summary>
    /// An <see cref="ISaveStore"/> in memory, seeded with one save under
    /// <see cref="SaveRepository.SaveKey"/>: what <see cref="DevSaveOverride"/>
    /// gives the bootstrap. Every save goes to its dictionary and is lost with
    /// the scene; nothing reaches <c>PlayerPrefs</c>. Editor only: it does not
    /// exist in a build.
    /// </summary>
    public sealed class SeededSaveStore : ISaveStore
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();

        /// <summary>A store holding <paramref name="saveText"/> as the save.</summary>
        /// <exception cref="ArgumentException"><paramref name="saveText"/> is null or empty.</exception>
        public SeededSaveStore(string saveText)
        {
            if (string.IsNullOrEmpty(saveText))
            {
                throw new ArgumentException("A seeded store needs the text of a save.", nameof(saveText));
            }

            values[SaveRepository.SaveKey] = saveText;
        }

        /// <inheritdoc />
        public bool TryLoad(string key, out string value) => values.TryGetValue(key, out value);

        /// <inheritdoc />
        /// <exception cref="ArgumentException"><paramref name="key"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        public void Save(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A save key may not be null or empty.", nameof(key));
            }

            values[key] = value ?? throw new ArgumentNullException(nameof(value));
        }
    }
}
#endif
