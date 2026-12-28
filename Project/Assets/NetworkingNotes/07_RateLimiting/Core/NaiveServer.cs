namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>Takes every request while there is room: who sends most, gets most.</summary>
    public sealed class NaiveServer
    {
        private readonly Inbox inbox;

        public NaiveServer(Inbox inbox) => this.inbox = inbox;

        public Arrival Receive(int client, double now) => inbox.TryAdd(client, now) ? Arrival.Queued : Arrival.Dropped;
    }
}
