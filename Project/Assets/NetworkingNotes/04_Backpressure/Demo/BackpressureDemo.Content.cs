namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class BackpressureDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Backpressure",
                Scenario = "A server sends 20 updates a second to four clients, and one connection is slow. " +
                    "The sizes and speeds are simulated.",
                Problem = "The server produces messages faster than one client takes them. With no limit, its " +
                    "queue grows for ever: more memory on the server, and the slow client sees a world that " +
                    "is older every second.",
                Solution = "Give each queue a limit and decide what happens when it is full. For game state, drop " +
                    "the oldest and keep the newest. For chat, where no message may be lost, disconnect " +
                    "the client that cannot keep up.",
                WhenNot = "Do not drop events that must all arrive, or deltas that build on each other. Rate " +
                    "limiting is different: it limits what a sender may do; backpressure reacts to a slow " +
                    "receiver. TCP slows the sender too, but your own queue can still grow.",
                Without = new ModeInfo
                {
                    Summary = "Each client has a queue with no limit.",
                    Code =
@"// NaiveBroadcaster.Broadcast
foreach (Queue<StateUpdate> queue
    in queues)
    queue.Enqueue(update);
// no limit: what a slow client does
// not read stays in memory",
                    Diagram = new Diagram()
                        .Box(nameof(BroadcastSimulation), "server loop", 1, 0)
                        .Box(nameof(NaiveBroadcaster), "endless queues", 1, 1)
                        .Box(nameof(StateUpdate), "message", 1, 2)
                        .Link(nameof(BroadcastSimulation), nameof(NaiveBroadcaster), LinkKind.Uses, "send")
                        .Link(nameof(NaiveBroadcaster), nameof(StateUpdate), LinkKind.Holds)
                },
                With = new ModeInfo
                {
                    Summary = "Bounded queues. When full, the oldest update is dropped.",
                    Code =
@"// DroppingBroadcaster.Broadcast
foreach (SendQueue<StateUpdate> queue
    in queues)
{
    if (queue.TryEnqueue(update)) continue;
    // full: the oldest state is useless
    queue.TryDequeue(out _);
    Dropped++;
    queue.TryEnqueue(update);
}",
                    Diagram = new Diagram()
                        .Box(nameof(BroadcastSimulation), "server loop", 1, 0)
                        .Box(nameof(DroppingBroadcaster), "drop policy", 1, 1)
                        .Box(nameof(SendQueue<StateUpdate>), "bounded queue", 1, 2)
                        .Box(nameof(StateUpdate), "message", 1, 3)
                        .Link(nameof(BroadcastSimulation), nameof(DroppingBroadcaster), LinkKind.Uses, "send")
                        .Link(nameof(DroppingBroadcaster), nameof(SendQueue<StateUpdate>), LinkKind.Holds)
                        .Link(nameof(SendQueue<StateUpdate>), nameof(StateUpdate), LinkKind.Holds)
                }
            };
        }
    }
}
