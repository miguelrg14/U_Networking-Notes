using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NetworkingNotes.D02_Heartbeat;
using NetworkingNotes.D07_RateLimiting;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>
    /// The server of the game. It decides everything: clients only send directions. It runs on one thread
    /// and knows nothing about sockets, so the console server and the browser demo use the same one.
    /// </summary>
    public sealed class ArenaHost
    {
        private sealed class Session
        {
            public IMessageConnection Connection;
            public HeartbeatMonitor Heartbeat;
            public TokenBucket Bucket;
            public readonly Queue<(int Number, sbyte X, sbyte Z)> Inputs = new Queue<(int, sbyte, sbyte)>();
            public double ConnectedAt;
            public byte Id;
            public string Name;
            public float X, Z;
            public short Score;
            public int LastInput;
            public bool Playing => Name != null;
        }

        /// <summary>The id of a player is one byte, and 0 means nobody.</summary>
        public const int IdLimit = 255;

        private const double PingEvery = 2, Timeout = 6;
        // A connection that never says its name takes the place of a player
        private const double HelloTimeout = 5;
        // A client sends 20 inputs per second. The margin is for the ones that a slow network joins
        private const double MessageBurst = 60, MessagesPerSecond = 30;
        private const int MaxWaitingInputs = 10;

        private readonly int maxPlayers;
        private readonly Random random;
        private readonly Action<string> log;
        private readonly List<Session> sessions = new List<Session>();
        private readonly (float X, float Z)[] orbs = new (float, float)[ArenaRules.Orbs];
        private bool stopping;

        public ArenaHost(int maxPlayers, Random random, Action<string> log = null)
        {
            if (maxPlayers < 1 || maxPlayers > IdLimit) throw new ArgumentOutOfRangeException(nameof(maxPlayers));
            this.maxPlayers = maxPlayers;
            this.random = random;
            this.log = log ?? (_ => { });
            for (int i = 0; i < orbs.Length; i++) orbs[i] = RandomPlace();
        }

        public int Ticks { get; private set; }
        public int Connections => sessions.Count;
        public int Players => sessions.Count(session => session.Playing);
        public int Refused { get; private set; }

        public void Accept(IMessageConnection connection, double now)
        {
            string refusal = stopping ? "The server is closing" : sessions.Count >= maxPlayers ? "The server is full" : null;
            if (refusal != null)
            {
                connection.Send(ArenaProtocol.Goodbye(refusal));
                connection.Close();
                return;
            }
            sessions.Add(new Session
            {
                Connection = connection, ConnectedAt = now, Heartbeat = new HeartbeatMonitor(PingEvery, Timeout, now),
                Bucket = new TokenBucket(MessageBurst, MessagesPerSecond, now)
            });
        }

        /// <summary>Call it ArenaRules.TicksPerSecond times per second.</summary>
        public void Tick(double now)
        {
            Ticks++;
            // A copy, because any step can remove a session
            foreach (Session session in sessions.ToArray()) Read(session, now);
            foreach (Session session in sessions) Move(session);
            foreach (Session session in sessions.ToArray()) SendState(session);
        }

        /// <summary>Says goodbye to everybody and accepts nobody else. The connections close after the message leaves.</summary>
        public void Stop(string reason)
        {
            stopping = true;
            foreach (Session session in sessions.ToArray()) Kick(session, reason);
        }

        private void Read(Session session, double now)
        {
            try
            {
                while (session.Connection.TryReceive(out byte[] message))
                {
                    session.Heartbeat.Heard(now);
                    if (session.Bucket.TryTake(now)) Handle(session, message);
                    else Refused++;
                    // The message made the session leave
                    if (!sessions.Contains(session)) return;
                }
            }
            catch (InvalidDataException)
            {
                Kick(session, "Message not understood");
                return;
            }

            if (!session.Connection.IsOpen)
            {
                Leave(session, "left");
                return;
            }
            if (!session.Playing && now - session.ConnectedAt > HelloTimeout)
            {
                Kick(session, "No name");
                return;
            }
            switch (session.Heartbeat.Check(now))
            {
                case HeartbeatAction.SendPing: session.Connection.Send(ArenaProtocol.Ping()); break;
                case HeartbeatAction.Close: Kick(session, "No answer"); break;
            }
        }

        private void Handle(Session session, byte[] message)
        {
            PacketReader reader = ArenaProtocol.Open(message, out ArenaMessage kind);
            switch (kind)
            {
                case ArenaMessage.Hello when !session.Playing:
                    byte version = reader.Byte();
                    string name = reader.Text();
                    if (version != ArenaProtocol.Version) Kick(session, "Another version of the game");
                    else if (!ArenaProtocol.IsValidName(name)) Kick(session, "Name not valid");
                    else Join(session, name);
                    break;
                case ArenaMessage.Input when session.Playing:
                    session.Inputs.Enqueue((reader.Int(), (sbyte)reader.Byte(), (sbyte)reader.Byte()));
                    // Old inputs are dropped, not applied faster: more messages must never be more speed
                    if (session.Inputs.Count > MaxWaitingInputs) session.Inputs.Dequeue();
                    break;
                case ArenaMessage.Pong:
                    break;
                default:
                    throw new InvalidDataException("Message out of place: " + kind);
            }
        }

        private void Join(Session session, string name)
        {
            byte id = 1;
            while (sessions.Any(other => other.Id == id)) id++;
            session.Id = id;
            session.Name = name;
            (session.X, session.Z) = RandomPlace();
            session.Connection.Send(ArenaProtocol.Welcome(id));
            log(name + " joined as player " + id);
            SendRoster();
        }

        private void Move(Session session)
        {
            // One input per tick at most. No input means no movement
            if (session.Inputs.Count == 0) return;
            // Standing still needs no tick of its own: a queue that grew with a late packet shrinks here,
            // or everything this player does would stay late for ever
            while (session.Inputs.Count > 1 && session.Inputs.Peek().X == 0 && session.Inputs.Peek().Z == 0) session.Inputs.Dequeue();
            (int number, sbyte x, sbyte z) = session.Inputs.Dequeue();
            session.LastInput = number;
            ArenaRules.Move(ref session.X, ref session.Z, x, z);
            for (int i = 0; i < orbs.Length; i++)
            {
                if (!ArenaRules.Touches(session.X, session.Z, orbs[i].X, orbs[i].Z)) continue;
                session.Score++;
                orbs[i] = RandomPlace();
            }
        }

        private void SendState(Session session)
        {
            if (!session.Playing) return;
            var state = new ArenaState { Tick = Ticks, ConfirmedInput = session.LastInput };
            foreach (Session other in sessions)
                if (other.Playing) state.Players.Add(new PlayerState(other.Id, other.X, other.Z, other.Score));
            state.Orbs.AddRange(orbs);
            if (!session.Connection.Send(ArenaProtocol.State(state))) Leave(session, "was too slow or broke");
        }

        private void SendRoster()
        {
            byte[] roster = ArenaProtocol.Roster(sessions.Where(session => session.Playing)
                .ToDictionary(session => session.Id, session => session.Name));
            foreach (Session session in sessions)
                if (session.Playing) session.Connection.Send(roster);
        }

        private void Kick(Session session, string reason)
        {
            session.Connection.Send(ArenaProtocol.Goodbye(reason));
            Leave(session, "was sent out: " + reason);
        }

        private void Leave(Session session, string how)
        {
            session.Connection.Close();
            if (!sessions.Remove(session)) return;
            log((session.Name ?? "A connection without name") + " " + how);
            if (session.Playing) SendRoster();
        }

        private (float, float) RandomPlace() =>
            ((float)(random.NextDouble() * 2 - 1) * (ArenaRules.HalfWidth - 1f),
             (float)(random.NextDouble() * 2 - 1) * (ArenaRules.HalfDepth - 1f));
    }
}
