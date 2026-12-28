# 15 · Lag Compensation

A shooter fires at a crossing duck and aims exactly at what it sees. The network and the 100 ms of interpolation are simulated.

**Problem.** The shooter sees the duck in the past: the trip from the server plus the interpolation delay. The shot takes another trip to arrive. A server that checks where the duck is now says that a perfect aim missed.

**Solution.** The server keeps a short history of positions. When a shot arrives, it rewinds the target to the time the shooter was seeing and checks there. A limit, here 250 ms, says how far back it may go.

**When not to use it.** A target can be hit after it reached cover on its own screen: the limit keeps that short. The time sent by the client can be false, so check it. Slow projectiles are usually not rewound this way. It is not Client Prediction, which moves your own player.

Scene: `15_LagCompensation.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Lag Compensation

The server checks the shot against where the duck is now.

![Without Lag Compensation](../../../../docs/screenshots/15_LagCompensation_without.jpg)

```csharp
// NaiveServer: no history is used,
// only the newest position
public ShotResult Judge(Shot shot,
    double now)
    => HitTest.Check(shot,
        history.Sample(now), 0);
```

```mermaid
classDiagram
    class CrossingTarget {
        <<the duck>>
    }
    class PositionHistory {
        <<newest only>>
    }
    class NaiveServer {
        <<checks now>>
    }
    class SimulatedLink {
        <<shot travels>>
    }
    class HitTest {
        <<line and circle>>
    }
    CrossingTarget ..> PositionHistory : Add
    NaiveServer ..> PositionHistory : now
    SimulatedLink ..> NaiveServer : uses
    NaiveServer ..> HitTest : Check
```

## With Lag Compensation

The server rewinds the duck to what the shooter saw, up to 250 ms.

![With Lag Compensation](../../../../docs/screenshots/15_LagCompensation_with.jpg)

```csharp
// LagCompensatedServer.Judge
double rewind = Math.Max(0,
    Math.Min(MaxRewind,
        now - shot.SeenTime));
return HitTest.Check(shot,
    history.Sample(now - rewind),
    rewind);
```

```mermaid
classDiagram
    class CrossingTarget {
        <<the duck>>
    }
    class PositionHistory {
        <<recent past>>
    }
    class LagCompensatedServer {
        <<rewinds>>
    }
    class SimulatedLink {
        <<shot travels>>
    }
    class HitTest {
        <<line and circle>>
    }
    CrossingTarget ..> PositionHistory : Add
    LagCompensatedServer ..> PositionHistory : Sample
    SimulatedLink ..> LagCompensatedServer : uses
    LagCompensatedServer ..> HitTest : Check
```
