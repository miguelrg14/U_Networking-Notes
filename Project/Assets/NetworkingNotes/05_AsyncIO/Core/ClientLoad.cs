using System;
using System.Collections.Generic;

namespace NetworkingNotes.D05_AsyncIO
{
    /// <summary>
    /// Each client sends a request every few seconds, on its own schedule. Simplified: it does not
    /// wait for the answer before the next one, so both servers get exactly the same requests.
    /// </summary>
    public sealed class ClientLoad
    {
        public const double Interval = 4;

        private readonly double[] next;
        private int sent;

        public ClientLoad(int clients, int seed)
        {
            var random = new Random(seed);
            next = new double[clients];
            for (int i = 0; i < clients; i++) next[i] = random.NextDouble() * Interval;
        }

        public void Send(double now, Server server)
        {
            for (int i = 0; i < next.Length; i++)
            {
                if (next[i] > now) continue;
                next[i] += Interval;
                server.Add(new Request(++sent));
            }
        }
    }
}
