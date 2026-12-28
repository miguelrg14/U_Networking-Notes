using System;

namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>Each request costs a token. Tokens come back at a fixed rate, so a short burst is fine and a flood is not.</summary>
    public sealed class TokenBucket
    {
        private readonly double capacity, perSecond;
        private double tokens, filledAt;

        public TokenBucket(double capacity, double perSecond, double now)
        {
            this.capacity = capacity;
            this.perSecond = perSecond;
            tokens = capacity;
            filledAt = now;
        }

        public double Tokens(double now) => Math.Min(capacity, tokens + (now - filledAt) * perSecond);

        public bool TryTake(double now)
        {
            tokens = Tokens(now);
            filledAt = now;
            if (tokens < 1) return false;
            tokens--;
            return true;
        }
    }
}
