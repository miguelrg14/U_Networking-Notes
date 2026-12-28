using System.Collections.Generic;

namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Moves at once, and corrects itself from what the server says.</summary>
    public sealed class PredictedClient
    {
        // Smaller differences cannot be seen
        private const float Tolerance = 0.001f;

        private readonly PendingInputs<MoveInput> pending = new PendingInputs<MoveInput>();

        public PredictedClient(PlayerState start) => State = Confirmed = start;

        /// <summary>What is drawn: the confirmed position plus the pending inputs.</summary>
        public PlayerState State { get; private set; }

        /// <summary>The last position the server sent.</summary>
        public PlayerState Confirmed { get; private set; }

        public int PendingCount => pending.Count;
        public IEnumerable<MoveInput> Pending => pending;
        public int Corrections { get; private set; }
        public float BiggestCorrection { get; private set; }

        public InputMessage Press(MoveInput input)
        {
            State = Movement.Apply(State, input);
            return new InputMessage(pending.Add(input), input);
        }

        /// <summary>Returns how far the drawn player had to be moved.</summary>
        public float Receive(StateMessage message)
        {
            PlayerState before = State;
            pending.Confirm(message.LastInput);
            State = Confirmed = message.State;
            foreach (MoveInput input in pending) State = Movement.Apply(State, input);

            float error = before.DistanceTo(State);
            if (error <= Tolerance) return 0f;
            Corrections++;
            if (error > BiggestCorrection) BiggestCorrection = error;
            return error;
        }
    }
}
