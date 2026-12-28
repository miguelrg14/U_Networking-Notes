namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class LagCompensationDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Lag Compensation",
                Scenario = "A shooter fires at a crossing duck and aims exactly at what it sees. " +
                    "The network and the 100 ms of interpolation are simulated.",
                Problem = "The shooter sees the duck in the past: the trip from the server plus the " +
                    "interpolation delay. The shot takes another trip to arrive. A server that checks where " +
                    "the duck is now says that a perfect aim missed.",
                Solution = "The server keeps a short history of positions. When a shot arrives, it rewinds " +
                    "the target to the time the shooter was seeing and checks there. A limit, here 250 ms, " +
                    "says how far back it may go.",
                WhenNot = "A target can be hit after it reached cover on its own screen: the limit keeps that " +
                    "short. The time sent by the client can be false, so check it. Slow projectiles are " +
                    "usually not rewound this way. It is not Client Prediction, which moves your own player.",
                Without = new ModeInfo
                {
                    Summary = "The server checks the shot against where the duck is now.",
                    Code =
@"// NaiveServer: no history is used,
// only the newest position
public ShotResult Judge(Shot shot,
    double now)
    => HitTest.Check(shot,
        history.Sample(now), 0);",
                    Diagram = new Diagram()
                        .Box(nameof(CrossingTarget), "the duck", 1, 0)
                        .Box(nameof(PositionHistory), "newest only", 1, 1)
                        .Box(nameof(NaiveServer), "checks now", 1, 2)
                        .Box(nameof(SimulatedLink<Shot>), "shot travels", 0, 2)
                        .Box(nameof(HitTest), "line and circle", 1, 3)
                        .Link(nameof(CrossingTarget), nameof(PositionHistory), LinkKind.Uses, "Add")
                        .Link(nameof(NaiveServer), nameof(PositionHistory), LinkKind.Uses, "now")
                        .Link(nameof(SimulatedLink<Shot>), nameof(NaiveServer), LinkKind.Uses)
                        .Link(nameof(NaiveServer), nameof(HitTest), LinkKind.Uses, "Check")
                },
                With = new ModeInfo
                {
                    Summary = "The server rewinds the duck to what the shooter saw, up to 250 ms.",
                    Code =
@"// LagCompensatedServer.Judge
double rewind = Math.Max(0,
    Math.Min(MaxRewind,
        now - shot.SeenTime));
return HitTest.Check(shot,
    history.Sample(now - rewind),
    rewind);",
                    Diagram = new Diagram()
                        .Box(nameof(CrossingTarget), "the duck", 1, 0)
                        .Box(nameof(PositionHistory), "recent past", 1, 1)
                        .Box(nameof(LagCompensatedServer), "rewinds", 1, 2)
                        .Box(nameof(SimulatedLink<Shot>), "shot travels", 0, 2)
                        .Box(nameof(HitTest), "line and circle", 1, 3)
                        .Link(nameof(CrossingTarget), nameof(PositionHistory), LinkKind.Uses, "Add")
                        .Link(nameof(LagCompensatedServer), nameof(PositionHistory), LinkKind.Uses, "Sample")
                        .Link(nameof(SimulatedLink<Shot>), nameof(LagCompensatedServer), LinkKind.Uses)
                        .Link(nameof(LagCompensatedServer), nameof(HitTest), LinkKind.Uses, "Check")
                }
            };
        }
    }
}
