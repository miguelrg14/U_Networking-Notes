# 06 · Interest Management

The server sends positions 20 times a second, 16 simulated bytes each. Click a player to watch it.

**Problem.** If everybody gets everybody, messages grow with the square of the players: 40 players need 1,560 per tick. A client also learns where hidden enemies are, and a hack can draw them on the screen.

**Solution.** Cut the map into cells and send each player only those in its cell and the eight around. What a client never receives, a hack cannot show. Real servers also pack these positions into fewer packets.

**When not to use it.** Not needed in a small match where all see all. Players pop in at the edge: make the area larger than the screen, or remove them a bit later than you add them. A spatial partition is for searches; this decides what to send.

Scene: `06_InterestManagement.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Interest Management

Every position goes to every other player.

![Without Interest Management](../../../../docs/screenshots/06_InterestManagement_without.jpg)

```csharp
// NaiveBroadcast.Collect
into.Clear();
for (int i = 0; i < count; i++)
    if (i != receiver) into.Add(i);
// N x (N - 1) messages per tick
```

```mermaid
classDiagram
    class GameMap {
        <<world>>
    }
    class Player {
        <<position>>
    }
    class ServerTick {
        <<sender>>
    }
    class NaiveBroadcast {
        <<everybody>>
    }
    GameMap --> Player : holds
    ServerTick ..> GameMap : read
    ServerTick ..> NaiveBroadcast : Collect
```

## With Interest Management

Only the players in the cells around are sent.

![With Interest Management](../../../../docs/screenshots/06_InterestManagement_with.jpg)

```csharp
// InterestGrid.Collect: 3 x 3 cells
for (int z = Math.Max(0, row - 1);
    z <= Math.Min(Side - 1, row + 1); z++)
for (int x = Math.Max(0, column - 1);
    x <= Math.Min(Side - 1, column + 1);
    x++)
    foreach (int other in cells[z * Side + x])
        if (other != receiver)
            into.Add(other);
```

```mermaid
classDiagram
    class GameMap {
        <<world>>
    }
    class Player {
        <<position>>
    }
    class ServerTick {
        <<sender>>
    }
    class InterestGrid {
        <<cells around>>
    }
    GameMap --> Player : holds
    ServerTick ..> GameMap : read
    ServerTick ..> InterestGrid : Collect
```
