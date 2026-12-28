# 10 · UDP Datagrams

A car sends its position 20 times a second to another player, over a simulated network that loses packets.

**Problem.** TCP delivers every byte in order. When one segment is lost, the newer positions have arrived but wait behind it until it is sent again. The car freezes and then jumps. This is head-of-line blocking.

**Solution.** Send each position in its own datagram, with a sequence number. A lost one is not repeated: the next one is coming. Apply a position only if it is newer than the one shown, and discard the late ones.

**When not to use it.** Chat, purchases and files belong on TCP: UDP gives no order, no delivery and no congestion control. Browsers cannot open raw TCP or UDP sockets; they offer WebSocket, WebRTC and WebTransport. The TCP here is simplified.

Scene: `10_UdpDatagrams.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without UDP Datagrams

Positions travel over TCP. The model resends after a fixed wait.

![Without UDP Datagrams](../../../../docs/screenshots/10_UdpDatagrams_without.jpg)

```csharp
// TcpPositions
stream.Write(
    MessageFramer.Frame(update.Encode()),
    now);

// Bytes come out only in order
framer.Append(stream.Read(now));
while (framer.TryRead(out var message))
    View.Apply(
        PositionUpdate.Decode(message), now);
```

```mermaid
classDiagram
    class PositionUpdate {
        <<message>>
    }
    class TcpPositions {
        <<sends, receives>>
    }
    class MessageFramer {
        <<cuts messages>>
    }
    class SimulatedStream {
        <<like TCP>>
    }
    class RemoteView {
        <<what is seen>>
    }
    TcpPositions ..> PositionUpdate : uses
    TcpPositions --> MessageFramer : holds
    TcpPositions ..> SimulatedStream : uses
```

## With UDP Datagrams

One datagram per position. Only the newest counts.

![With UDP Datagrams](../../../../docs/screenshots/10_UdpDatagrams_with.jpg)

```csharp
// UdpPositions.Receive
foreach (var datagram in link.Receive(now))
{
    var update =
        PositionUpdate.Decode(datagram);
    if (View.HasPosition && update.Sequence
        <= View.Latest.Sequence) Late++;
    else View.Apply(update, now);
}
```

```mermaid
classDiagram
    class PositionUpdate {
        <<numbered>>
    }
    class UdpPositions {
        <<sends, filters>>
    }
    class SimulatedLink {
        <<like UDP>>
    }
    class RemoteView {
        <<what is seen>>
    }
    UdpPositions ..> PositionUpdate : uses
    UdpPositions ..> SimulatedLink : uses
```
