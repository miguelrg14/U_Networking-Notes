using System.Collections.Generic;

namespace NetworkingNotes.D11_ReliableUdp
{
    /// <summary>
    /// One end of a reliable, ordered connection over datagrams. As sender it keeps every message until it is
    /// acknowledged. As receiver it acknowledges, discards repeats and hands the messages out in order.
    /// </summary>
    // shortcut: fixed resend wait, no congestion control, numbers never wrap; a real game uses ENet or QUIC
    public sealed class ReliableChannel
    {
        // A number far ahead would make the receiver store without limit
        private const int Window = 256;

        private sealed class Pending
        {
            public byte[] Packet;
            public double SentAt;
        }

        private readonly SimulatedLink<byte[]> outgoing;
        private readonly SortedDictionary<int, Pending> unacked = new SortedDictionary<int, Pending>();
        private readonly Dictionary<int, byte[]> early = new Dictionary<int, byte[]>();
        private int nextToSend, nextToDeliver;

        public ReliableChannel(SimulatedLink<byte[]> outgoing, double resendAfter)
        {
            this.outgoing = outgoing;
            ResendAfter = resendAfter;
        }

        /// <summary>Longer than a round trip, or messages that did arrive are sent again.</summary>
        public double ResendAfter { get; }

        /// <summary>Numbers of the messages not acknowledged yet, oldest first.</summary>
        public IReadOnlyCollection<int> Unacked => unacked.Keys;

        public int Resends { get; private set; }
        public int Duplicates { get; private set; }

        /// <summary>Returns the number given to the message.</summary>
        public int Send(byte[] payload, double now)
        {
            int sequence = nextToSend++;
            var pending = new Pending { Packet = ReliablePacket.Data(sequence, payload), SentAt = now };
            unacked.Add(sequence, pending);
            outgoing.Send(pending.Packet, now);
            return sequence;
        }

        /// <summary>Takes a datagram from the other end. Returns the messages that are now ready, in order.</summary>
        public List<byte[]> Receive(byte[] datagram, double now)
        {
            var ready = new List<byte[]>();
            ReliablePacket packet = ReliablePacket.Decode(datagram);
            if (packet.IsAck)
            {
                unacked.Remove(packet.Sequence);
                return ready;
            }
            if (packet.Sequence >= nextToDeliver + Window) return ready;

            // Repeats are acknowledged too: they come when the first acknowledgement was lost
            outgoing.Send(ReliablePacket.Ack(packet.Sequence), now);
            if (packet.Sequence < nextToDeliver || early.ContainsKey(packet.Sequence))
            {
                Duplicates++;
                return ready;
            }
            early.Add(packet.Sequence, packet.Payload);
            while (early.TryGetValue(nextToDeliver, out byte[] payload))
            {
                early.Remove(nextToDeliver++);
                ready.Add(payload);
            }
            return ready;
        }

        /// <summary>Call often: sends again what has waited too long for its acknowledgement.</summary>
        public void Update(double now)
        {
            foreach (Pending pending in unacked.Values)
            {
                if (now - pending.SentAt < ResendAfter) continue;
                pending.SentAt = now;
                outgoing.Send(pending.Packet, now);
                Resends++;
            }
        }
    }
}
