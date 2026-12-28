using System.Diagnostics;
using System.Net.Sockets;
using NetworkingNotes.D16_LiveArena;

namespace Arena.LoadTest;

public sealed record LoadResult(int Clients, int Joined, int Lost, long States, long Expected, double[] RoundTrips)
{
    /// <summary>Everybody played until the end. A few states less are normal: the ones on their way when it stops.</summary>
    public bool Passed => Joined == Clients && Lost == 0 && States >= Expected * 0.9;

    /// <summary>The value that this part of the measures does not exceed. Nearest rank.</summary>
    public static double Percentile(double[] sorted, double part) =>
        sorted.Length == 0 ? 0 : sorted[Math.Max(0, (int)Math.Ceiling(sorted.Length * part) - 1)];
}

/// <summary>Many real clients in one program. Each one is a bot with its own socket.</summary>
public static class LoadRun
{
    private sealed class Bot
    {
        public int Joined, Lost;
        public long States;
        public readonly List<double> RoundTrips = [];
    }

    private static readonly TimeSpan JoinDeadline = TimeSpan.FromSeconds(10);

    public static async Task<LoadResult> RunAsync(string host, int port, int clients, double seconds)
    {
        var clock = Stopwatch.StartNew();
        var everybodyIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int waiting = clients;
        void Ready()
        {
            if (Interlocked.Decrement(ref waiting) == 0) everybodyIn.SetResult();
        }

        Bot[] bots = await Task.WhenAll(Enumerable.Range(1, clients)
            .Select(number => Task.Run(() => PlayAsync(host, port, "bot-" + number, seconds, clock, Ready, everybodyIn.Task))));

        double[] roundTrips = [.. bots.SelectMany(bot => bot.RoundTrips).Order()];
        long expected = (long)(clients * seconds * ArenaRules.TicksPerSecond);
        return new LoadResult(clients, bots.Sum(bot => bot.Joined), bots.Sum(bot => bot.Lost),
            bots.Sum(bot => bot.States), expected, roundTrips);
    }

    private static async Task<Bot> PlayAsync(string host, int port, string name, double seconds, Stopwatch clock,
        Action ready, Task everybodyIn)
    {
        var bot = new Bot();
        TcpConnection? connection = null;
        ArenaClient? client = null;
        try
        {
            connection = await TcpConnection.ConnectAsync(host, port);
            client = new ArenaClient(connection, name);
            TimeSpan deadline = clock.Elapsed + JoinDeadline;
            while (!client.IsPlaying && client.IsOpen && clock.Elapsed < deadline)
            {
                client.Receive(clock.Elapsed.TotalSeconds);
                await Task.Delay(10);
            }
        }
        catch (SocketException)
        {
            // Counted below as not joined
        }
        ready();
        if (client is not { IsPlaying: true })
        {
            connection?.Abort();
            return bot;
        }

        bot.Joined = 1;
        // Measured with everybody inside; until then it keeps reading, as a game would
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(ArenaRules.TickSeconds));
        TimeSpan? end = null;
        int statesBefore = 0;
        while (client.IsOpen && (end == null || clock.Elapsed < end) && await timer.WaitForNextTickAsync())
        {
            double now = clock.Elapsed.TotalSeconds;
            client.Receive(now);
            if (end == null && everybodyIn.IsCompleted)
            {
                end = clock.Elapsed + TimeSpan.FromSeconds(seconds);
                statesBefore = client.StatesReceived;
            }
            (sbyte x, sbyte z) = ArenaBot.Decide(client);
            client.Tick(x, z, now);
            if (end != null && client.RoundTrip > 0) bot.RoundTrips.Add(client.RoundTrip * 1000);
        }
        bot.Lost = client.IsOpen ? 0 : 1;
        bot.States = client.StatesReceived - statesBefore;
        client.Close();
        return bot;
    }
}
