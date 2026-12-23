using GateRush.UI;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="NameEdit"/>: the field is being edited
    /// exactly while it has the focus, for the refresh and for Escape alike,
    /// and the Escape that ended an edit does not also close the overlay.
    /// </summary>
    public class NameEditTests
    {
        private const int EndFrame = 40;

        [Test]
        public void TakesEscape_FieldFocused_IsTrue()
        {
            Assert.IsTrue(new NameEdit().TakesEscape(true, EndFrame));
        }

        [Test]
        public void TakesEscape_FrameTheEditEndedIn_IsTrue()
        {
            var edit = new NameEdit();

            edit.ReportEnded(EndFrame);

            Assert.IsTrue(edit.TakesEscape(false, EndFrame));
        }

        [Test]
        public void TakesEscape_FrameAfterTheEditEnded_IsFalse()
        {
            var edit = new NameEdit();

            edit.ReportEnded(EndFrame);

            Assert.IsFalse(edit.TakesEscape(false, EndFrame + 1), "the next Escape closes the overlay");
        }

        [Test]
        public void TakesEscape_NeverEdited_IsFalseFromTheFirstFrame()
        {
            Assert.IsFalse(new NameEdit().TakesEscape(false, 0));
        }

        [Test]
        public void IsEditing_FieldFocusedAgainAfterAnEditEnded_IsTrue()
        {
            // Enter ends the edit and keeps the field selected, so a click
            // starts the next one with no new selection. Only the focus tells.
            var edit = new NameEdit();
            edit.ReportEnded(EndFrame);

            Assert.IsTrue(NameEdit.IsEditing(true));
            Assert.IsTrue(edit.TakesEscape(true, EndFrame + 1));
        }

        [Test]
        public void IsEditing_FieldNotFocused_IsFalse()
        {
            Assert.IsFalse(NameEdit.IsEditing(false));
        }
    }
}
