namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Owns the true position. It can also move the player for reasons the client does not know yet.</summary>
    public sealed class AuthorityServer
    {
        private int lastInput;

        public AuthorityServer(PlayerState start) => State = start;

        public PlayerState State { get; private set; }

        public StateMessage Message => new StateMessage(lastInput, State);

        public void Receive(InputMessage message)
        {
            if (message.Number <= lastInput) return;
            lastInput = message.Number;
            State = Movement.Apply(State, message.Input);
        }

        /// <summary>An explosion, another player, a closed door: something only the server saw.</summary>
        public void Push(float x, float z) =>
            State = new PlayerState(State.X + x, State.Z + z);
    }
}
