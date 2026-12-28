namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class HeartbeatDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Heartbeat",
                Scenario = "A room for six is full and a seventh player keeps trying to get in. Then a cable is " +
                    "pulled. Ping is white, pong green, chat yellow. The network is simulated.",
                Problem = "A pulled cable or a dead phone sends no FIN. While the server only waits for data, TCP " +
                    "says nothing: the connection is half open. The ghost player keeps its place and nobody " +
                    "else can have it.",
                Solution = "After a short silence the server sends a ping. Any message proves the player is there. " +
                    "After a longer silence it closes the connection and frees the place. The client should " +
                    "watch the server in the same way.",
                WhenNot = "A short timeout drops players who are only slow: try a lag spike. TCP keep-alive is not " +
                    "the same: by default it waits two hours on most systems. Netcode for GameObjects and Unity " +
                    "Transport already send heartbeats and have timeouts you can set.",
                Without = new ModeInfo
                {
                    Summary = "The server waits for data or a FIN. Neither comes.",
                    Code =
@"// Session, as NaiveSession leaves it
public virtual HeartbeatAction Check(
    double now)
    => HeartbeatAction.None;

// RoomServer.TryJoin
if (sessions.Count >= Places)
    return false;",
                    Diagram = new Diagram()
                        .Box(nameof(GameClient), "player", 1, 0)
                        .Box(nameof(NaiveServer), "room of 6", 1, 1)
                        .Box(nameof(NaiveSession), "only waits", 1, 2)
                        .Link(nameof(GameClient), nameof(NaiveServer), LinkKind.Uses, "join")
                        .Link(nameof(NaiveServer), nameof(NaiveSession), LinkKind.Holds)
                },
                With = new ModeInfo
                {
                    Summary = "Silent players are pinged, then closed after the timeout.",
                    Code =
@"// HeartbeatMonitor.Check
if (Silence(now) >= timeout)
    return HeartbeatAction.Close;
if (now < pingAt)
    return HeartbeatAction.None;
pingAt = now + pingEvery;
return HeartbeatAction.SendPing;",
                    Diagram = new Diagram()
                        .Box(nameof(GameClient), "answers pings", 1, 0)
                        .Box(nameof(HeartbeatServer), "room of 6", 1, 1)
                        .Box(nameof(HeartbeatSession), "one per player", 1, 2)
                        .Box(nameof(HeartbeatMonitor), "ping or close", 1, 3)
                        .Link(nameof(GameClient), nameof(HeartbeatServer), LinkKind.Uses, "join")
                        .Link(nameof(HeartbeatServer), nameof(HeartbeatSession), LinkKind.Holds)
                        .Link(nameof(HeartbeatSession), nameof(HeartbeatMonitor), LinkKind.Holds)
                }
            };
        }
    }
}
