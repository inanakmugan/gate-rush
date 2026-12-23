using GateRush.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers the text of <i>Run Tests And Save Results</i> (Module 50): the
    /// counts are of tests alone, never of the groups holding them, and every
    /// failure is listed with its full name, its message and the first line
    /// of its stack trace, and nothing else is.
    /// </summary>
    public class TestResultsReportTests
    {
        private static TestResultNode Test(string name, TestOutcome outcome, string message = "", string stack = "") =>
            new TestResultNode(name, outcome, message, stack, null);

        private static TestResultNode Group(string name, TestOutcome outcome, params TestResultNode[] children) =>
            new TestResultNode(name, outcome, string.Empty, string.Empty, children);

        [Test]
        public void Format_MixedRun_CountsOnlyTheTests()
        {
            var root = Group(
                "Run", TestOutcome.Failed,
                Group("A", TestOutcome.Passed, Test("A.One", TestOutcome.Passed), Test("A.Two", TestOutcome.Passed)),
                Group(
                    "B", TestOutcome.Failed, Test("B.One", TestOutcome.Failed, "boom"), Test("B.Two", TestOutcome.Skipped),
                    Test("B.Three", TestOutcome.Inconclusive)));

            var report = TestResultsReport.Format(root);

            StringAssert.StartsWith("Edit Mode tests: 5 run, 2 passed, 1 failed, 1 skipped, 1 inconclusive.", report);
        }

        [Test]
        public void Format_Failure_ListsItsNameMessageAndFirstStackLine()
        {
            var root = Group(
                "Run", TestOutcome.Failed,
                Test("Fixture.Breaks", TestOutcome.Failed, "Expected 1\r\nBut was 2", "  at Fixture.Breaks () in A.cs:3\n  at Other ()"));

            var report = TestResultsReport.Format(root);

            StringAssert.Contains("FAILED Fixture.Breaks\n  Expected 1\n  But was 2\n  at Fixture.Breaks () in A.cs:3\n", report);
            StringAssert.DoesNotContain("at Other", report);
        }

        [Test]
        public void Format_PassedAndSkippedTests_AreNotListed()
        {
            var root = Group("Run", TestOutcome.Passed, Test("Fixture.Fine", TestOutcome.Passed), Test("Fixture.Later", TestOutcome.Skipped, "ignored"));

            var report = TestResultsReport.Format(root);

            StringAssert.DoesNotContain("Fixture.Fine", report);
            StringAssert.DoesNotContain("Fixture.Later", report);
        }

        [Test]
        public void Summary_IsTheFirstLineAlone()
        {
            var root = Group("Run", TestOutcome.Failed, Test("Fixture.Breaks", TestOutcome.Failed, "boom"));

            var summary = TestResultsReport.Summary(root);

            Assert.AreEqual("Edit Mode tests: 1 run, 0 passed, 1 failed, 0 skipped, 0 inconclusive.", summary);
        }
    }
}
