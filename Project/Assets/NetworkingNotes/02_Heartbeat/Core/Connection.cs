using System;
using System.Collections.Generic;

namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>
    /// Both directions of one connection. Each message is one byte, so no framing is needed. Simplified: bytes
    /// sent while the cable is out are gone, and no FIN or reset ever arrives.
    /// </summary>
    public sealed class Connection
    {
        public const double Latency = 0.3;

        public Connection(int seed)
        {
            ToServer = new SimulatedStream(Latency, new Random(seed));
            ToClient = new SimulatedStream(Latency, new Random(seed));
        }

        public SimulatedStream ToServer { get; }
        public SimulatedStream ToClient { get; }

        public void Send(SimulatedStream way, Signal signal, GameClient client, double now)
        {
            if (client.Plugged) way.Write(new[] { (byte)signal }, now);
        }

        public IReadOnlyList<byte> Receive(SimulatedStream way, GameClient client, double now)
        {
            byte[] bytes = way.Read(now);
            return client.Plugged ? bytes : Array.Empty<byte>();
        }
    }
}
