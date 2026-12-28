# 07 · Rate Limiting

Five players send requests to a server that can do 10 each second. One of them floods it. The rates are simulated.

**Problem.** The server takes requests in the order they arrive. A client that sends 30 each second fills the inbox, so the others wait for seconds or lose their requests. One bad script or one broken client is enough to spoil the game for all.

**Solution.** Give each client a token bucket. A request costs one token and tokens come back at a fixed rate, up to a limit. A short burst uses the saved tokens and passes. A flood empties its own bucket and is refused before it takes any room.

**When not to use it.** A limit per connection does not stop a distributed attack: thousands of clients can each stay under it, and the packets still use your bandwidth. It is not backpressure, which protects you from a slow reader. A limit set too low refuses honest players.

Scene: `07_RateLimiting.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Rate Limiting

First come, first served: whoever sends most gets most.

![Without Rate Limiting](../../../../docs/screenshots/07_RateLimiting_without.jpg)

```csharp
// NaiveServer
public Arrival Receive(int client,
    double now)
    => inbox.TryAdd(client, now)
        ? Arrival.Queued
        : Arrival.Dropped;
```

```mermaid
classDiagram
    class Traffic {
        <<five players>>
    }
    class NaiveServer {
        <<takes all>>
    }
    class Inbox {
        <<shared room>>
    }
    Traffic ..> NaiveServer : send
    NaiveServer ..> Inbox : TryAdd
```

## With Rate Limiting

One bucket of tokens per client, checked at the door.

![With Rate Limiting](../../../../docs/screenshots/07_RateLimiting_with.jpg)

```csharp
// RateLimitedServer
if (!buckets[client].TryTake(now))
    return Arrival.Refused;

// TokenBucket.TryTake
tokens = Tokens(now); // refill
filledAt = now;
if (tokens < 1) return false;
tokens--;
return true;
```

```mermaid
classDiagram
    class Traffic {
        <<five players>>
    }
    class RateLimitedServer {
        <<the door>>
    }
    class TokenBucket {
        <<one per client>>
    }
    class Inbox {
        <<shared room>>
    }
    Traffic ..> RateLimitedServer : send
    RateLimitedServer --> TokenBucket : holds
    RateLimitedServer ..> Inbox : TryAdd
```
