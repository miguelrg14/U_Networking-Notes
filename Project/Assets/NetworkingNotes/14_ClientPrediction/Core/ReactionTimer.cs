namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Time from a key going down until the player on screen moves.</summary>
    public sealed class ReactionTimer
    {
        private double pressedAt;
        private bool held;

        public bool Waiting { get; private set; }

        /// <summary>In seconds; negative until the first movement.</summary>
        public double Last { get; private set; } = -1;

        public double WaitingFor(double now) => Waiting ? now - pressedAt : 0;

        public void Step(bool keyDown, bool moved, double now)
        {
            if (keyDown && !held)
            {
                Waiting = true;
                pressedAt = now;
            }
            held = keyDown;
            if (!Waiting || !moved) return;
            Waiting = false;
            Last = now - pressedAt;
        }
    }
}
