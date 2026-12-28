namespace NetworkingNotes.D09_GracefulShutdown
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class GracefulShutdownDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Graceful Shutdown",
                Scenario = "A game shop must restart for an update while orders are on their way. It talks " +
                    "over UDP. Work, saving and delays are simulated.",
                Problem = "The process is just killed. Orders that were paid but not saved are gone, and so " +
                    "are the replies still in memory. Over UDP nobody says goodbye, so clients wait for a " +
                    "timeout. With TCP the system closes the sockets, but clients still do not know why.",
                Solution = "Stop accepting, tell the clients, finish the work in progress, flush the queues, " +
                    "close. A deadline limits the wait. In .NET a CancellationToken carries the request to " +
                    "stop. Docker and Kubernetes send SIGTERM first; docker stop waits 10 seconds by default.",
                WhenNot = "It cannot help with a crash or a power cut: important data must be saved as soon " +
                    "as possible, and requests must be safe to send again. It is not zero downtime: for that, " +
                    "start the new server first and move players to it while the old one drains.",
                Without = new ModeInfo
                {
                    Summary = "Kill the process. Clients find out by silence.",
                    Code =
@"// NaiveServer
public void Kill()
{
    Running = false;
    LostOrders = desk.Working.Count;
    UnsentReplies = desk.Unsent();
}",
                    Diagram = new Diagram()
                        .Box(nameof(NaiveServer), "just dies", 1, 0)
                        .Box(nameof(OrderDesk), "work in memory", 1, 1)
                        .Box(nameof(Order), "paid", 0, 1)
                        .Box("SendQueue", "replies", 2, 1)
                        .Box("HeartbeatMonitor", "client timeout", 1, 3)
                        .Link(nameof(NaiveServer), nameof(OrderDesk), LinkKind.Uses, "Accept")
                        .Link(nameof(OrderDesk), nameof(Order), LinkKind.Holds)
                        .Link(nameof(OrderDesk), "SendQueue", LinkKind.Holds)
                },
                With = new ModeInfo
                {
                    Summary = "Five steps in order, with a deadline.",
                    Code =
@"// GracefulServer.Update
desk.Update(now, sentTo);
if (Phase == ShutdownPhase.Running) return;
if (/* finishing, no work left */)
    Phase = ShutdownPhase.Flushing;
bool done = Phase
    == ShutdownPhase.Flushing
    && desk.Unsent() == 0;
if (!done && TimeLeft(now) > 0) return;
// close, count what is left",
                    Diagram = new Diagram()
                        .Box(nameof(GracefulServer), "stops in order", 1, 0)
                        .Box(nameof(ShutdownPhase), "current step", 0, 0)
                        .Box(nameof(OrderDesk), "work in memory", 1, 1)
                        .Box(nameof(Order), "paid", 0, 1)
                        .Box("SendQueue", "replies", 2, 1)
                        .Box("HeartbeatMonitor", "client timeout", 1, 3)
                        .Link(nameof(GracefulServer), nameof(ShutdownPhase), LinkKind.Holds)
                        .Link(nameof(GracefulServer), nameof(OrderDesk), LinkKind.Uses, "Update")
                        .Link(nameof(OrderDesk), nameof(Order), LinkKind.Holds)
                        .Link(nameof(OrderDesk), "SendQueue", LinkKind.Holds)
                }
            };
        }
    }
}
