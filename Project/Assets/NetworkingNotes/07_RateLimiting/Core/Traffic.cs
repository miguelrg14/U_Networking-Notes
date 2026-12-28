using System;
using System.Collections.Generic;

namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>Five players: four send now and then, one floods. The same seed gives the same requests.</summary>
    public sealed class Traffic
    {
        public const int Clients = 5, Flooder = 2, BurstSize = 4;

        private readonly Random random;
        private readonly double[] wait = new double[Clients];
        private double flood;
        private int burst;

        public Traffic(int seed)
        {
            random = new Random(seed);
            for (int i = 0; i < Clients; i++) wait[i] = random.NextDouble();
        }

        public double FloodPerSecond { get; set; } = 30;

        /// <summary>The first player sends several requests at once in the next step.</summary>
        public void Burst() => burst = BurstSize;

        public void Step(double dt, List<(int Client, bool Burst)> sent)
        {
            for (int i = 0; i < Clients; i++)
            {
                if (i == Flooder) continue;
                wait[i] -= dt;
                if (wait[i] > 0) continue;
                // 0.6 to 1 second between the requests of a normal player
                wait[i] += 0.6 + 0.4 * random.NextDouble();
                sent.Add((i, false));
            }
            for (flood += dt * FloodPerSecond; flood >= 1; flood--) sent.Add((Flooder, false));
            for (; burst > 0; burst--) sent.Add((0, true));
        }
    }
}
