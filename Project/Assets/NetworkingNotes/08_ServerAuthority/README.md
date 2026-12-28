# 08 · Server Authority

Four runners race for a treasure. The red one can cheat. The network delay is simulated.

**Problem.** Each client says where it is, and the server believes it. A changed client can claim anything: that it ran faster, or that it is on top of the treasure. The server has nothing to compare with, so the cheater wins and every player sees it.

**Solution.** The client only sends what it wants to do: a direction. The server moves the player with its own speed, accepts about one input per tick and checks pick-ups by its own distance. NetworkTransform in Netcode for GameObjects is server authoritative by default.

**When not to use it.** It adds a round trip before you see your own move, which Client Prediction hides. It does not stop aimbots, which send legal inputs, or wall hacks, which read data: see Interest Management. A co-op game among friends may not need the extra work.

Scene: `08_ServerAuthority.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Server Authority

The client says "I am at x, z". The server believes it.

![Without Server Authority](../../../../docs/screenshots/08_ServerAuthority_without.jpg)

```csharp
// NaiveServer
public void Report(int player,
    Vector2 claimed)
{
    positions[player] = claimed;
    treasure.TryTake(player, claimed);
}
```

```mermaid
classDiagram
    class RunnerClient {
        <<sends x, z>>
    }
    class NaiveServer {
        <<believes>>
    }
    class Treasure {
        <<pick-up, score>>
    }
    RunnerClient ..> NaiveServer : Report
    NaiveServer ..> Treasure : TryTake
```

## With Server Authority

The client sends a direction. The server decides where it is.

![With Server Authority](../../../../docs/screenshots/08_ServerAuthority_with.jpg)

```csharp
// AuthoritativeServer.Input
if (allowed[player] == 0 /* ... */)
    { Refused++; return; }
allowed[player]--;
if (length > 1.001f)
    { Refused++; direction /= length; }
positions[player] = Vector2.Clamp(
    positions[player] + direction
    * Rules.Step, /* field */);
treasure.TryTake(player,
    positions[player]);
```

```mermaid
classDiagram
    class RunnerClient {
        <<sends inputs>>
    }
    class AuthoritativeServer {
        <<moves and checks>>
    }
    class Rules {
        <<speed, reach>>
    }
    class Treasure {
        <<pick-up, score>>
    }
    RunnerClient ..> AuthoritativeServer : Input
    AuthoritativeServer ..> Rules : uses
    AuthoritativeServer ..> Treasure : TryTake
```
