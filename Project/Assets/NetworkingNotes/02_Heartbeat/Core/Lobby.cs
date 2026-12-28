using System;
using System.Collections.Generic;

namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>Seven players and a room for six, advanced in fixed steps.</summary>
    public sealed class Lobby
    {
        public const double Step = 0.05, SpikeSeconds = 4, RetryJoinEvery = 2;

        // One for the whole run: both modes see the players talk at the same moments
        private readonly Random random = new Random(3);
        private readonly GameClient[] clients = new GameClient[RoomServer.Places + 1];
        private int steps;
        private GameClient spiked;
        private double spikeEnds;

        public Lobby(RoomServer server)
        {
            Server = server;
            for (int i = 0; i < clients.Length; i++)
            {
                clients[i] = new GameClient(i) { ChatAt = 1 + random.NextDouble() * 6 };
                if (!server.TryJoin(clients[i], 0)) clients[i].JoinAt = 1;
            }
        }

        public RoomServer Server { get; }
        public IReadOnlyList<GameClient> Clients => clients;
        public double Now => steps * Step;

        /// <summary>The last player whose cable was pulled.</summary>
        public GameClient Pulled { get; private set; }

        public int FalseDrops { get; private set; }
        public int RefusedJoins { get; private set; }

        /// <summary>Places held by players who cannot be reached.</summary>
        public int Ghosts
        {
            get
            {
                int count = 0;
                foreach (Session session in Server.Sessions)
                    if (!session.Client.Plugged) count++;
                return count;
            }
        }

        /// <summary>Pulls the cable of the next connected player. Null if there is none.</summary>
        public GameClient Pull()
        {
            int first = Pulled == null ? 2 : Pulled.Id + 1;
            for (int i = 0; i < clients.Length; i++)
            {
                GameClient client = clients[(first + i) % clients.Length];
                if (!client.Plugged || client.Session == null) continue;
                client.Plugged = false;
                return Pulled = client;
            }
            return null;
        }

        public void PlugAll()
        {
            foreach (GameClient client in clients) client.Plugged = true;
        }

        /// <summary>One player's replies are late for a while. The player is still there.</summary>
        public GameClient LagSpike()
        {
            foreach (GameClient client in clients)
            {
                if (spiked != null || !client.Plugged || client.Session == null) continue;
                spiked = client;
                spikeEnds = Now + SpikeSeconds;
                return client;
            }
            return null;
        }

        /// <summary>Returns the sessions the server closed in this step.</summary>
        public List<Session> Advance()
        {
            steps++;
            if (spiked != null && Now >= spikeEnds) spiked = null;
            foreach (GameClient client in clients) Run(client);
            List<Session> closed = Server.Step(Now);
            foreach (Session session in closed)
            {
                if (session.Client.Plugged) FalseDrops++;
                session.Client.JoinAt = Now + RetryJoinEvery;
            }
            return closed;
        }

        private void Run(GameClient client)
        {
            bool chat = Now >= client.ChatAt;
            if (chat) client.ChatAt = Now + 4 + random.NextDouble() * 5;

            Session session = client.Session;
            if (session == null)
            {
                if (!client.Plugged || Now < client.JoinAt) return;
                client.JoinAt = Now + RetryJoinEvery;
                if (!Server.TryJoin(client, Now)) RefusedJoins++;
                return;
            }

            Connection connection = session.Connection;
            // The spike delays what this player sends from now on
            connection.ToServer.Latency = client == spiked ? SpikeSeconds : Connection.Latency;
            foreach (byte signal in connection.Receive(connection.ToClient, client, Now))
                if (signal == (byte)Signal.Ping) connection.Send(connection.ToServer, Signal.Pong, client, Now);
            if (chat) connection.Send(connection.ToServer, Signal.Chat, client, Now);
        }
    }
}
