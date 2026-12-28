namespace NetworkingNotes.D05_AsyncIO
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class AsyncIODemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Async I/O",
                Scenario = "4 threads serve many clients. Model: a little CPU, a long database wait, a little " +
                    "CPU. The costs are simulated.",
                Problem = "A blocking call holds its thread while nothing happens. A few slow waits take every " +
                    "thread, and new requests queue. More threads help for a while, but each one reserves " +
                    "stack memory (1 MB by default on Windows).",
                Solution = "With await, the thread returns to the pool while the database or socket has not " +
                    "answered. When the answer arrives, any free thread continues the method. A few threads " +
                    "can then look after many clients that mostly wait.",
                WhenNot = "Async does not make CPU work faster: for heavy calculation, use parallel threads. For " +
                    "a handful of connections, blocking code is simpler. It is not multithreading: a wait " +
                    "needs no thread. Do not call .Result on a task: it blocks again.",
                Without = new ModeInfo
                {
                    Summary = "Each request keeps its thread until it is finished.",
                    Code =
@"// In real .NET, a blocking read:
// int n = stream.Read(buffer, 0, size);

// NaiveThreadPoolServer
protected override bool LeavesThread(
    Request request) => false;

// Server.Step: the thread is still taken
if (request.Phase == RequestPhase.Waiting)",
                    Diagram = new Diagram()
                        .Box(nameof(ClientLoad), "clients", 1, 0)
                        .Box(nameof(Server), "threads, queue", 1, 1)
                        .Box(nameof(NaiveThreadPoolServer), "blocks", 1, 2)
                        .Box(nameof(Request), "ticket", 0, 1)
                        .Link(nameof(ClientLoad), nameof(Server), LinkKind.Uses, "Add")
                        .Link(nameof(NaiveThreadPoolServer), nameof(Server), LinkKind.Implements)
                        .Link(nameof(Server), nameof(Request), LinkKind.Holds)
                },
                With = new ModeInfo
                {
                    Summary = "A request that waits holds no thread.",
                    Code =
@"// In real .NET, the thread is given back:
// int n = await stream.ReadAsync(
//     buffer, 0, size);

// Server.Step, when the CPU part ends
if (LeavesThread(request)) // Async: true
{
    away.Add(request);
    threads[i] = null; // free
}",
                    Diagram = new Diagram()
                        .Box(nameof(ClientLoad), "clients", 1, 0)
                        .Box(nameof(Server), "threads, queue", 1, 1)
                        .Box(nameof(AsyncServer), "gives back", 1, 2)
                        .Box(nameof(Request), "ticket", 0, 1)
                        .Link(nameof(ClientLoad), nameof(Server), LinkKind.Uses, "Add")
                        .Link(nameof(AsyncServer), nameof(Server), LinkKind.Implements)
                        .Link(nameof(Server), nameof(Request), LinkKind.Holds)
                }
            };
        }
    }
}
