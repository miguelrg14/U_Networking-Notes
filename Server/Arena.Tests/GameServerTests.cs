using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Arena.LoadTest;
using Arena.Server;
using NetworkingNotes.D01_MessageFraming;
using NetworkingNotes.D16_LiveArena;

namespace Arena.Tests;

/// <summary>Real sockets on a free port of this computer. Every wait has a limit, so a bug fails instead of hanging.</summary>
public class GameServerTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly ConcurrentQueue<string> log = new();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private GameServer server = null!;
    private CancellationTokenSource stop = null!;
    private Task running = null!;

    [SetUp]
    public void StartServer() => StartServer(maxPlayers: 8);

    [TearDown]
    public async Task StopServer()
    {
        await stop.CancelAsync();
        await running.WaitAsync(Limit);
        server.Dispose();
        stop.Dispose();
    }

    [Test]
    public async Task TwoClientsPlayOverTcp()
    {
        ArenaClient ana = await JoinAsync("ana"), ben = await JoinAsync("ben");
        await UntilAsync(() => ana.Names.Count == 2 && ana.State.Players.Count == 2, ana, ben);
        float start = ana.X;
        sbyte direction = (sbyte)(start > 0 ? -1 : 1);
        for (int i = 0; i < 10; i++)
        {
            ana.Tick(direction, 0, clock.Elapsed.TotalSeconds);
            await Task.Delay(50);
        }
        await UntilAsync(() => ana.PendingCount == 0, ana, ben);
        Assert.That(Math.Abs(ana.X - start), Is.EqualTo(10 * ArenaRules.Speed * ArenaRules.TickSeconds).Within(1e-3));
        await UntilAsync(() => ben.State.Players.Any(player => player.Id == ana.Id && Math.Abs(player.X - ana.X) < 1e-3), ana, ben);
    }

    [Test]
    public async Task AFullServerSaysSo()
    {
        await RestartAsync(maxPlayers: 1);
        await JoinAsync("ana");
        var second = new ArenaClient(await TcpConnection.ConnectAsync("127.0.0.1", server.Port), "ben");
        await UntilAsync(() => second.Goodbye != null, second);
        Assert.That(second.Goodbye, Is.EqualTo("The server is full"));
    }

    [Test]
    public async Task StoppingSaysGoodbyeAndEndsInTime()
    {
        ArenaClient[] clients = [await JoinAsync("ana"), await JoinAsync("ben"), await JoinAsync("cris")];
        // Never reads: it must not hold the others
        using Socket stuck = await RawAsync();
        var time = Stopwatch.StartNew();
        await stop.CancelAsync();
        await UntilAsync(() => clients.All(client => client.Goodbye != null && !client.IsOpen), clients);
        await running.WaitAsync(Limit);
        Assert.That(time.Elapsed, Is.LessThan(TimeSpan.FromSeconds(6)));
        Assert.That(clients.Select(client => client.Goodbye), Is.All.EqualTo("The server is closing"));
        Assert.That(log, Has.Some.StartsWith("Closed"));
    }

    [Test]
    public async Task AHostileLengthClosesOnlyThatConnection()
    {
        ArenaClient ana = await JoinAsync("ana");
        using Socket hostile = await RawAsync();
        await hostile.SendAsync(new byte[] { 0x7F, 0xFF, 0xFF, 0xFF, 1 });
        var buffer = new byte[256];
        using var limit = new CancellationTokenSource(Limit);
        int read;
        try
        {
            read = await hostile.ReceiveAsync(buffer, limit.Token);
        }
        catch (SocketException)
        {
            read = 0;
        }
        Assert.That(read, Is.Zero, "Closed without an answer");
        int before = ana.StatesReceived;
        await UntilAsync(() => ana.StatesReceived > before + 5, ana);
    }

    [Test]
    public async Task AMessageCutInPiecesIsUnderstood()
    {
        using Socket raw = await RawAsync();
        raw.NoDelay = true;
        foreach (byte value in MessageFramer.Frame(ArenaProtocol.Hello("slow")))
        {
            await raw.SendAsync(new[] { value });
            await Task.Delay(5);
        }
        await UntilAsync(() => log.Any(line => line.StartsWith("slow joined")));
    }

    [Test]
    public async Task AClientThatNeverReadsIsSentOutAndTheOthersGoOn()
    {
        await RestartAsync(maxPlayers: 60);
        using Socket slow = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { ReceiveBufferSize = 1024 };
        await slow.ConnectAsync(IPAddress.Loopback, server.Port);
        await slow.SendAsync(MessageFramer.Frame(ArenaProtocol.Hello("slow")));
        await UntilAsync(() => log.Any(line => line.StartsWith("slow joined")));
        ArenaClient ana = await JoinAsync("ana");
        // Pongs keep the heartbeat happy, so only the full queue can send it out
        using var pongs = new Timer(_ =>
        {
            try { slow.Send(MessageFramer.Frame(ArenaProtocol.Pong())); }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException) { }
        }, null, 0, 500);
        // More players make each state bigger, to fill the buffers of the system sooner
        Task<LoadResult> crowd = LoadRun.RunAsync("127.0.0.1", server.Port, 50, 12);
        await UntilAsync(() => log.Any(line => line.StartsWith("slow was too slow")), TimeSpan.FromSeconds(25), ana);
        Assert.That(ana.IsOpen, Is.True);
        Assert.That((await crowd).Lost, Is.Zero);
    }

    [Test]
    public async Task TheLoadTestPassesWithEverybodyIn()
    {
        await RestartAsync(maxPlayers: 40);
        LoadResult result = await LoadRun.RunAsync("127.0.0.1", server.Port, 40, 2).WaitAsync(Limit);
        Assert.That(result.Passed, Is.True, result.ToString());
    }

    [Test]
    public async Task TheLoadTestFailsWhenSomebodyCannotEnter()
    {
        LoadResult result = await LoadRun.RunAsync("127.0.0.1", server.Port, 9, 1).WaitAsync(Limit);
        Assert.That(result.Joined, Is.EqualTo(8));
        Assert.That(result.Passed, Is.False);
    }

    [Test]
    public void PercentilesUseTheNearestRank()
    {
        double[] sorted = [10, 20, 30, 40];
        Assert.That(LoadResult.Percentile(sorted, 0.5), Is.EqualTo(20));
        Assert.That(LoadResult.Percentile(sorted, 0.99), Is.EqualTo(40));
        Assert.That(LoadResult.Percentile([], 0.5), Is.Zero);
    }

    private void StartServer(int maxPlayers)
    {
        log.Clear();
        server = new GameServer(IPAddress.Loopback, 0, maxPlayers, log.Enqueue);
        server.Start();
        stop = new CancellationTokenSource();
        running = server.RunAsync(stop.Token);
    }

    private async Task RestartAsync(int maxPlayers)
    {
        await StopServer();
        StartServer(maxPlayers);
    }

    private async Task<ArenaClient> JoinAsync(string name)
    {
        var client = new ArenaClient(await TcpConnection.ConnectAsync("127.0.0.1", server.Port), name);
        await UntilAsync(() => client.IsPlaying, client);
        return client;
    }

    private async Task<Socket> RawAsync()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(IPAddress.Loopback, server.Port);
        return socket;
    }

    private Task UntilAsync(Func<bool> condition, params ArenaClient[] clients) => UntilAsync(condition, Limit, clients);

    private async Task UntilAsync(Func<bool> condition, TimeSpan limit, params ArenaClient[] clients)
    {
        var time = Stopwatch.StartNew();
        while (true)
        {
            foreach (ArenaClient client in clients) client.Receive(clock.Elapsed.TotalSeconds);
            if (condition()) return;
            if (time.Elapsed > limit) throw new TimeoutException("Waited too long. Log: " + string.Join(" | ", log));
            await Task.Delay(10);
        }
    }
}
