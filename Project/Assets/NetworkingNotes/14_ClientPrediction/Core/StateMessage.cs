namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Server to client: the position, and the number of the last input it includes.</summary>
    public readonly struct StateMessage
    {
        public readonly int LastInput;
        public readonly PlayerState State;

        public StateMessage(int lastInput, PlayerState state)
        {
            LastInput = lastInput;
            State = state;
        }
    }
}
