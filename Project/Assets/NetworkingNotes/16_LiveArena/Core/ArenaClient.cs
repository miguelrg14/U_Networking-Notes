using System;
using System.Collections.Generic;
using System.IO;
using NetworkingNotes.D13_SnapshotInterpolation;
using NetworkingNotes.D14_ClientPrediction;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>
    /// One player seen from its own computer: it moves at once (prediction) and sees the others a little
    /// in the past (interpolation). Unity, the bots and the load test use this class.
    /// </summary>
    public sealed class ArenaClient
    {
        // Two ticks: with one packet late there is still a next position to go to
        public const double InterpolationDelay = 2.0 / ArenaRules.TicksPerSecond;

        // The server sends a state in every tick, so silence means that the cable is broken
        private const double Timeout = 6;

        // Smaller differences are the rounding of floats, not a correction
        private const float SamePlace = 0.001f;

        private readonly IMessageConnection connection;
        private readonly PendingInputs<(sbyte X, sbyte Z)> pending = new PendingInputs<(sbyte, sbyte)>();
        private readonly Queue<(int Number, double SentAt)> sent = new Queue<(int, double)>();
        private readonly Dictionary<byte, SnapshotBuffer> others = new Dictionary<byte, SnapshotBuffer>();
        private double clockOffset, shownTime = double.NegativeInfinity, heardAt = double.NaN;
        private float x, z;

        public ArenaClient(IMessageConnection connection, string name)
        {
            this.connection = connection;
            connection.Send(ArenaProtocol.Hello(name));
        }

        public byte Id { get; private set; }

        /// <summary>The server has placed this player in the arena.</summary>
        public bool IsPlaying => State != null;

        public ArenaState State { get; private set; }
        public Dictionary<byte, string> Names { get; private set; } = new Dictionary<byte, string>();
        public float X => x;
        public float Z => z;

        /// <summary>Why the connection ended, or null.</summary>
        public string Goodbye { get; private set; }

        public bool IsOpen => connection.IsOpen;
        public int StatesReceived { get; private set; }
        public int Corrections { get; private set; }
        public int PendingCount => pending.Count;

        /// <summary>Seconds from sending the last confirmed input to its confirmation, the wait for the tick included.</summary>
        public double RoundTrip { get; private set; }

        /// <summary>Call every frame.</summary>
        public void Receive(double now)
        {
            if (double.IsNaN(heardAt)) heardAt = now;
            while (connection.TryReceive(out byte[] message))
            {
                heardAt = now;
                PacketReader reader = ArenaProtocol.Open(message, out ArenaMessage kind);
                switch (kind)
                {
                    case ArenaMessage.Welcome: Id = reader.Byte(); break;
                    case ArenaMessage.Roster: Names = ArenaProtocol.ReadRoster(reader); break;
                    case ArenaMessage.Ping: connection.Send(ArenaProtocol.Pong()); break;
                    case ArenaMessage.Goodbye: Goodbye = reader.Text(); break;
                    case ArenaMessage.State: Apply(ArenaProtocol.ReadState(reader), now); break;
                    default: throw new InvalidDataException("Message out of place: " + kind);
                }
            }
            if (!connection.IsOpen || now - heardAt < Timeout) return;
            Goodbye = "No answer from the server";
            connection.Close();
        }

        /// <summary>Call ArenaRules.TicksPerSecond times per second, also when the player is still.</summary>
        public void Tick(sbyte directionX, sbyte directionZ, double now)
        {
            if (!IsPlaying) return;
            int number = pending.Add((directionX, directionZ));
            sent.Enqueue((number, now));
            connection.Send(ArenaProtocol.Input(number, directionX, directionZ));
            ArenaRules.Move(ref x, ref z, directionX, directionZ);
        }

        /// <summary>Where to draw another player now.</summary>
        public bool TryGetOther(byte id, double now, out float otherX, out float otherZ)
        {
            otherX = otherZ = 0f;
            // The estimate of the clock moves a little, but the past must not come back
            shownTime = Math.Max(shownTime, now - clockOffset - InterpolationDelay);
            return others.TryGetValue(id, out SnapshotBuffer buffer) && buffer.Sample(shownTime, out otherX, out otherZ);
        }

        public void Close() => connection.Close();

        private void Apply(ArenaState state, double now)
        {
            double time = state.Tick / (double)ArenaRules.TicksPerSecond;
            double offset = now - time;
            clockOffset = State == null ? offset : clockOffset + (offset - clockOffset) * 0.1;
            bool first = State == null;
            State = state;
            StatesReceived++;

            pending.Confirm(state.ConfirmedInput);
            while (sent.Count > 0 && sent.Peek().Number <= state.ConfirmedInput)
                RoundTrip = now - sent.Dequeue().SentAt;

            var present = new HashSet<byte>();
            foreach (PlayerState player in state.Players)
            {
                present.Add(player.Id);
                if (player.Id == Id) Correct(player, first);
                else
                {
                    if (!others.TryGetValue(player.Id, out SnapshotBuffer buffer)) others[player.Id] = buffer = new SnapshotBuffer();
                    buffer.Add(time, player.X, player.Z);
                }
            }
            // An id can be given to somebody else later, and must not start from the old place
            foreach (byte id in new List<byte>(others.Keys))
                if (!present.Contains(id)) others.Remove(id);
        }

        private void Correct(PlayerState server, bool first)
        {
            float correctX = server.X, correctZ = server.Z;
            foreach ((sbyte directionX, sbyte directionZ) in pending) ArenaRules.Move(ref correctX, ref correctZ, directionX, directionZ);
            if (!first && Math.Abs(correctX - x) + Math.Abs(correctZ - z) > SamePlace) Corrections++;
            x = correctX;
            z = correctZ;
        }
    }
}
