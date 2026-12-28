namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>One token bucket for each client, checked before the request can use any room.</summary>
    public sealed class RateLimitedServer
    {
        private readonly Inbox inbox;
        private readonly TokenBucket[] buckets;
        private readonly int burst;

        public RateLimitedServer(Inbox inbox, int clients, int burst, double tokensPerSecond, double now)
        {
            this.inbox = inbox;
            this.burst = burst;
            buckets = new TokenBucket[clients];
            for (int i = 0; i < clients; i++) buckets[i] = new TokenBucket(burst, tokensPerSecond, now);
        }

        public double Tokens(int client, double now) => buckets[client].Tokens(now);

        public Arrival Receive(int client, double now)
        {
            if (!buckets[client].TryTake(now)) return Arrival.Refused;
            return inbox.TryAdd(client, now) ? Arrival.Queued : Arrival.Dropped;
        }

        /// <summary>New refill rate. Nobody gets free tokens by the change.</summary>
        public void SetRate(double tokensPerSecond, double now)
        {
            for (int i = 0; i < buckets.Length; i++)
            {
                double had = buckets[i].Tokens(now);
                buckets[i] = new TokenBucket(burst, tokensPerSecond, now);
                // A new bucket is full: take out until it holds no more whole tokens than before
                for (int extra = burst - (int)had; extra > 0; extra--) buckets[i].TryTake(now);
            }
        }
    }
}
