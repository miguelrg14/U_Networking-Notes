# 12 · Delta Compression

A server sends a world of 60 crates to a client 20 times a second. Only a few of them move. The network is simulated.

**Problem.** Every snapshot carries every crate, although almost all of them are where they were before. The size grows with the world, not with what happens in it, and it is paid again for each client.

**Solution.** Send only what changed since the last snapshot that the client confirmed. Changes since the last one sent would be wrong: if that packet is lost, its changes are never repeated. Positions travel as shorts, 1 cm steps.

**When not to use it.** Not worth it if almost everything moves. It costs memory and CPU for each client. It is not interest management, which drops what a client does not need. Netcode for Entities delta-compresses its snapshots.

Scene: `12_DeltaCompression.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Delta Compression

The whole world in every packet: 244 bytes.

![Without Delta Compression](../../../../docs/screenshots/12_DeltaCompression_without.jpg)

```csharp
// NaiveSnapshots.Write
var writer =
    new PacketWriter().Int(snapshot.Tick);
for (int i = 0; i < snapshot.Count; i++)
    writer.Short(snapshot.X[i])
          .Short(snapshot.Z[i]);
```

```mermaid
classDiagram
    class CrateWorld {
        <<server world>>
    }
    class Snapshot {
        <<one tick>>
    }
    class NaiveSnapshots {
        <<writes all>>
    }
    class SimulatedLink {
        <<like UDP>>
    }
    CrateWorld ..> Snapshot : creates
    NaiveSnapshots ..> Snapshot : uses
    NaiveSnapshots ..> SimulatedLink : uses
```

## With Delta Compression

Only changes since the confirmed baseline. 5 bytes per crate.

![With Delta Compression](../../../../docs/screenshots/12_DeltaCompression_with.jpg)

```csharp
// DeltaEncoder.Encode
bool usable = Baseline != null
    && current.Tick - Baseline.Tick <= MaxAge;
return DeltaCodec.Write(
    current, usable ? Baseline : null);

// DeltaCodec.Write
if (baseline == null
    || !current.Same(baseline, i))
    changed.Add(i);
```

```mermaid
classDiagram
    class CrateWorld {
        <<server world>>
    }
    class Snapshot {
        <<one tick>>
    }
    class DeltaEncoder {
        <<keeps baseline>>
    }
    class DeltaCodec {
        <<bytes>>
    }
    class DeltaDecoder {
        <<rebuilds>>
    }
    class SimulatedLink {
        <<data and acks>>
    }
    CrateWorld ..> Snapshot : creates
    DeltaEncoder ..> DeltaCodec : uses
    DeltaDecoder ..> DeltaCodec : uses
```
