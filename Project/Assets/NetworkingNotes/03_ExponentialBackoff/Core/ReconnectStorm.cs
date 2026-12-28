using System;
using System.Collections.Generic;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>Sixty clients lose a server that restarts, advanced in fixed steps.</summary>
    public sealed class ReconnectStorm
    {
        public const int ClientCount = 60;
        public const double Step = 0.05, Travel = 0.3, FirstWait = 0.5, LongestWait = 8;

        private static readonly int windowSteps = (int)Math.Round(RestartingServer.Window / Step);

        private readonly ReconnectClient[] clients = new ReconnectClient[ClientCount];
        private readonly List<ReconnectClient> door = new List<ReconnectClient>();
        private readonly Queue<double> recent = new Queue<double>();
        private int steps;
        private double downAt;

        /// <summary>With backoff false the clients use NaiveReconnect.</summary>
        public ReconnectStorm(bool backoff, bool jitter = true)
        {
            Random random = jitter ? new Random(5) : new NoJitter();
            for (int i = 0; i < clients.Length; i++)
            {
                if (backoff)
                {
                    var policy = new ReconnectBackoff(FirstWait, LongestWait, random);
                    clients[i] = new ReconnectClient(policy.NextDelay, policy.Reset);
                }
                else clients[i] = new ReconnectClient(new NaiveReconnect().NextDelay);
            }
        }

        public RestartingServer Server { get; } = new RestartingServer();
        public IReadOnlyList<ReconnectClient> Clients => clients;
        public double Now => steps * Step;

        /// <summary>Counted since the last restart.</summary>
        public int Tries { get; private set; }
        public int Refused { get; private set; }
        public int Connected { get; private set; } = ClientCount;

        /// <summary>Tries that reached the server in the last second.</summary>
        public int TriesPerSecond => recent.Count;

        /// <summary>Tries and accepted ones of the last window that had any.</summary>
        public int LastWindowTries { get; private set; }
        public int LastWindowAccepted { get; private set; }

        /// <summary>Seconds from the server being up again until the last client got in. Null until then.</summary>
        public double? RecoveredAfter { get; private set; }

        public bool Down => !Server.IsUp(Now);

        /// <summary>Time since the clients lost the server, until all are back.</summary>
        public double Elapsed => Now - downAt;

        public void Restart(double downtime)
        {
            downAt = Now;
            Server.Restart(downtime, Now);
            Tries = Refused = Connected = 0;
            RecoveredAfter = null;
            door.Clear();
            foreach (ReconnectClient client in clients) client.Drop(Now);
        }

        public void Advance()
        {
            steps++;
            // A small margin, or rounding would move an event one step later
            double due = Now + 1e-9;
            foreach (ReconnectClient client in clients)
            {
                if (client.State == ClientState.Connected || client.State == ClientState.AtDoor || client.Until > due) continue;
                if (client.State == ClientState.Waiting) client.Try(Now, Travel);
                else if (client.State == ClientState.Trying)
                {
                    client.Arrive(Now);
                    door.Add(client);
                    recent.Enqueue(Now);
                    Tries++;
                }
                else
                {
                    client.Hear(Now);
                    if (client.State != ClientState.Connected) continue;
                    if (++Connected == ClientCount) RecoveredAfter = Math.Max(0, Now - Server.UpAt);
                }
            }
            while (recent.Count > 0 && recent.Peek() <= due - 1) recent.Dequeue();
            if (steps % windowSteps == 0) AnswerDoor();
        }

        private void AnswerDoor()
        {
            if (door.Count == 0) return;
            LastWindowTries = door.Count;
            LastWindowAccepted = Server.Accepts(door.Count, Now);
            for (int i = 0; i < door.Count; i++) door[i].Answer(i < LastWindowAccepted, Now, Travel);
            Refused += door.Count - LastWindowAccepted;
            door.Clear();
        }
    }
}
