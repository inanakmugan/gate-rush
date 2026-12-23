using System;
using System.Collections.Generic;
using System.Linq;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// One setting a command brings to a value: how it is read, written and
    /// named. Values are compared as text, so any kind of setting fits.
    /// </summary>
    public sealed class WantedSetting
    {
        private readonly Func<string, string, string> tell;

        /// <summary>Takes the setting as given.</summary>
        /// <param name="name">What it is called in the report.</param>
        /// <param name="wanted">The value it should have.</param>
        /// <param name="read">Its value now.</param>
        /// <param name="write">Gives it the wanted value.</param>
        /// <param name="tell">Says the change from the first value to the second; null for both values as they are.</param>
        /// <exception cref="ArgumentNullException">An argument but <paramref name="tell"/> is null.</exception>
        public WantedSetting(string name, string wanted, Func<string> read, Action write, Func<string, string, string> tell = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Wanted = wanted ?? throw new ArgumentNullException(nameof(wanted));
            Read = read ?? throw new ArgumentNullException(nameof(read));
            Write = write ?? throw new ArgumentNullException(nameof(write));
            this.tell = tell ?? ((before, after) => $"was {before}, is now {after}");
        }

        /// <summary>What it is called in the report.</summary>
        public string Name { get; }

        /// <summary>The value it should have.</summary>
        public string Wanted { get; }

        /// <summary>Its value now.</summary>
        public Func<string> Read { get; }

        /// <summary>Gives it the wanted value.</summary>
        public Action Write { get; }

        /// <summary>The change from <paramref name="before"/> to <paramref name="after"/>, in words.</summary>
        public string Tell(string before, string after) => tell(before, after);
    }

    /// <summary>What a <see cref="SettingsRun"/> did.</summary>
    public sealed class SettingsOutcome
    {
        /// <summary>Takes the outcome as given.</summary>
        public SettingsOutcome(IReadOnlyList<string> changes, string failure, Exception exception, IReadOnlyList<string> notReached)
        {
            Changes = changes;
            Failure = failure;
            Exception = exception;
            NotReached = notReached;
        }

        /// <summary>One line for each setting that was changed.</summary>
        public IReadOnlyList<string> Changes { get; }

        /// <summary>Why the run stopped; null when every setting has its value.</summary>
        public string Failure { get; }

        /// <summary>What was thrown when it stopped; null when nothing was.</summary>
        public Exception Exception { get; }

        /// <summary>The settings after the one it stopped at, which were not looked at.</summary>
        public IReadOnlyList<string> NotReached { get; }
    }

    /// <summary>
    /// Brings settings to their values in order (Module 53): one that already
    /// has its value is not written, one that is written is read back, and the
    /// run stops at the first that does not take its value.
    /// </summary>
    public static class SettingsRun
    {
        /// <summary>Runs over <paramref name="settings"/>. An exception of a setting ends the run and is in the outcome.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="settings"/> is null.</exception>
        public static SettingsOutcome Apply(IReadOnlyList<WantedSetting> settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var changes = new List<string>();
            for (var i = 0; i < settings.Count; i++)
            {
                var setting = settings[i];
                string failure;
                Exception thrown = null;
                try
                {
                    var before = setting.Read();
                    if (before == setting.Wanted)
                    {
                        continue;
                    }

                    setting.Write();
                    var after = setting.Read();
                    if (after == setting.Wanted)
                    {
                        changes.Add($"{setting.Name}: {setting.Tell(before, after)}");
                        continue;
                    }

                    failure = $"{setting.Name} did not take its value: {setting.Tell(before, after)}";
                }
                catch (Exception exception)
                {
                    thrown = exception;
                    failure = $"{setting.Name} could not be set: {exception.Message}";
                }

                return new SettingsOutcome(changes, failure, thrown, settings.Skip(i + 1).Select(later => later.Name).ToList());
            }

            return new SettingsOutcome(changes, null, null, Array.Empty<string>());
        }
    }
}
