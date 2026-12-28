namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class SnapshotInterpolationDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Snapshot Interpolation",
                Scenario = "Another player skates on the server. Your game gets only a few positions per second, " +
                    "late, unevenly, and some never. The network is simulated.",
                Problem = "If the skater is put where the last packet says, it stands still and then jumps. " +
                    "A lost packet makes a longer jump, and a packet that was overtaken by a newer one " +
                    "pulls the skater backwards.",
                Solution = "Keep the snapshots with their server time and draw the skater a little in the past, " +
                    "usually about two snapshot intervals. There are then two known positions around that " +
                    "moment, and the skater moves smoothly between them.",
                WhenNot = "It adds delay on purpose, so use it for other players, not for your own: that is " +
                    "Client Prediction. Extrapolation guesses ahead instead, and is wrong at every turn. " +
                    "Netcode for GameObjects interpolates in its NetworkTransform.",
                Without = new ModeInfo
                {
                    Summary = "The skater is put where the last packet to arrive says.",
                    Code =
@"// NaiveView
public void Receive(SnapshotMessage message)
{
    ShownTime = message.Time;
    X = message.X;
    Z = message.Z;
}",
                    Diagram = new Diagram()
                        .Box(nameof(SkaterPath), "server truth", 1, 0)
                        .Box(nameof(SimulatedLink<SnapshotMessage>), "late and lossy", 1, 1)
                        .Box(nameof(SnapshotMessage), "time, position", 0, 1)
                        .Box(nameof(NaiveView), "last one wins", 1, 2)
                        .Link(nameof(SkaterPath), nameof(SimulatedLink<SnapshotMessage>), LinkKind.Uses, "Send")
                        .Link(nameof(SimulatedLink<SnapshotMessage>), nameof(SnapshotMessage), LinkKind.Holds)
                        .Link(nameof(NaiveView), nameof(SimulatedLink<SnapshotMessage>), LinkKind.Uses, "Receive")
                },
                With = new ModeInfo
                {
                    Summary = "The skater is drawn in the past, between two snapshots that already arrived. " +
                        "It is behind on purpose.",
                    Code =
@"// each frame, a little in the past
view.Update(now - latency - delay);

// SnapshotBuffer.Sample
float part = (float)((time - a.Time)
    / (b.Time - a.Time));
x += (b.X - a.X) * part;
z += (b.Z - a.Z) * part;",
                    Diagram = new Diagram()
                        .Box(nameof(SkaterPath), "server truth", 1, 0)
                        .Box(nameof(SimulatedLink<SnapshotMessage>), "late and lossy", 1, 1)
                        .Box(nameof(SnapshotMessage), "time, position", 0, 1)
                        .Box(nameof(InterpolatedView), "draws the past", 1, 2)
                        .Box(nameof(SnapshotBuffer), "sorted by time", 1, 3)
                        .Link(nameof(SkaterPath), nameof(SimulatedLink<SnapshotMessage>), LinkKind.Uses, "Send")
                        .Link(nameof(SimulatedLink<SnapshotMessage>), nameof(SnapshotMessage), LinkKind.Holds)
                        .Link(nameof(InterpolatedView), nameof(SimulatedLink<SnapshotMessage>), LinkKind.Uses, "Receive")
                        .Link(nameof(InterpolatedView), nameof(SnapshotBuffer), LinkKind.Holds)
                }
            };
        }
    }
}
