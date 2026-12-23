using System;
using System.Collections.Generic;
using GateRush.UI.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 53's <see cref="SettingsRun"/> without touching a real
    /// setting: a setting that has its value is not written, one that has not
    /// is written once and told, a second run changes nothing, and the run
    /// stops at a setting that does not take its value or throws.
    /// </summary>
    public class SettingsRunTests
    {
        private const string Wanted = "wanted";
        private const string Other = "other";

        private Dictionary<string, string> values;
        private List<string> written;

        [SetUp]
        public void SetUp()
        {
            values = new Dictionary<string, string>();
            written = new List<string>();
        }

        [Test]
        public void Apply_SettingHasItsValue_WritesNothing()
        {
            var setting = Setting("a", Wanted);

            var outcome = SettingsRun.Apply(new[] { setting });

            Assert.IsEmpty(written);
            Assert.IsEmpty(outcome.Changes);
            Assert.IsNull(outcome.Failure);
        }

        [Test]
        public void Apply_SettingDiffers_WritesItAndTellsBothValues()
        {
            var setting = Setting("a", Other);

            var outcome = SettingsRun.Apply(new[] { setting });

            CollectionAssert.AreEqual(new[] { "a" }, written);
            Assert.That(outcome.Changes, Has.Exactly(1).Contains("a").And.Contains(Other).And.Contains(Wanted));
            Assert.IsNull(outcome.Failure);
        }

        [Test]
        public void Apply_Twice_ChangesNothingTheSecondTime()
        {
            var settings = new[] { Setting("a", Other), Setting("b", Wanted), Setting("c", Other) };
            SettingsRun.Apply(settings);
            written.Clear();

            var second = SettingsRun.Apply(settings);

            Assert.IsEmpty(written);
            Assert.IsEmpty(second.Changes);
        }

        [Test]
        public void Apply_SettingDoesNotTakeItsValue_StopsAndNamesWhatWasNotReached()
        {
            values["stuck"] = Other;
            var stuck = new WantedSetting("stuck", Wanted, () => values["stuck"], () => written.Add("stuck"));

            var outcome = SettingsRun.Apply(new[] { Setting("a", Other), stuck, Setting("c", Other) });

            Assert.That(outcome.Failure, Does.Contain("stuck"));
            Assert.IsNull(outcome.Exception);
            Assert.That(outcome.Changes, Has.Exactly(1).Contains("a"));
            CollectionAssert.AreEqual(new[] { "c" }, outcome.NotReached);
            CollectionAssert.DoesNotContain(written, "c");
        }

        [Test]
        public void Apply_SettingThrows_StopsWithTheException()
        {
            var thrown = new InvalidOperationException("no such file");
            var broken = new WantedSetting("broken", Wanted, () => throw thrown, () => { });

            var outcome = SettingsRun.Apply(new[] { broken, Setting("b", Other) });

            Assert.AreSame(thrown, outcome.Exception);
            Assert.That(outcome.Failure, Does.Contain("broken").And.Contains(thrown.Message));
            CollectionAssert.AreEqual(new[] { "b" }, outcome.NotReached);
        }

        [Test]
        public void Report_NothingChanged_SaysSo()
        {
            var outcome = SettingsRun.Apply(new[] { Setting("a", Wanted) });

            var report = WebBuildSettings.Report(outcome);

            Assert.That(report, Does.Contain("Nothing to change"));
        }

        [Test]
        public void Report_StoppedRun_NamesTheFailureTheChangesAndTheRest()
        {
            values["stuck"] = Other;
            var stuck = new WantedSetting("stuck", Wanted, () => values["stuck"], () => { });
            var outcome = SettingsRun.Apply(new[] { Setting("first", Other), stuck, Setting("last", Other) });

            var report = WebBuildSettings.Report(outcome);

            Assert.That(report, Does.Contain("stuck").And.Contains("first").And.Contains("last"));
            Assert.That(report, Does.Not.Contain("Nothing to change"));
        }

        private WantedSetting Setting(string name, string value)
        {
            values[name] = value;
            return new WantedSetting(name, Wanted, () => values[name], () =>
            {
                written.Add(name);
                values[name] = Wanted;
            });
        }
    }
}
