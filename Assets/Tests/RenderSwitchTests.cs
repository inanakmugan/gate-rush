using System.Collections.Generic;
using GateRush.Capture.Editor;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 53's <see cref="RenderSwitch"/> over a plain value: it
    /// turns the setting the other way whichever way it stood, puts it back,
    /// can be put back on every way out, and tells when something else changed
    /// the setting in between. The last tests cover
    /// <see cref="BoardAtlasUse"/>, the line that says whether the board came
    /// from its atlas.
    /// </summary>
    public class RenderSwitchTests
    {
        private const string Page = "atlas page";
        private const string Rim = "a rim";

        private bool value;
        private int writes;

        [TestCase(true)]
        [TestCase(false)]
        public void Turn_EitherWay_IsTheOtherWayUntilRestored(bool start)
        {
            var toggle = Switch(start);

            toggle.Turn();
            var turned = value;
            toggle.Restore();

            Assert.AreEqual(!start, turned);
            Assert.AreEqual(start, value);
        }

        [Test]
        public void Turn_Twice_KeepsTheFirstValueToGoBackTo()
        {
            var toggle = Switch(true);
            toggle.Turn();

            toggle.Turn();
            toggle.Restore();

            Assert.IsTrue(value);
        }

        [Test]
        public void Restore_NotTurnedOrTwice_WritesNothingMore()
        {
            var toggle = Switch(true);
            toggle.Restore();
            var writesBefore = writes;
            toggle.Turn();
            toggle.Restore();
            var writesAfter = writes;

            toggle.Restore();

            Assert.AreEqual(0, writesBefore);
            Assert.AreEqual(writesAfter, writes);
        }

        [Test]
        public void IsStillTurned_SomethingElsePutItBack_IsFalse()
        {
            var toggle = Switch(true);
            toggle.Turn();
            var before = toggle.IsStillTurned;

            value = true;

            Assert.IsTrue(before);
            Assert.IsFalse(toggle.IsStillTurned);
        }

        [Test]
        public void Text_NoSpritePacked_SaysNotInUse()
        {
            var text = BoardAtlasUse.Text(new List<(bool, string)> { (false, Rim), (false, Rim) });

            Assert.That(text, Does.StartWith("not in use"));
        }

        [Test]
        public void Text_SomePacked_SaysInUseWithThePageAndTheOthers()
        {
            var text = BoardAtlasUse.Text(new List<(bool, string)> { (true, Page), (false, Rim), (true, Page) });

            Assert.That(text, Does.StartWith("in use, 2 of the board's 3").And.Contains(Page).And.Contains(Rim));
        }

        private RenderSwitch Switch(bool start)
        {
            value = start;
            writes = 0;
            return new RenderSwitch(() => value, next =>
            {
                writes++;
                value = next;
            });
        }
    }
}
