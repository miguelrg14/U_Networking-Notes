# 02 · Heartbeat

A room for six is full and a seventh player keeps trying to get in. Then a cable is pulled. Ping is white, pong green, chat yellow. The network is simulated.

**Problem.** A pulled cable or a dead phone sends no FIN. While the server only waits for data, TCP says nothing: the connection is half open. The ghost player keeps its place and nobody else can have it.

**Solution.** After a short silence the server sends a ping. Any message proves the player is there. After a longer silence it closes the connection and frees the place. The client should watch the server in the same way.

**When not to use it.** A short timeout drops players who are only slow: try a lag spike. TCP keep-alive is not the same: by default it waits two hours on most systems. Netcode for GameObjects and Unity Transport already send heartbeats and have timeouts you can set.

Scene: `02_Heartbeat.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Heartbeat

The server waits for data or a FIN. Neither comes.

![Without Heartbeat](../../../../docs/screenshots/02_Heartbeat_without.jpg)

```csharp
// Session, as NaiveSession leaves it
public virtual HeartbeatAction Check(
    double now)
    => HeartbeatAction.None;

// RoomServer.TryJoin
if (sessions.Count >= Places)
    return false;
```

```mermaid
classDiagram
    class GameClient {
        <<player>>
    }
    class NaiveServer {
        <<room of 6>>
    }
    class NaiveSession {
        <<only waits>>
    }
    GameClient ..> NaiveServer : join
    NaiveServer --> NaiveSession : holds
```

## With Heartbeat

Silent players are pinged, then closed after the timeout.

![With Heartbeat](../../../../docs/screenshots/02_Heartbeat_with.jpg)

```csharp
// HeartbeatMonitor.Check
if (Silence(now) >= timeout)
    return HeartbeatAction.Close;
if (now < pingAt)
    return HeartbeatAction.None;
pingAt = now + pingEvery;
return HeartbeatAction.SendPing;
```

```mermaid
classDiagram
    class GameClient {
        <<answers pings>>
    }
    class HeartbeatServer {
        <<room of 6>>
    }
    class HeartbeatSession {
        <<one per player>>
    }
    class HeartbeatMonitor {
        <<ping or close>>
    }
    GameClient ..> HeartbeatServer : join
    HeartbeatServer --> HeartbeatSession : holds
    HeartbeatSession --> HeartbeatMonitor : holds
```
