# 16 · Live Arena

A small online game with everything together. Move with the arrow keys or WASD and collect the orbs. The pale disc is where the server has you. Only the network is simulated.

**Problem.** Each technique is easy alone. In a real game they meet: a cable breaks while a client predicts, the server closes with messages on their way, somebody floods it. A technique that works alone can break another one.

**Solution.** The game only sees a connection that sends and receives messages. The same ArenaHost and ArenaClient run here over a simulated cable, and in a .NET server over real TCP. The folder Server has that program, its load test and its tests.

**When not to use it.** A real product rarely starts from sockets: Netcode for GameObjects, Mirror or Photon give most of this. Writing it once teaches what they do and why they fail. This one has no accounts, no encryption and one room, and a fast shooter would use UDP.

Scene: `16_LiveArena.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## How it is built

The server decides, your player predicts, the others are interpolated. Break things with the buttons and see it recover.

![How it is built](../../../../docs/screenshots/16_LiveArena_with.jpg)

```csharp
// ArenaHost.Tick
foreach (Session session in sessions.ToArray())
    Read(session, now);
foreach (Session session in sessions)
    Move(session);
foreach (Session session in sessions.ToArray())
    SendState(session);

// ArenaHost.Read
session.Heartbeat.Heard(now);
if (session.Bucket.TryTake(now))
    Handle(session, message);
else Refused++;
```

```mermaid
classDiagram
    class ArenaClient {
        <<one player>>
    }
    class SimulatedConnection {
        <<cable, web>>
    }
    class ArenaHost {
        <<decides>>
    }
    class PendingInputs {
        <<you, at once>>
    }
    class MessageFramer {
        <<whole messages>>
    }
    class HeartbeatMonitor {
        <<broken cables>>
    }
    class SnapshotBuffer {
        <<the others>>
    }
    class TokenBucket {
        <<floods>>
    }
    class ReconnectBackoff {
        <<comes back>>
    }
    class TcpConnection {
        <<real server>>
    }
    class SendQueue {
        <<slow clients>>
    }
    ArenaClient ..> SimulatedConnection : uses
    SimulatedConnection ..> ArenaHost : uses
    ArenaClient --> PendingInputs : holds
    ArenaClient --> SnapshotBuffer : holds
    SimulatedConnection --> MessageFramer : holds
    TcpConnection --> MessageFramer : holds
    TcpConnection --> SendQueue : holds
    ArenaHost --> HeartbeatMonitor : holds
    ArenaHost --> TokenBucket : holds
```
