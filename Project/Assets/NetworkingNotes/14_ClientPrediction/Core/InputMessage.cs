namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Client to server: what was pressed, never where the player is.</summary>
    public readonly struct InputMessage
    {
        public readonly int Number;
        public readonly MoveInput Input;

        public InputMessage(int number, MoveInput input)
        {
            Number = number;
            Input = input;
        }
    }
}
