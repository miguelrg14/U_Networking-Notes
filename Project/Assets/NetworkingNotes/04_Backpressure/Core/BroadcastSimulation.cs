using System;
using System.Collections.Generic;

namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>
    /// A server that sends 20 updates a second to four clients. Simplified: a client is only the
    /// number of messages a second that its connection takes out of the queue.
    /// </summary>
    public sealed class BroadcastSimulation
    {
        public const int Clients = 4, SlowClient = 0;
        public const int StepsPerSecond = 60, UpdatesPerSecond = 20;
        public const double StepSeconds = 1.0 / StepsPerSecond, FastRate = 60;

        private readonly IBroadcaster broadcaster;
        private readonly double[] credit = new double[Clients];
        private readonly StateUpdate?[] seen = new StateUpdate?[Clients];
        private readonly List<Delivery> delivered = new List<Delivery>();
        private int steps, sent;

        public BroadcastSimulation(IBroadcaster broadcaster) => this.broadcaster = broadcaster;

        /// <summary>Messages a second that the slow client reads.</summary>
        public double SlowRate { get; set; } = 6;

        public double Now => steps * StepSeconds;

        /// <summary>Messages read in the last step.</summary>
        public IReadOnlyList<Delivery> Delivered => delivered;

        public int Waiting(int client) => broadcaster.Waiting(client);

        public int TotalWaiting
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Clients; i++) total += Waiting(i);
                return total;
            }
        }

        /// <summary>How old the state on the screen of a client is, in seconds.</summary>
        public double Age(int client) => seen[client] is StateUpdate update ? Now - update.SentAt : 0;

        public void Step()
        {
            delivered.Clear();
            if (steps % (StepsPerSecond / UpdatesPerSecond) == 0) broadcaster.Broadcast(new StateUpdate(++sent, Now));
            steps++;
            for (int i = 0; i < Clients; i++)
            {
                // An idle connection does not save up its speed for later
                credit[i] = Math.Min(credit[i] + (i == SlowClient ? SlowRate : FastRate) * StepSeconds, 2);
                while (credit[i] >= 1 && broadcaster.TryRead(i, out StateUpdate update))
                {
                    credit[i]--;
                    seen[i] = update;
                    delivered.Add(new Delivery(i, update));
                }
            }
        }
    }
}
