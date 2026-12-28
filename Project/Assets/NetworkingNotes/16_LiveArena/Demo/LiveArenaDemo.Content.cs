using NetworkingNotes.D01_MessageFraming;
using NetworkingNotes.D02_Heartbeat;
using NetworkingNotes.D03_ExponentialBackoff;
using NetworkingNotes.D04_Backpressure;
using NetworkingNotes.D07_RateLimiting;
using NetworkingNotes.D13_SnapshotInterpolation;
using NetworkingNotes.D14_ClientPrediction;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class LiveArenaDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Live Arena",
                Scenario = "A small online game with everything together. Move with the arrow keys or WASD and " +
                    "collect the orbs. The pale disc is where the server has you. Only the network is simulated.",
                Problem = "Each technique is easy alone. In a real game they meet: a cable breaks while a client " +
                    "predicts, the server closes with messages on their way, somebody floods it. A technique " +
                    "that works alone can break another one.",
                Solution = "The game only sees a connection that sends and receives messages. The same ArenaHost and " +
                    "ArenaClient run here over a simulated cable, and in a .NET server over real TCP. The folder " +
                    "Server has that program, its load test and its tests.",
                WhenNot = "A real product rarely starts from sockets: Netcode for GameObjects, Mirror or Photon give " +
                    "most of this. Writing it once teaches what they do and why they fail. This one has no " +
                    "accounts, no encryption and one room, and a fast shooter would use UDP.",
                With = new ModeInfo
                {
                    Summary = "The server decides, your player predicts, the others are interpolated. Break things " +
                        "with the buttons and see it recover.",
                    Code =
@"// ArenaHost.Tick
foreach (Session session in sessions.ToArray())
    Read(session, now);
foreach (Session session in sessions)
    Move(session);
foreach (Session session in sessions.ToArray())
    SendState(session);

// ArenaHost.Read
session.Heartbeat.Heard(now);
if (session.Bucket.TryTake(now))
    Handle(session, message);
else Refused++;",
                    Diagram = new Diagram()
                        .Box(nameof(ArenaClient), "one player", 0, 0)
                        .Box(nameof(SimulatedConnection), "cable, web", 1, 0)
                        .Box(nameof(ArenaHost), "decides", 2, 0)
                        .Box(nameof(PendingInputs<int>), "you, at once", 0, 1)
                        .Box(nameof(MessageFramer), "whole messages", 1, 1)
                        .Box(nameof(HeartbeatMonitor), "broken cables", 2, 1)
                        .Box(nameof(SnapshotBuffer), "the others", 0, 2)
                        .Box(nameof(TokenBucket), "floods", 2, 2)
                        .Box(nameof(ReconnectBackoff), "comes back", 0, 3)
                        .Box(nameof(TcpConnection), "real server", 1, 3)
                        .Box(nameof(SendQueue<int>), "slow clients", 1, 4)
                        .Link(nameof(ArenaClient), nameof(SimulatedConnection), LinkKind.Uses)
                        .Link(nameof(SimulatedConnection), nameof(ArenaHost), LinkKind.Uses)
                        .Link(nameof(ArenaClient), nameof(PendingInputs<int>), LinkKind.Holds)
                        .Link(nameof(ArenaClient), nameof(SnapshotBuffer), LinkKind.Holds)
                        .Link(nameof(SimulatedConnection), nameof(MessageFramer), LinkKind.Holds)
                        .Link(nameof(TcpConnection), nameof(MessageFramer), LinkKind.Holds)
                        .Link(nameof(TcpConnection), nameof(SendQueue<int>), LinkKind.Holds)
                        .Link(nameof(ArenaHost), nameof(HeartbeatMonitor), LinkKind.Holds)
                        .Link(nameof(ArenaHost), nameof(TokenBucket), LinkKind.Holds)
                }
            };
        }
    }
}
