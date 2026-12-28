# 03 · Exponential Backoff

A server restarts and 60 clients lose it at once. Its door is simulated: up to 10 a second get in, fewer when many try at the same moment.

**Problem.** Every client tries again after the same fixed wait, so all sixty arrive together. Refusing them costs the server work, few get in, and the rest return in the next wave. The crowd keeps the server overloaded.

**Solution.** After each failed try, wait up to twice as long, to a limit, and make part of the wait random. That part is the jitter: it spreads clients that fell together. Switch it off to see the waves stay. Reset after a success.

**When not to use it.** A single client with a person waiting may prefer a quick retry and a button. Do not retry what cannot succeed, such as a wrong password. Backoff is not rate limiting: the server still has to protect itself from clients that do not wait.

Scene: `03_ExponentialBackoff.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Exponential Backoff

Every client tries again 1 s after each refusal.

![Without Exponential Backoff](../../../../docs/screenshots/03_ExponentialBackoff_without.jpg)

```csharp
// NaiveReconnect
public const double Wait = 1;

public double NextDelay() => Wait;

// ReconnectStorm
clients[i] = new ReconnectClient(
    new NaiveReconnect().NextDelay);
```

```mermaid
classDiagram
    class ReconnectStorm {
        <<60 clients>>
    }
    class ReconnectClient {
        <<tries, hears>>
    }
    class NaiveReconnect {
        <<always 1 s>>
    }
    class RestartingServer {
        <<simple door>>
    }
    ReconnectStorm --> ReconnectClient : holds
    ReconnectClient ..> NaiveReconnect : uses
    ReconnectStorm ..> RestartingServer : uses
```

## With Exponential Backoff

The wait doubles after each refusal, and half of it is random.

![With Exponential Backoff](../../../../docs/screenshots/03_ExponentialBackoff_with.jpg)

```csharp
// ReconnectBackoff
public double NextDelay()
// ...
double limit = Math.Min(longest,
    first * Math.Pow(2, Tries++));
return limit
    * (0.5 + 0.5 * random.NextDouble());
```

```mermaid
classDiagram
    class ReconnectStorm {
        <<60 clients>>
    }
    class ReconnectClient {
        <<tries, hears>>
    }
    class ReconnectBackoff {
        <<longer, random>>
    }
    class RestartingServer {
        <<simple door>>
    }
    ReconnectStorm --> ReconnectClient : holds
    ReconnectClient ..> ReconnectBackoff : uses
    ReconnectStorm ..> RestartingServer : uses
```
