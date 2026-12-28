namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Sends the keys and waits: the player moves when the answer arrives.</summary>
    public sealed class NaiveClient
    {
        private int sent;

        public NaiveClient(PlayerState start) => State = start;

        public PlayerState State { get; private set; }

        public InputMessage Press(MoveInput input) => new InputMessage(++sent, input);

        public void Receive(StateMessage message) => State = message.State;
    }
}
