using GateRush.Runtime;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="DragInput"/>: only a release that was seen
    /// ends a drag as a move; a touch the system took away, a pointer found up
    /// or gone, and a press over an open drag cancel it.
    /// </summary>
    public class DragInputTests
    {
        private static readonly PointerReading Pressed = new PointerReading(true, false, true, false);
        private static readonly PointerReading Down = new PointerReading(false, false, true, false);
        private static readonly PointerReading Released = new PointerReading(false, true, false, false);
        private static readonly PointerReading Up = new PointerReading(false, false, false, false);
        private static readonly PointerReading Cancelled = new PointerReading(false, true, false, true);
        private static readonly PointerReading Tapped = new PointerReading(true, true, false, false);
        private static readonly PointerReading ReleasedAndPressedAgain = new PointerReading(true, true, true, false);

        [Test]
        public void Decide_Press_BeginsAndFollows()
        {
            Assert.AreEqual(DragSteps.Begin | DragSteps.Follow, DragInput.Decide(Pressed, false));
        }

        [Test]
        public void Decide_StillDown_Follows()
        {
            Assert.AreEqual(DragSteps.Follow, DragInput.Decide(Down, true));
        }

        [Test]
        public void Decide_ReleaseSeen_Releases()
        {
            Assert.AreEqual(DragSteps.Release, DragInput.Decide(Released, true));
        }

        [Test]
        public void Decide_TouchTakenByTheSystem_CancelsAndNeverReleases()
        {
            // A cancelled touch also reads as released in that frame.
            Assert.AreEqual(DragSteps.Cancel, DragInput.Decide(Cancelled, true));
        }

        [Test]
        public void Decide_PointerFoundUpWithoutARelease_Cancels()
        {
            Assert.AreEqual(DragSteps.Cancel, DragInput.Decide(Up, true));
        }

        [Test]
        public void Decide_PointerGone_Cancels()
        {
            Assert.AreEqual(DragSteps.Cancel, DragInput.Decide(PointerReading.Missing, true));
        }

        [Test]
        public void Decide_PressOverAnOpenDrag_CancelsItAndBeginsAnew()
        {
            Assert.AreEqual(DragSteps.Cancel | DragSteps.Begin | DragSteps.Follow, DragInput.Decide(Pressed, true));
        }

        [Test]
        public void Decide_PressAndReleaseInOneFrame_BeginsAndReleases()
        {
            Assert.AreEqual(DragSteps.Begin | DragSteps.Release, DragInput.Decide(Tapped, false));
        }

        [Test]
        public void Decide_ReleaseAndPressInOneFrame_HoldsTheNewDrag()
        {
            Assert.AreEqual(
                DragSteps.Cancel | DragSteps.Begin | DragSteps.Follow, DragInput.Decide(ReleasedAndPressedAgain, true));
        }

        [Test]
        public void Decide_NoDragAndNoPress_DoesNothing()
        {
            foreach (var reading in new[] { Down, Released, Up, Cancelled, PointerReading.Missing })
            {
                Assert.AreEqual(DragSteps.None, DragInput.Decide(reading, false));
            }
        }
    }
}
