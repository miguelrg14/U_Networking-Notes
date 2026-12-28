namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class InterestManagementDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Interest Management",
                Scenario = "The server sends positions 20 times a second, 16 simulated bytes each. Click a " +
                    "player to watch it.",
                Problem = "If everybody gets everybody, messages grow with the square of the players: 40 players " +
                    "need 1,560 per tick. A client also learns where hidden enemies are, and a hack can draw " +
                    "them on the screen.",
                Solution = "Cut the map into cells and send each player only those in its cell and the eight " +
                    "around. What a client never receives, a hack cannot show. Real servers also pack these " +
                    "positions into fewer packets.",
                WhenNot = "Not needed in a small match where all see all. Players pop in at the edge: make the " +
                    "area larger than the screen, or remove them a bit later than you add them. A spatial " +
                    "partition is for searches; this decides what to send.",
                Without = new ModeInfo
                {
                    Summary = "Every position goes to every other player.",
                    Code =
@"// NaiveBroadcast.Collect
into.Clear();
for (int i = 0; i < count; i++)
    if (i != receiver) into.Add(i);
// N x (N - 1) messages per tick",
                    Diagram = new Diagram()
                        .Box(nameof(GameMap), "world", 1, 0)
                        .Box(nameof(Player), "position", 0, 0)
                        .Box(nameof(ServerTick), "sender", 1, 1)
                        .Box(nameof(NaiveBroadcast), "everybody", 1, 2)
                        .Link(nameof(GameMap), nameof(Player), LinkKind.Holds)
                        .Link(nameof(ServerTick), nameof(GameMap), LinkKind.Uses, "read")
                        .Link(nameof(ServerTick), nameof(NaiveBroadcast), LinkKind.Uses, "Collect")
                },
                With = new ModeInfo
                {
                    Summary = "Only the players in the cells around are sent.",
                    Code =
@"// InterestGrid.Collect: 3 x 3 cells
for (int z = Math.Max(0, row - 1);
    z <= Math.Min(Side - 1, row + 1); z++)
for (int x = Math.Max(0, column - 1);
    x <= Math.Min(Side - 1, column + 1);
    x++)
    foreach (int other in cells[z * Side + x])
        if (other != receiver)
            into.Add(other);",
                    Diagram = new Diagram()
                        .Box(nameof(GameMap), "world", 1, 0)
                        .Box(nameof(Player), "position", 0, 0)
                        .Box(nameof(ServerTick), "sender", 1, 1)
                        .Box(nameof(InterestGrid), "cells around", 1, 2)
                        .Link(nameof(GameMap), nameof(Player), LinkKind.Holds)
                        .Link(nameof(ServerTick), nameof(GameMap), LinkKind.Uses, "read")
                        .Link(nameof(ServerTick), nameof(InterestGrid), LinkKind.Uses, "Collect")
                }
            };
        }
    }
}
