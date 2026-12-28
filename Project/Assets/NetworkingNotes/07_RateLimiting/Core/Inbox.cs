using System;
using System.Collections.Generic;

namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>Requests that wait for the server, which can only do some of them each second.</summary>
    public sealed class Inbox
    {
        private readonly List<Request> waiting = new List<Request>();
        private readonly double perSecond;
        private double ready;

        public Inbox(int capacity, double perSecond)
        {
            Capacity = capacity;
            this.perSecond = perSecond;
        }

        public int Capacity { get; }
        public IReadOnlyList<Request> Waiting => waiting;

        public bool TryAdd(int client, double now)
        {
            if (waiting.Count >= Capacity) return false;
            waiting.Add(new Request(client, now));
            return true;
        }

        /// <summary>Takes out, oldest first, what the server has time for in this step.</summary>
        public void Serve(double dt, List<Request> served)
        {
            ready += dt * perSecond;
            while (ready >= 1 && waiting.Count > 0)
            {
                served.Add(waiting[0]);
                waiting.RemoveAt(0);
                ready--;
            }
            // An idle server cannot save its time for later
            if (waiting.Count == 0) ready = Math.Min(ready, 1);
        }
    }
}
