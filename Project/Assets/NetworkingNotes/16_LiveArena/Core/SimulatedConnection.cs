using System;
using NetworkingNotes.D01_MessageFraming;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>One end of a simulated TCP connection. Both ends live in the same program.</summary>
    public sealed class SimulatedConnection : IMessageConnection
    {
        private readonly SimulatedStream incoming, outgoing;
        private readonly MessageFramer framer = new MessageFramer(ArenaProtocol.MaxMessage);
        private SimulatedConnection other;
        private double now;
        private double closedAt = double.PositiveInfinity;

        private SimulatedConnection(SimulatedStream incoming, SimulatedStream outgoing)
        {
            this.incoming = incoming;
            this.outgoing = outgoing;
        }

        public static (SimulatedConnection Client, SimulatedConnection Server) Pair(double latency, Random random)
        {
            var up = new SimulatedStream(latency, random);
            var down = new SimulatedStream(latency, random);
            var client = new SimulatedConnection(down, up);
            var server = new SimulatedConnection(up, down);
            client.other = server;
            server.other = client;
            return (client, server);
        }

        /// <summary>A pulled cable: nothing passes, and neither side is told.</summary>
        public bool Cut { get; private set; }

        public SimulatedStream Outgoing => outgoing;

        public bool IsOpen
        {
            get
            {
                if (now >= closedAt) return false;
                bool goodbye = !Cut && now >= other.closedAt + incoming.Latency;
                return !goodbye || incoming.Waiting.Count > 0;
            }
        }

        public void CutCable() => Cut = other.Cut = true;

        public void SetLatency(double latency) => incoming.Latency = outgoing.Latency = latency;

        public void Advance(double time)
        {
            now = time;
            if (!Cut && now < closedAt) framer.Append(incoming.Read(now));
        }

        public bool Send(byte[] message)
        {
            if (now >= closedAt) return false;
            if (!Cut) outgoing.Write(MessageFramer.Frame(message), now);
            return true;
        }

        public bool TryReceive(out byte[] message) => framer.TryRead(out message);

        public void Close() => closedAt = Math.Min(closedAt, now);
    }
}
