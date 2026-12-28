# 13 · Snapshot Interpolation

Another player skates on the server. Your game gets only a few positions per second, late, unevenly, and some never. The network is simulated.

**Problem.** If the skater is put where the last packet says, it stands still and then jumps. A lost packet makes a longer jump, and a packet that was overtaken by a newer one pulls the skater backwards.

**Solution.** Keep the snapshots with their server time and draw the skater a little in the past, usually about two snapshot intervals. There are then two known positions around that moment, and the skater moves smoothly between them.

**When not to use it.** It adds delay on purpose, so use it for other players, not for your own: that is Client Prediction. Extrapolation guesses ahead instead, and is wrong at every turn. Netcode for GameObjects interpolates in its NetworkTransform.

Scene: `13_SnapshotInterpolation.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Snapshot Interpolation

The skater is put where the last packet to arrive says.

![Without Snapshot Interpolation](../../../../docs/screenshots/13_SnapshotInterpolation_without.jpg)

```csharp
// NaiveView
public void Receive(SnapshotMessage message)
{
    ShownTime = message.Time;
    X = message.X;
    Z = message.Z;
}
```

```mermaid
classDiagram
    class SkaterPath {
        <<server truth>>
    }
    class SimulatedLink {
        <<late and lossy>>
    }
    class SnapshotMessage {
        <<time, position>>
    }
    class NaiveView {
        <<last one wins>>
    }
    SkaterPath ..> SimulatedLink : Send
    SimulatedLink --> SnapshotMessage : holds
    NaiveView ..> SimulatedLink : Receive
```

## With Snapshot Interpolation

The skater is drawn in the past, between two snapshots that already arrived. It is behind on purpose.

![With Snapshot Interpolation](../../../../docs/screenshots/13_SnapshotInterpolation_with.jpg)

```csharp
// each frame, a little in the past
view.Update(now - latency - delay);

// SnapshotBuffer.Sample
float part = (float)((time - a.Time)
    / (b.Time - a.Time));
x += (b.X - a.X) * part;
z += (b.Z - a.Z) * part;
```

```mermaid
classDiagram
    class SkaterPath {
        <<server truth>>
    }
    class SimulatedLink {
        <<late and lossy>>
    }
    class SnapshotMessage {
        <<time, position>>
    }
    class InterpolatedView {
        <<draws the past>>
    }
    class SnapshotBuffer {
        <<sorted by time>>
    }
    SkaterPath ..> SimulatedLink : Send
    SimulatedLink --> SnapshotMessage : holds
    InterpolatedView ..> SimulatedLink : Receive
    InterpolatedView --> SnapshotBuffer : holds
```
