namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>One snapshot of the world. Only the newest one matters to the player.</summary>
    public readonly struct StateUpdate
    {
        /// <summary>Simulated size of one message, in bytes.</summary>
        public const int Size = 1024;

        public readonly int Number;
        public readonly double SentAt;

        public StateUpdate(int number, double sentAt)
        {
            Number = number;
            SentAt = sentAt;
        }
    }
}
