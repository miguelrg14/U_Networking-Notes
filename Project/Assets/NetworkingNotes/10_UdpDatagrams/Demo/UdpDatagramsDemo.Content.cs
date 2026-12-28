using NetworkingNotes.D01_MessageFraming;

namespace NetworkingNotes.D10_UdpDatagrams
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class UdpDatagramsDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "UDP Datagrams",
                Scenario = "A car sends its position 20 times a second to another player, over a simulated " +
                    "network that loses packets.",
                Problem = "TCP delivers every byte in order. When one segment is lost, the newer positions have " +
                    "arrived but wait behind it until it is sent again. The car freezes and then jumps. This is " +
                    "head-of-line blocking.",
                Solution = "Send each position in its own datagram, with a sequence number. A lost one is not " +
                    "repeated: the next one is coming. Apply a position only if it is newer than the one shown, " +
                    "and discard the late ones.",
                WhenNot = "Chat, purchases and files belong on TCP: UDP gives no order, no delivery and no " +
                    "congestion control. Browsers cannot open raw TCP or UDP sockets; they offer WebSocket, " +
                    "WebRTC and WebTransport. The TCP here is simplified.",
                Without = new ModeInfo
                {
                    Summary = "Positions travel over TCP. The model resends after a fixed wait.",
                    Code =
@"// TcpPositions
stream.Write(
    MessageFramer.Frame(update.Encode()),
    now);

// Bytes come out only in order
framer.Append(stream.Read(now));
while (framer.TryRead(out var message))
    View.Apply(
        PositionUpdate.Decode(message), now);",
                    Diagram = new Diagram()
                        .Box(nameof(PositionUpdate), "message", 1, 0)
                        .Box(nameof(TcpPositions), "sends, receives", 1, 1)
                        .Box(nameof(MessageFramer), "cuts messages", 0, 2)
                        .Box(nameof(SimulatedStream), "like TCP", 1, 2)
                        .Box(nameof(RemoteView), "what is seen", 1, 3)
                        .Link(nameof(TcpPositions), nameof(PositionUpdate), LinkKind.Uses)
                        .Link(nameof(TcpPositions), nameof(MessageFramer), LinkKind.Holds)
                        .Link(nameof(TcpPositions), nameof(SimulatedStream), LinkKind.Uses)
                },
                With = new ModeInfo
                {
                    Summary = "One datagram per position. Only the newest counts.",
                    Code =
@"// UdpPositions.Receive
foreach (var datagram in link.Receive(now))
{
    var update =
        PositionUpdate.Decode(datagram);
    if (View.HasPosition && update.Sequence
        <= View.Latest.Sequence) Late++;
    else View.Apply(update, now);
}",
                    Diagram = new Diagram()
                        .Box(nameof(PositionUpdate), "numbered", 1, 0)
                        .Box(nameof(UdpPositions), "sends, filters", 1, 1)
                        .Box(nameof(SimulatedLink<byte[]>), "like UDP", 1, 2)
                        .Box(nameof(RemoteView), "what is seen", 1, 3)
                        .Link(nameof(UdpPositions), nameof(PositionUpdate), LinkKind.Uses)
                        .Link(nameof(UdpPositions), nameof(SimulatedLink<byte[]>), LinkKind.Uses)
                }
            };
        }
    }
}
