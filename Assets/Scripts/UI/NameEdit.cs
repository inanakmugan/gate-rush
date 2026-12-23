namespace GateRush.UI
{
    /// <summary>
    /// Whether Profile's name field is being edited (Module 52): the one
    /// answer behind both leaving the typed text alone on a refresh and
    /// leaving Escape to the field.
    /// </summary>
    /// <remarks>
    /// Asked of the field's focus, not of the events that open and close an
    /// edit: after Enter the field stays selected, and pressing it again edits
    /// it once more without a new selection.
    /// </remarks>
    public sealed class NameEdit
    {
        // Before the first frame, so no frame is one an edit ended in.
        private const int Never = -1;

        private int endedFrame = Never;

        /// <summary>An edit ended in <paramref name="frame"/>.</summary>
        public void ReportEnded(int frame)
        {
            endedFrame = frame;
        }

        /// <summary>
        /// Whether the text is the player's just now, so a refresh leaves it.
        /// False from the moment the edit ends, so the name accepted or
        /// refused then is shown.
        /// </summary>
        public static bool IsEditing(bool isFieldFocused) => isFieldFocused;

        /// <summary>
        /// Whether an Escape pressed in <paramref name="frame"/> is the
        /// field's: it is being edited, or its edit ended in this very frame,
        /// which is what the same Escape looks like when the field read it
        /// first.
        /// </summary>
        public bool TakesEscape(bool isFieldFocused, int frame) => IsEditing(isFieldFocused) || frame == endedFrame;
    }
}
