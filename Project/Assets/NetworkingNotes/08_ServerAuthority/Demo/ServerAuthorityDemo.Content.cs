namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class ServerAuthorityDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Server Authority",
                Scenario = "Four runners race for a treasure. The red one can cheat. The network delay " +
                    "is simulated.",
                Problem = "Each client says where it is, and the server believes it. A changed client can " +
                    "claim anything: that it ran faster, or that it is on top of the treasure. The server " +
                    "has nothing to compare with, so the cheater wins and every player sees it.",
                Solution = "The client only sends what it wants to do: a direction. The server moves the " +
                    "player with its own speed, accepts about one input per tick and checks pick-ups by its " +
                    "own distance. NetworkTransform in Netcode for GameObjects is server authoritative by default.",
                WhenNot = "It adds a round trip before you see your own move, which Client Prediction hides. " +
                    "It does not stop aimbots, which send legal inputs, or wall hacks, which read data: see " +
                    "Interest Management. A co-op game among friends may not need the extra work.",
                Without = new ModeInfo
                {
                    Summary = "The client says \"I am at x, z\". The server believes it.",
                    Code =
@"// NaiveServer
public void Report(int player,
    Vector2 claimed)
{
    positions[player] = claimed;
    treasure.TryTake(player, claimed);
}",
                    Diagram = new Diagram()
                        .Box(nameof(RunnerClient), "sends x, z", 1, 0)
                        .Box(nameof(NaiveServer), "believes", 1, 1)
                        .Box(nameof(Treasure), "pick-up, score", 1, 2)
                        .Link(nameof(RunnerClient), nameof(NaiveServer), LinkKind.Uses, "Report")
                        .Link(nameof(NaiveServer), nameof(Treasure), LinkKind.Uses, "TryTake")
                },
                With = new ModeInfo
                {
                    Summary = "The client sends a direction. The server decides where it is.",
                    Code =
@"// AuthoritativeServer.Input
if (allowed[player] == 0 /* ... */)
    { Refused++; return; }
allowed[player]--;
if (length > 1.001f)
    { Refused++; direction /= length; }
positions[player] = Vector2.Clamp(
    positions[player] + direction
    * Rules.Step, /* field */);
treasure.TryTake(player,
    positions[player]);",
                    Diagram = new Diagram()
                        .Box(nameof(RunnerClient), "sends inputs", 1, 0)
                        .Box(nameof(AuthoritativeServer), "moves and checks", 1, 1)
                        .Box(nameof(Rules), "speed, reach", 0, 1)
                        .Box(nameof(Treasure), "pick-up, score", 1, 2)
                        .Link(nameof(RunnerClient), nameof(AuthoritativeServer), LinkKind.Uses, "Input")
                        .Link(nameof(AuthoritativeServer), nameof(Rules), LinkKind.Uses)
                        .Link(nameof(AuthoritativeServer), nameof(Treasure), LinkKind.Uses, "TryTake")
                }
            };
        }
    }
}
