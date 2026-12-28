using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using NetworkingNotes.D16_LiveArena;

namespace Arena.Server;

/// <summary>
/// Puts the game on the network. One loop accepts sockets, each connection reads and writes by itself,
/// and only the tick loop touches the game, so the game needs no locks.
/// </summary>
public sealed class GameServer : IDisposable
{
    private static readonly TimeSpan CloseDeadline = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReportEvery = TimeSpan.FromSeconds(10);

    private readonly TcpListener listener;
    private readonly ArenaHost host;
    private readonly Action<string> log;
    private readonly ConcurrentQueue<TcpConnection> accepted = new();
    private readonly List<TcpConnection> connections = [];
    private readonly Stopwatch clock = Stopwatch.StartNew();

    /// <param name="port">0 lets the system choose a free one, for the tests.</param>
    public GameServer(IPAddress address, int port, int maxPlayers, Action<string> log)
    {
        listener = new TcpListener(address, port);
        host = new ArenaHost(maxPlayers, new Random(), log);
        this.log = log;
    }

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    /// <summary>Opens the port. Call it before <see cref="RunAsync"/>, so that an error is known at once.</summary>
    public void Start() => listener.Start();

    /// <summary>Runs until the token is cancelled, and then closes in order: no new clients, goodbye, last messages, end.</summary>
    public async Task RunAsync(CancellationToken stop)
    {
        Task accepting = AcceptLoopAsync(stop);
        try
        {
            await TickLoopAsync(stop);
        }
        finally
        {
            listener.Stop();
            await accepting;
            await CloseAsync();
        }
    }

    public void Dispose() => listener.Dispose();

    private async Task AcceptLoopAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                accepted.Enqueue(new TcpConnection(await listener.AcceptSocketAsync(stop)));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (SocketException exception)
            {
                // One client that leaves while it enters, or no free sockets for a moment, is not the end of the server
                log("Could not accept a connection: " + exception.Message);
                await Task.Delay(100, CancellationToken.None);
            }
        }
    }

    private async Task TickLoopAsync(CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(ArenaRules.TickSeconds));
        TimeSpan nextReport = clock.Elapsed + ReportEvery;
        TimeSpan slowest = TimeSpan.Zero;
        try
        {
            while (await timer.WaitForNextTickAsync(stop))
            {
                TimeSpan start = clock.Elapsed;
                while (accepted.TryDequeue(out TcpConnection? connection)) Enter(connection);
                connections.RemoveAll(connection => connection.IsFinished);
                host.Tick(start.TotalSeconds);

                TimeSpan spent = clock.Elapsed - start;
                if (spent > slowest) slowest = spent;
                if (clock.Elapsed < nextReport) continue;
                if (host.Players > 0) log($"{host.Players} players, slowest tick {slowest.TotalMilliseconds:0.0} ms");
                nextReport += ReportEvery;
                slowest = TimeSpan.Zero;
            }
        }
        catch (OperationCanceledException)
        {
            // The normal way to stop
        }
    }

    private void Enter(TcpConnection connection)
    {
        connections.Add(connection);
        host.Accept(connection, clock.Elapsed.TotalSeconds);
    }

    private async Task CloseAsync()
    {
        host.Stop("The server is closing");
        // These arrived during the last tick: the host refuses them with a message
        while (accepted.TryDequeue(out TcpConnection? connection)) Enter(connection);

        TimeSpan deadline = clock.Elapsed + CloseDeadline;
        while (connections.Exists(connection => !connection.IsFinished) && clock.Elapsed < deadline)
            await Task.Delay(20);
        int stuck = connections.Count(connection => !connection.IsFinished);
        foreach (TcpConnection connection in connections) connection.Abort();
        log(stuck == 0 ? "Closed: every client got the goodbye" : $"Closed: {stuck} clients did not finish in time");
    }
}
