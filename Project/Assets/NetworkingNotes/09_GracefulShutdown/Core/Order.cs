namespace NetworkingNotes.D09_GracefulShutdown
{
    /// <summary>A purchase the server accepted: paid, and not safe until it is saved.</summary>
    public readonly struct Order
    {
        public Order(int client, double startedAt, double doneAt)
        {
            Client = client;
            StartedAt = startedAt;
            DoneAt = doneAt;
        }

        public int Client { get; }
        public double StartedAt { get; }
        public double DoneAt { get; }
    }
}
