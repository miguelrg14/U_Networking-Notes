# 11 · Reliable UDP

The server opens doors and chests and tells the client, over a simulated network that loses datagrams both ways.

**Problem.** An event is sent only once. If that datagram is lost, nobody notices: the door is open on the server and closed on the client, and it stays that way. No later message repairs it. The slider says how many are lost.

**Solution.** Number each message and keep it until the other side acknowledges it. Send it again after a wait. The receiver acknowledges every copy, discards repeats and hands messages out in order. Acks can be lost too.

**When not to use it.** Do not send positions this way: a newer one makes the old one useless. This channel has no RTT estimate or congestion control. Ready choices exist: ENet, QUIC, or the reliable pipeline of Unity Transport.

Scene: `11_ReliableUdp.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Reliable UDP

Each event is sent once.

![Without Reliable UDP](../../../../docs/screenshots/11_ReliableUdp_without.jpg)

```csharp
public sealed class NaiveSender
{
    public void Send(
        byte[] payload, double now)
        => outgoing.Send(payload, now);
}
```

```mermaid
classDiagram
    class NaiveSender {
        <<sends once>>
    }
    class SimulatedLink {
        <<loses some>>
    }
    NaiveSender ..> SimulatedLink : uses
```

## With Reliable UDP

Events are kept and resent until acknowledged.

![With Reliable UDP](../../../../docs/screenshots/11_ReliableUdp_with.jpg)

```csharp
// Receive: always acknowledge
outgoing.Send(
    ReliablePacket.Ack(packet.Sequence), now);

// Update: resend what waited too long
foreach (var pending in unacked.Values)
{
    if (now - pending.SentAt < ResendAfter)
        continue;
    pending.SentAt = now;
    outgoing.Send(pending.Packet, now);
}
```

```mermaid
classDiagram
    class ReliableChannel {
        <<both ends>>
    }
    class ReliablePacket {
        <<data or ack>>
    }
    class SimulatedLink {
        <<loses some>>
    }
    ReliableChannel ..> ReliablePacket : creates
    ReliableChannel ..> SimulatedLink : uses
```
