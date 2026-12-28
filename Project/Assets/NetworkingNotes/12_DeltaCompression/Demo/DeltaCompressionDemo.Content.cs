namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class DeltaCompressionDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Delta Compression",
                Scenario = "A server sends a world of 60 crates to a client 20 times a second. Only a few of them " +
                    "move. The network is simulated.",
                Problem = "Every snapshot carries every crate, although almost all of them are where they were " +
                    "before. The size grows with the world, not with what happens in it, and it is paid again " +
                    "for each client.",
                Solution = "Send only what changed since the last snapshot that the client confirmed. Changes " +
                    "since the last one sent would be wrong: if that packet is lost, its changes are never " +
                    "repeated. Positions travel as shorts, 1 cm steps.",
                WhenNot = "Not worth it if almost everything moves. It costs memory and CPU for each client. It " +
                    "is not interest management, which drops what a client does not need. Netcode for Entities " +
                    "delta-compresses its snapshots.",
                Without = new ModeInfo
                {
                    Summary = "The whole world in every packet: 244 bytes.",
                    Code =
@"// NaiveSnapshots.Write
var writer =
    new PacketWriter().Int(snapshot.Tick);
for (int i = 0; i < snapshot.Count; i++)
    writer.Short(snapshot.X[i])
          .Short(snapshot.Z[i]);",
                    Diagram = new Diagram()
                        .Box(nameof(CrateWorld), "server world", 1, 0)
                        .Box(nameof(Snapshot), "one tick", 1, 1)
                        .Box(nameof(NaiveSnapshots), "writes all", 1, 2)
                        .Box(nameof(SimulatedLink<byte[]>), "like UDP", 1, 3)
                        .Link(nameof(CrateWorld), nameof(Snapshot), LinkKind.Creates)
                        .Link(nameof(NaiveSnapshots), nameof(Snapshot), LinkKind.Uses)
                        .Link(nameof(NaiveSnapshots), nameof(SimulatedLink<byte[]>), LinkKind.Uses)
                },
                With = new ModeInfo
                {
                    Summary = "Only changes since the confirmed baseline. 5 bytes per crate.",
                    Code =
@"// DeltaEncoder.Encode
bool usable = Baseline != null
    && current.Tick - Baseline.Tick <= MaxAge;
return DeltaCodec.Write(
    current, usable ? Baseline : null);

// DeltaCodec.Write
if (baseline == null
    || !current.Same(baseline, i))
    changed.Add(i);",
                    Diagram = new Diagram()
                        .Box(nameof(CrateWorld), "server world", 0, 0)
                        .Box(nameof(Snapshot), "one tick", 1, 0)
                        .Box(nameof(DeltaEncoder), "keeps baseline", 0, 1)
                        .Box(nameof(DeltaCodec), "bytes", 1, 2)
                        .Box(nameof(DeltaDecoder), "rebuilds", 2, 1)
                        .Box(nameof(SimulatedLink<byte[]>), "data and acks", 1, 3)
                        .Link(nameof(CrateWorld), nameof(Snapshot), LinkKind.Creates)
                        .Link(nameof(DeltaEncoder), nameof(DeltaCodec), LinkKind.Uses)
                        .Link(nameof(DeltaDecoder), nameof(DeltaCodec), LinkKind.Uses)
                }
            };
        }
    }
}
