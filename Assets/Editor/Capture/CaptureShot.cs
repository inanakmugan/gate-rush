using System;

namespace GateRush.Capture.Editor
{
    /// <summary>Where an image of Gate Rush > Dev > Capture All Screens is taken.</summary>
    public enum CaptureScene
    {
        /// <summary>The front end: Home, its tabs and its overlays.</summary>
        FrontEnd,

        /// <summary>A level being played, its interface and its panels.</summary>
        Level
    }

    /// <summary>
    /// One image of Gate Rush > Dev > Capture All Screens: its name (lower_snake_case
    /// with a two-digit group and order prefix, without ".png"), where it is
    /// taken, the level it shows (0 when none) and what it shows, as
    /// index.txt lists it.
    /// </summary>
    public sealed class CaptureShot
    {
        /// <summary>The file extension of every image.</summary>
        public const string ImageExtension = ".png";

        /// <summary>A shot.</summary>
        /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="state"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is negative.</exception>
        public CaptureShot(string name, CaptureScene scene, int level, string state)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A capture needs a name.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(state))
            {
                throw new ArgumentException($"Capture {name} needs a state.", nameof(state));
            }

            if (level < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Capture {name}: the level is 0 (none) or above.");
            }

            Name = name;
            Scene = scene;
            Level = level;
            State = state;
        }

        /// <summary>The name; the file is this plus <see cref="ImageExtension"/>.</summary>
        public string Name { get; }

        /// <summary>Where the image is taken.</summary>
        public CaptureScene Scene { get; }

        /// <summary>The level the image shows; 0 when none.</summary>
        public int Level { get; }

        /// <summary>What the image shows, one line for index.txt.</summary>
        public string State { get; }

        /// <summary>The image's file name.</summary>
        public string FileName => Name + ImageExtension;
    }

    /// <summary>An image that was not saved, and why: index.txt and the summary dialog list it.</summary>
    public sealed class SkippedCapture
    {
        /// <summary>A skipped image.</summary>
        /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="reason"/> is empty.</exception>
        public SkippedCapture(string name, string reason)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A skipped capture needs a name.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException($"Skipped capture {name} needs a reason.", nameof(reason));
            }

            Name = name;
            Reason = reason;
        }

        /// <summary>The image's name.</summary>
        public string Name { get; }

        /// <summary>Why it was not saved.</summary>
        public string Reason { get; }
    }
}
