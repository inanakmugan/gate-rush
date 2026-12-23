namespace GateRush.Runtime
{
    /// <summary>
    /// Finds the moment the game's first screen has been drawn (Module 52):
    /// asked at the start of every frame from the first one the screen is up
    /// in, it answers yes once, in the frame after, when that first frame is
    /// complete.
    /// </summary>
    public sealed class FirstDrawnFrame
    {
        private int? firstFrame;
        private bool hasAnswered;

        /// <summary>
        /// Whether the first screen has just been drawn. True at most once.
        /// </summary>
        /// <param name="frame">The number of the frame that is starting.</param>
        public bool HasJustBeenDrawn(int frame)
        {
            if (hasAnswered)
            {
                return false;
            }

            firstFrame ??= frame;
            hasAnswered = frame > firstFrame.Value;
            return hasAnswered;
        }
    }
}
