using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GateRush.UI.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="RebuildAllUi"/> (Module 50) with steps of its own:
    /// the four commands run in the owner's order; every input is checked
    /// before any step runs, an earlier step's output counting as there; a
    /// missing input runs nothing; and a failing step stops the rebuild,
    /// naming itself, the steps that finished and those that did not run.
    /// </summary>
    public class RebuildAllUiTests
    {
        private const string Written = "Assets/Written.asset";
        private const string Absent = "Assets/Absent.asset";

        [Test]
        public void Steps_Project_AreTheFourCommandsInTheOwnersOrder()
        {
            var names = RebuildAllUi.Steps().Select(step => step.Name).ToList();

            CollectionAssert.AreEqual(
                new[] { "Apply Theme Defaults", "Build UI Art", "Apply Hand-Made Prefab Settings", "Build UI Prefabs" }, names);
        }

        [Test]
        public void Execute_EveryStepSucceeds_RunsThemInOrderAndIsDone()
        {
            var log = new List<string>();
            var steps = new[] { new FakeStep("One", log), new FakeStep("Two", log), new FakeStep("Three", log) };

            var result = RebuildAllUi.Execute(steps);

            Assert.IsTrue(result.IsDone);
            CollectionAssert.AreEqual(new[] { "One", "Two", "Three" }, log);
            CollectionAssert.AreEqual(new[] { "One", "Two", "Three" }, result.Finished);
        }

        [Test]
        public void Execute_MissingInput_RunsNothingAndNamesTheStepAndTheInput()
        {
            var log = new List<string>();
            var steps = new[] { new FakeStep("One", log), new FakeStep("Two", log, needs: Absent) };

            var result = RebuildAllUi.Execute(steps);

            Assert.IsFalse(result.IsDone);
            CollectionAssert.IsEmpty(log, "no step ran");
            Assert.That(
                result.MissingInputs.Any(problem => problem.Contains("Two") && problem.Contains(Absent)), Is.True,
                string.Join(" | ", result.MissingInputs));
        }

        [Test]
        public void Execute_InputAnEarlierStepWrites_CountsItAsThere()
        {
            var log = new List<string>();
            var steps = new[] { new FakeStep("One", log, writes: Written), new FakeStep("Two", log, needs: Written) };

            var result = RebuildAllUi.Execute(steps);

            Assert.IsTrue(result.IsDone);
            CollectionAssert.AreEqual(new[] { "One", "Two" }, log);
        }

        [Test]
        public void Execute_InputALaterStepWrites_IsMissing()
        {
            var log = new List<string>();
            var steps = new[] { new FakeStep("One", log, needs: Written), new FakeStep("Two", log, writes: Written) };

            var result = RebuildAllUi.Execute(steps);

            Assert.IsFalse(result.IsDone);
            CollectionAssert.IsEmpty(log);
        }

        [TestCase(typeof(InvalidOperationException))]
        [TestCase(typeof(ArgumentException))]
        [TestCase(typeof(IOException))]
        public void Execute_StepThrows_StopsThereNamingTheFinishedAndTheNotRun(Type failure)
        {
            var log = new List<string>();
            var steps = new[] { new FakeStep("One", log), new FakeStep("Two", log, throws: failure), new FakeStep("Three", log) };

            var result = RebuildAllUi.Execute(steps);

            Assert.IsFalse(result.IsDone);
            CollectionAssert.AreEqual(new[] { "One", "Two" }, log, "Three did not run");
            CollectionAssert.AreEqual(new[] { "One" }, result.Finished);
            Assert.AreEqual("Two", result.FailedStep);
            Assert.AreEqual(FakeStep.FailureMessage, result.Failure);
            CollectionAssert.AreEqual(new[] { "Three" }, result.NotRun);
        }

        [Test]
        public void Describe_Stopped_NamesTheFailedStepItsReasonAndTheStepsNotRun()
        {
            var result = RebuildResult.Stopped(new[] { "One" }, "Two", "it broke.", new[] { "Three" });

            var text = result.Describe();

            StringAssert.Contains("Two", text);
            StringAssert.Contains("it broke.", text);
            StringAssert.Contains("Three did not run", text);
        }

        /// <summary>A step that records its run, needs at most one input, writes at most one output and may throw.</summary>
        private sealed class FakeStep : IRebuildStep
        {
            public const string FailureMessage = "the fake step failed.";

            private readonly List<string> log;
            private readonly string needs;
            private readonly Type throws;

            public FakeStep(string name, List<string> log, string needs = null, string writes = null, Type throws = null)
            {
                Name = name;
                this.log = log;
                this.needs = needs;
                this.throws = throws;
                Outputs = writes == null ? Array.Empty<string>() : new[] { writes };
            }

            public string Name { get; }

            public IReadOnlyList<string> Outputs { get; }

            public IReadOnlyList<string> CheckInputs(Func<string, bool> willExist) =>
                needs == null || willExist(needs) ? Array.Empty<string>() : new[] { $"{needs} is missing." };

            public void Run()
            {
                log.Add(Name);
                if (throws != null)
                {
                    throw (Exception)Activator.CreateInstance(throws, FailureMessage);
                }
            }
        }
    }
}
