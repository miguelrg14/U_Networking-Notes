namespace NetworkingNotes.D07_RateLimiting
{
    public readonly struct Request
    {
        public Request(int client, double arrivedAt)
        {
            Client = client;
            ArrivedAt = arrivedAt;
        }

        public int Client { get; }
        public double ArrivedAt { get; }
    }
}
