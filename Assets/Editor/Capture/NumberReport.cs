using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// A plain text file of named numbers in sections, which a later run reads
    /// back to print the change against it (Module 52). Written by Measure
    /// Performance and by Build Web And Save Sizes.
    /// </summary>
    /// <remarks>
    /// The layout is what <see cref="Parse"/> reads: facts first, as
    /// "name: text"; then "[section]" lines, each followed by its numbers as
    /// "name: number" with any change in brackets after it. Lines in a
    /// section that hold no number are notes and are skipped when read. The
    /// numbers use the invariant culture, so a file compares on any computer.
    /// </remarks>
    public sealed class NumberReport
    {
        /// <summary>Written in place of a number that could not be read.</summary>
        public const string NotAvailable = "not available";

        /// <summary>The name of the fact that holds the run's date.</summary>
        public const string DateFact = "date";

        private const string NameSeparator = ": ";
        private const char SectionStart = '[';
        private const char SectionEnd = ']';
        private const string NumberFormat = "0.###";
        private const string DateFormat = "yyyy-MM-dd_HH-mm-ss";
        private const string TextExtension = ".txt";

        private readonly List<KeyValuePair<string, string>> facts = new List<KeyValuePair<string, string>>();
        private readonly List<Section> sections = new List<Section>();

        // The facts two files must share for their numbers to compare.
        private readonly List<string> conditions = new List<string>();

        /// <summary>The names of the sections, in order.</summary>
        public IReadOnlyList<string> SectionNames
        {
            get
            {
                var names = new List<string>();
                foreach (var section in sections)
                {
                    names.Add(section.Name);
                }

                return names;
            }
        }

        /// <summary>Adds a fact about the whole file.</summary>
        public void AddFact(string name, string text) => facts.Add(new KeyValuePair<string, string>(name, OneLine(text)));

        /// <summary>The text of the fact <paramref name="name"/>; null when there is none.</summary>
        public string Fact(string name)
        {
            foreach (var fact in facts)
            {
                if (fact.Key == name)
                {
                    return fact.Value;
                }
            }

            return null;
        }

        /// <summary>Starts a section; the numbers and notes added next are in it.</summary>
        public void AddSection(string name) => sections.Add(new Section(OneLine(name)));

        /// <summary>Adds a number to the last section; null for one that is not available.</summary>
        /// <exception cref="InvalidOperationException">No section was started.</exception>
        public void AddNumber(string name, double? value) => Last().Numbers.Add(new KeyValuePair<string, double?>(name, value));

        /// <summary>Adds a sentence to the last section.</summary>
        /// <exception cref="InvalidOperationException">No section was started.</exception>
        public void AddNote(string text) => Last().Notes.Add(OneLine(text));

        /// <summary>Whether section <paramref name="section"/> has a number <paramref name="name"/>, and which; null when it was not available.</summary>
        public bool TryGetNumber(string section, string name, out double? value)
        {
            foreach (var candidate in sections)
            {
                if (candidate.Name != section)
                {
                    continue;
                }

                foreach (var number in candidate.Numbers)
                {
                    if (number.Key == name)
                    {
                        value = number.Value;
                        return true;
                    }
                }
            }

            value = null;
            return false;
        }

        /// <summary>The file's lines, with the change of every number against <paramref name="earlier"/>; null for no earlier file.</summary>
        public IReadOnlyList<string> Lines(NumberReport earlier)
        {
            var lines = new List<string>();
            foreach (var fact in facts)
            {
                lines.Add(fact.Key + NameSeparator + fact.Value);
            }

            foreach (var section in sections)
            {
                lines.Add(string.Empty);
                lines.Add(SectionStart + section.Name + SectionEnd);
                lines.AddRange(section.Notes);
                foreach (var number in section.Numbers)
                {
                    lines.Add(number.Key + NameSeparator + Text(number.Value) + Change(earlier, section.Name, number));
                }
            }

            return lines;
        }

        /// <summary>Reads back what <see cref="Lines"/> wrote. Never throws for a line it does not know; it is skipped.</summary>
        public static NumberReport Parse(IEnumerable<string> lines)
        {
            if (lines == null)
            {
                throw new ArgumentNullException(nameof(lines));
            }

            var report = new NumberReport();
            foreach (var line in lines)
            {
                if (line.Length > 1 && line[0] == SectionStart && line[line.Length - 1] == SectionEnd)
                {
                    report.AddSection(line.Substring(1, line.Length - 2));
                    continue;
                }

                // An asset's path may hold the separator; the number never does.
                var isFact = report.sections.Count == 0;
                var at = isFact ? line.IndexOf(NameSeparator, StringComparison.Ordinal) : SeparatorBeforeNumber(line);
                if (at <= 0)
                {
                    continue;
                }

                var name = line.Substring(0, at);
                var text = line.Substring(at + NameSeparator.Length);
                if (isFact)
                {
                    report.AddFact(name, text);
                }
                else if (TryReadNumber(text, out var value))
                {
                    report.AddNumber(name, value);
                }
            }

            return report;
        }

        /// <summary>
        /// Writes the report into <paramref name="folder"/> twice: dated, as
        /// <paramref name="datedPrefix"/> and <paramref name="now"/>, and as
        /// <paramref name="latestName"/>, whose earlier content is read first
        /// and is what the changes are against. False with the reason when a
        /// file cannot be read or written.
        /// </summary>
        /// <param name="report">The report; the date of the file compared with is added to its facts.</param>
        /// <param name="folder">The full path of the folder, made when missing.</param>
        /// <param name="datedPrefix">The start of the dated file's name.</param>
        /// <param name="latestName">The name of the file that is always the last run's.</param>
        /// <param name="now">The local time of the run.</param>
        /// <param name="path">The dated file's path.</param>
        /// <param name="error">Why nothing, or not everything, was written.</param>
        public static bool TryWrite(
            NumberReport report, string folder, string datedPrefix, string latestName, DateTime now, out string path, out string error)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            path = Path.Combine(folder, datedPrefix + now.ToString(DateFormat, CultureInfo.InvariantCulture) + TextExtension);
            try
            {
                Directory.CreateDirectory(folder);
                var latest = Path.Combine(folder, latestName);
                var earlier = File.Exists(latest) ? Parse(File.ReadAllLines(latest)) : null;
                report.AddFact("compared with", earlier == null ? "nothing, there is no earlier file" : $"the file of {earlier.Fact(DateFact) ?? "an unknown date"}");
                foreach (var fact in earlier == null ? Array.Empty<string>() : report.DifferentConditions(earlier))
                {
                    report.AddFact("careful", fact);
                }

                var lines = report.Lines(earlier);
                File.WriteAllLines(path, lines);
                File.WriteAllLines(latest, lines);
                error = null;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>Adds a fact that must be the same in two files for their numbers to compare; a difference is written into the later one.</summary>
        public void AddCondition(string name, string text)
        {
            conditions.Add(name);
            AddFact(name, text);
        }

        private string[] DifferentConditions(NumberReport earlier)
        {
            var different = new List<string>();
            foreach (var name in conditions)
            {
                var before = earlier.Fact(name);
                if (before != Fact(name))
                {
                    different.Add($"the earlier file has another {name} ({before ?? NotAvailable}), so the changes below say little");
                }
            }

            return different.ToArray();
        }

        private Section Last() =>
            sections.Count > 0 ? sections[sections.Count - 1] : throw new InvalidOperationException("Start a section first.");

        private static string Change(NumberReport earlier, string section, KeyValuePair<string, double?> number)
        {
            if (earlier == null)
            {
                return string.Empty;
            }

            if (!earlier.TryGetNumber(section, number.Key, out var before))
            {
                return " (not in the earlier file)";
            }

            if (!before.HasValue || !number.Value.HasValue)
            {
                return $" (before {Text(before)})";
            }

            var difference = number.Value.Value - before.Value;
            var percent = before.Value == 0.0
                ? string.Empty
                : $", {Signed(difference / before.Value * 100.0, "0.#")}%";
            return $" (before {Text(before)}, {Signed(difference, NumberFormat)}{percent})";
        }

        private static string Signed(double value, string format)
        {
            var text = value.ToString(format, CultureInfo.InvariantCulture);
            return value > 0.0 && text != "0" ? "+" + text : text == "-0" ? "0" : text;
        }

        private static string Text(double? value) =>
            value.HasValue ? value.Value.ToString(NumberFormat, CultureInfo.InvariantCulture) : NotAvailable;

        // The last separator whose right side starts with a number.
        private static int SeparatorBeforeNumber(string line)
        {
            for (var at = line.LastIndexOf(NameSeparator, StringComparison.Ordinal);
                 at > 0;
                 at = line.LastIndexOf(NameSeparator, at - 1, StringComparison.Ordinal))
            {
                if (TryReadNumber(line.Substring(at + NameSeparator.Length), out _))
                {
                    return at;
                }
            }

            return -1;
        }

        private static bool TryReadNumber(string text, out double? value)
        {
            value = null;
            if (text.StartsWith(NotAvailable, StringComparison.Ordinal))
            {
                return true;
            }

            var end = text.IndexOf(' ');
            var first = end < 0 ? text : text.Substring(0, end);
            if (!double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out var read))
            {
                return false;
            }

            value = read;
            return true;
        }

        private static string OneLine(string text) => (text ?? string.Empty).Replace("\r", string.Empty).Replace('\n', ' ');

        private sealed class Section
        {
            public Section(string name)
            {
                Name = name;
            }

            public string Name { get; }

            public List<string> Notes { get; } = new List<string>();

            public List<KeyValuePair<string, double?>> Numbers { get; } = new List<KeyValuePair<string, double?>>();
        }
    }
}
