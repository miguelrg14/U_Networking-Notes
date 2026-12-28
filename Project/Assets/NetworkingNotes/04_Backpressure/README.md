# 04 · Backpressure

A server sends 20 updates a second to four clients, and one connection is slow. The sizes and speeds are simulated.

**Problem.** The server produces messages faster than one client takes them. With no limit, its queue grows for ever: more memory on the server, and the slow client sees a world that is older every second.

**Solution.** Give each queue a limit and decide what happens when it is full. For game state, drop the oldest and keep the newest. For chat, where no message may be lost, disconnect the client that cannot keep up.

**When not to use it.** Do not drop events that must all arrive, or deltas that build on each other. Rate limiting is different: it limits what a sender may do; backpressure reacts to a slow receiver. TCP slows the sender too, but your own queue can still grow.

Scene: `04_Backpressure.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Backpressure

Each client has a queue with no limit.

![Without Backpressure](../../../../docs/screenshots/04_Backpressure_without.jpg)

```csharp
// NaiveBroadcaster.Broadcast
foreach (Queue<StateUpdate> queue
    in queues)
    queue.Enqueue(update);
// no limit: what a slow client does
// not read stays in memory
```

```mermaid
classDiagram
    class BroadcastSimulation {
        <<server loop>>
    }
    class NaiveBroadcaster {
        <<endless queues>>
    }
    class StateUpdate {
        <<message>>
    }
    BroadcastSimulation ..> NaiveBroadcaster : send
    NaiveBroadcaster --> StateUpdate : holds
```

## With Backpressure

Bounded queues. When full, the oldest update is dropped.

![With Backpressure](../../../../docs/screenshots/04_Backpressure_with.jpg)

```csharp
// DroppingBroadcaster.Broadcast
foreach (SendQueue<StateUpdate> queue
    in queues)
{
    if (queue.TryEnqueue(update)) continue;
    // full: the oldest state is useless
    queue.TryDequeue(out _);
    Dropped++;
    queue.TryEnqueue(update);
}
```

```mermaid
classDiagram
    class BroadcastSimulation {
        <<server loop>>
    }
    class DroppingBroadcaster {
        <<drop policy>>
    }
    class SendQueue {
        <<bounded queue>>
    }
    class StateUpdate {
        <<message>>
    }
    BroadcastSimulation ..> DroppingBroadcaster : send
    DroppingBroadcaster --> SendQueue : holds
    SendQueue --> StateUpdate : holds
```
