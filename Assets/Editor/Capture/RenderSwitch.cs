using System;
using System.Collections.Generic;
using System.Linq;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// A drawing setting turned the other way for a while and then put back
    /// (Module 53): Measure Performance uses it for the SRP Batcher.
    /// </summary>
    public sealed class RenderSwitch
    {
        private readonly Func<bool> read;
        private readonly Action<bool> write;
        private bool before;
        private bool isTurned;

        /// <summary>A switch over the setting <paramref name="read"/> and <paramref name="write"/> reach.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public RenderSwitch(Func<bool> read, Action<bool> write)
        {
            this.read = read ?? throw new ArgumentNullException(nameof(read));
            this.write = write ?? throw new ArgumentNullException(nameof(write));
        }

        /// <summary>Whether the setting is on now.</summary>
        public bool IsOn => read();

        /// <summary>Whether the setting still stands the way <see cref="Turn"/> put it; false when it was not turned.</summary>
        public bool IsStillTurned => isTurned && read() != before;

        /// <summary>Turns the setting the other way. Nothing when it is turned already.</summary>
        public void Turn()
        {
            if (isTurned)
            {
                return;
            }

            before = read();
            isTurned = true;
            write(!before);
        }

        /// <summary>Puts the setting back. Nothing when it is not turned, so it can be called on every way out.</summary>
        public void Restore()
        {
            if (!isTurned)
            {
                return;
            }

            isTurned = false;
            write(before);
        }
    }

    /// <summary>Says for the numbers' file whether the board was drawn from its atlas.</summary>
    public static class BoardAtlasUse
    {
        /// <summary>
        /// The sentence for sprites of which each is given as whether it comes
        /// from an atlas and the name of the texture it is drawn from.
        /// </summary>
        public static string Text(IReadOnlyList<(bool IsPacked, string Texture)> sprites)
        {
            if (sprites == null)
            {
                throw new ArgumentNullException(nameof(sprites));
            }

            var packed = sprites.Count(sprite => sprite.IsPacked);
            if (packed == 0)
            {
                return $"not in use, none of the board's {sprites.Count} sprites comes from an atlas";
            }

            var others = Names(sprites, false);
            return $"in use, {packed} of the board's {sprites.Count} sprites come from {Names(sprites, true)}"
                   + (others.Length == 0 ? string.Empty : $"; the others from {others}");
        }

        private static string Names(IEnumerable<(bool IsPacked, string Texture)> sprites, bool isPacked) =>
            string.Join(", ", sprites.Where(sprite => sprite.IsPacked == isPacked)
                .Select(sprite => sprite.Texture).Distinct().OrderBy(name => name, StringComparer.Ordinal));
    }
}
