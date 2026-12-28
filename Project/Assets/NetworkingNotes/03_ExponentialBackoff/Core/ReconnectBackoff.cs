using System;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>How long to wait before the next try: up to twice as long each time, and a random part of it.</summary>
    public sealed class ReconnectBackoff
    {
        private readonly double first, longest;
        private readonly Random random;

        public ReconnectBackoff(double first, double longest, Random random)
        {
            this.first = first;
            this.longest = longest;
            this.random = random;
        }

        public int Tries { get; private set; }

        public double NextDelay()
        {
            double limit = Math.Min(longest, first * Math.Pow(2, Tries++));
            // Half of it is luck: clients that fell together must not come back together
            return limit * (0.5 + 0.5 * random.NextDouble());
        }

        /// <summary>Call after a connection that worked.</summary>
        public void Reset() => Tries = 0;
    }
}
