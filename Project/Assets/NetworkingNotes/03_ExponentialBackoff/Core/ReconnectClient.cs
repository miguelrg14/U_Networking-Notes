using System;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>One client: it waits, tries, and hears back. How long it waits comes from its policy.</summary>
    public sealed class ReconnectClient
    {
        private readonly Func<double> nextDelay;
        private readonly Action reset;

        public ReconnectClient(Func<double> nextDelay, Action reset = null)
        {
            this.nextDelay = nextDelay;
            this.reset = reset;
        }

        public ClientState State { get; private set; }
        public bool Accepted { get; private set; }

        /// <summary>Start and end of the current wait or trip.</summary>
        public double Since { get; private set; }
        public double Until { get; private set; }

        public void Drop(double now)
        {
            reset?.Invoke();
            Accepted = false;
            Go(ClientState.Waiting, now, nextDelay());
        }

        public void Try(double now, double travel) => Go(ClientState.Trying, now, travel);

        public void Arrive(double now) => Go(ClientState.AtDoor, now, 0);

        public void Answer(bool accepted, double now, double travel)
        {
            Accepted = accepted;
            Go(ClientState.Answered, now, travel);
        }

        public void Hear(double now)
        {
            if (Accepted) Go(ClientState.Connected, now, 0);
            else Go(ClientState.Waiting, now, nextDelay());
        }

        private void Go(ClientState state, double now, double seconds)
        {
            State = state;
            Since = now;
            Until = now + seconds;
        }
    }
}
