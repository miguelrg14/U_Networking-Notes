namespace NetworkingNotes.D11_ReliableUdp
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class ReliableUdpDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Reliable UDP",
                Scenario = "The server opens doors and chests and tells the client, over a simulated network " +
                    "that loses datagrams both ways.",
                Problem = "An event is sent only once. If that datagram is lost, nobody notices: the door is open " +
                    "on the server and closed on the client, and it stays that way. No later message " +
                    "repairs it. The slider says how many are lost.",
                Solution = "Number each message and keep it until the other side acknowledges it. Send it again " +
                    "after a wait. The receiver acknowledges every copy, discards repeats and hands messages " +
                    "out in order. Acks can be lost too.",
                WhenNot = "Do not send positions this way: a newer one makes the old one useless. This channel " +
                    "has no RTT estimate or congestion control. Ready choices exist: ENet, QUIC, or the reliable " +
                    "pipeline of Unity Transport.",
                Without = new ModeInfo
                {
                    Summary = "Each event is sent once.",
                    Code =
@"public sealed class NaiveSender
{
    public void Send(
        byte[] payload, double now)
        => outgoing.Send(payload, now);
}",
                    Diagram = new Diagram()
                        .Box(nameof(NaiveSender), "sends once", 1, 1)
                        .Box(nameof(SimulatedLink<byte[]>), "loses some", 1, 2)
                        .Link(nameof(NaiveSender), nameof(SimulatedLink<byte[]>), LinkKind.Uses)
                },
                With = new ModeInfo
                {
                    Summary = "Events are kept and resent until acknowledged.",
                    Code =
@"// Receive: always acknowledge
outgoing.Send(
    ReliablePacket.Ack(packet.Sequence), now);

// Update: resend what waited too long
foreach (var pending in unacked.Values)
{
    if (now - pending.SentAt < ResendAfter)
        continue;
    pending.SentAt = now;
    outgoing.Send(pending.Packet, now);
}",
                    Diagram = new Diagram()
                        .Box(nameof(ReliableChannel), "both ends", 1, 1)
                        .Box(nameof(ReliablePacket), "data or ack", 1, 0)
                        .Box(nameof(SimulatedLink<byte[]>), "loses some", 1, 2)
                        .Link(nameof(ReliableChannel), nameof(ReliablePacket), LinkKind.Creates)
                        .Link(nameof(ReliableChannel), nameof(SimulatedLink<byte[]>), LinkKind.Uses)
                }
            };
        }
    }
}
