using System;
using System.Collections.Generic;
using System.Text;

namespace GateRush.Editor
{
    /// <summary>How one test ended, as the report counts it.</summary>
    public enum TestOutcome
    {
        /// <summary>It passed.</summary>
        Passed,

        /// <summary>It failed, or its fixture's set-up did.</summary>
        Failed,

        /// <summary>It was skipped or ignored.</summary>
        Skipped,

        /// <summary>It ended without a verdict.</summary>
        Inconclusive
    }

    /// <summary>
    /// One node of a finished run: a test, or a fixture or namespace holding
    /// tests. Plain data, so <see cref="TestResultsReport"/> can be tested
    /// without running the Test Runner.
    /// </summary>
    public sealed class TestResultNode
    {
        /// <summary>Creates a node; <paramref name="children"/> is empty for a test.</summary>
        public TestResultNode(
            string fullName, TestOutcome outcome, string message, string stackTrace, IReadOnlyList<TestResultNode> children)
        {
            FullName = fullName ?? string.Empty;
            Outcome = outcome;
            Message = message ?? string.Empty;
            StackTrace = stackTrace ?? string.Empty;
            Children = children ?? Array.Empty<TestResultNode>();
        }

        /// <summary>The test's full name, namespace and fixture included.</summary>
        public string FullName { get; }

        /// <summary>How it ended.</summary>
        public TestOutcome Outcome { get; }

        /// <summary>The failure or skip message; empty when there is none.</summary>
        public string Message { get; }

        /// <summary>The stack trace of a failure; empty when there is none.</summary>
        public string StackTrace { get; }

        /// <summary>The tests and groups under this one; empty for a test.</summary>
        public IReadOnlyList<TestResultNode> Children { get; }
    }

    /// <summary>
    /// The text <i>Gate Rush → Dev → Run Tests And Save Results</i> writes
    /// (Module 50): one line with the counts of passed, failed, skipped and
    /// inconclusive tests, then every failed test with its full name, its
    /// message and the first line of its stack trace. Only tests are counted,
    /// never the fixtures and namespaces that hold them.
    /// </summary>
    public static class TestResultsReport
    {
        private const string Indent = "  ";

        /// <summary>The report for the run whose root is <paramref name="root"/>.</summary>
        public static string Format(TestResultNode root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            var tests = new List<TestResultNode>();
            CollectTests(root, tests);

            int passed = 0, failed = 0, skipped = 0, inconclusive = 0;
            foreach (var test in tests)
            {
                switch (test.Outcome)
                {
                    case TestOutcome.Passed:
                        passed++;
                        break;
                    case TestOutcome.Failed:
                        failed++;
                        break;
                    case TestOutcome.Skipped:
                        skipped++;
                        break;
                    default:
                        inconclusive++;
                        break;
                }
            }

            var text = new StringBuilder();
            text.Append($"Edit Mode tests: {tests.Count} run, {passed} passed, {failed} failed, {skipped} skipped, {inconclusive} inconclusive.\n");
            foreach (var test in tests)
            {
                if (test.Outcome != TestOutcome.Failed)
                {
                    continue;
                }

                text.Append('\n').Append("FAILED ").Append(test.FullName).Append('\n');
                foreach (var line in Lines(test.Message))
                {
                    text.Append(Indent).Append(line).Append('\n');
                }

                var frame = FirstLine(test.StackTrace);
                if (frame.Length > 0)
                {
                    text.Append(Indent).Append(frame).Append('\n');
                }
            }

            return text.ToString();
        }

        /// <summary>The one-line summary of the counts, for the Console.</summary>
        public static string Summary(TestResultNode root)
        {
            var report = Format(root);
            return report.Substring(0, report.IndexOf('\n'));
        }

        private static void CollectTests(TestResultNode node, List<TestResultNode> tests)
        {
            if (node.Children.Count == 0)
            {
                tests.Add(node);
                return;
            }

            foreach (var child in node.Children)
            {
                CollectTests(child, tests);
            }
        }

        private static IEnumerable<string> Lines(string text)
        {
            foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
            {
                var trimmed = line.TrimEnd();
                if (trimmed.Length > 0)
                {
                    yield return trimmed;
                }
            }
        }

        private static string FirstLine(string text)
        {
            foreach (var line in Lines(text))
            {
                return line.Trim();
            }

            return string.Empty;
        }
    }
}
