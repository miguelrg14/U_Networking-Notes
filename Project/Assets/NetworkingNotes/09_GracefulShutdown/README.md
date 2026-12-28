# 09 · Graceful Shutdown

A game shop must restart for an update while orders are on their way. It talks over UDP. Work, saving and delays are simulated.

**Problem.** The process is just killed. Orders that were paid but not saved are gone, and so are the replies still in memory. Over UDP nobody says goodbye, so clients wait for a timeout. With TCP the system closes the sockets, but clients still do not know why.

**Solution.** Stop accepting, tell the clients, finish the work in progress, flush the queues, close. A deadline limits the wait. In .NET a CancellationToken carries the request to stop. Docker and Kubernetes send SIGTERM first; docker stop waits 10 seconds by default.

**When not to use it.** It cannot help with a crash or a power cut: important data must be saved as soon as possible, and requests must be safe to send again. It is not zero downtime: for that, start the new server first and move players to it while the old one drains.

Scene: `09_GracefulShutdown.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Graceful Shutdown

Kill the process. Clients find out by silence.

![Without Graceful Shutdown](../../../../docs/screenshots/09_GracefulShutdown_without.jpg)

```csharp
// NaiveServer
public void Kill()
{
    Running = false;
    LostOrders = desk.Working.Count;
    UnsentReplies = desk.Unsent();
}
```

```mermaid
classDiagram
    class NaiveServer {
        <<just dies>>
    }
    class OrderDesk {
        <<work in memory>>
    }
    class Order {
        <<paid>>
    }
    class SendQueue {
        <<replies>>
    }
    class HeartbeatMonitor {
        <<client timeout>>
    }
    NaiveServer ..> OrderDesk : Accept
    OrderDesk --> Order : holds
    OrderDesk --> SendQueue : holds
```

## With Graceful Shutdown

Five steps in order, with a deadline.

![With Graceful Shutdown](../../../../docs/screenshots/09_GracefulShutdown_with.jpg)

```csharp
// GracefulServer.Update
desk.Update(now, sentTo);
if (Phase == ShutdownPhase.Running) return;
if (/* finishing, no work left */)
    Phase = ShutdownPhase.Flushing;
bool done = Phase
    == ShutdownPhase.Flushing
    && desk.Unsent() == 0;
if (!done && TimeLeft(now) > 0) return;
// close, count what is left
```

```mermaid
classDiagram
    class GracefulServer {
        <<stops in order>>
    }
    class ShutdownPhase {
        <<current step>>
    }
    class OrderDesk {
        <<work in memory>>
    }
    class Order {
        <<paid>>
    }
    class SendQueue {
        <<replies>>
    }
    class HeartbeatMonitor {
        <<client timeout>>
    }
    GracefulServer --> ShutdownPhase : holds
    GracefulServer ..> OrderDesk : Update
    OrderDesk --> Order : holds
    OrderDesk --> SendQueue : holds
```
