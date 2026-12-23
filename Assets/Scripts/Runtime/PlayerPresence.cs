namespace GateRush.Runtime
{
    /// <summary>
    /// Whether the player is away from the game (Module 52): the game lost
    /// focus or was paused, and nothing has said since that they are back.
    /// The countdown is held while they are.
    /// </summary>
    /// <remarks>
    /// <para><b>The last report wins.</b> There is one flag, not one for focus
    /// and one for the pause, because a browser may report the start of an
    /// absence one way and its end the other, or not report the end at all: a
    /// press on the game always ends it.</para>
    /// <para><b>Starts as here.</b> A web game may start without focus and
    /// never be told so. The current focus is never asked for, so such a game
    /// runs as one that has focus.</para>
    /// </remarks>
    public sealed class PlayerPresence
    {
        /// <summary>True from a report that the player left until one that they are back.</summary>
        public bool IsAway { get; private set; }

        /// <summary>The game gained or lost focus.</summary>
        public void ReportFocus(bool hasFocus)
        {
            IsAway = !hasFocus;
        }

        /// <summary>The game was paused or resumed.</summary>
        public void ReportPause(bool isPaused)
        {
            IsAway = isPaused;
        }

        /// <summary>The player pressed on the game, so they are here whatever was reported.</summary>
        public void ReportPress()
        {
            IsAway = false;
        }
    }
}
