using Arena.LoadTest;

const string Usage = "Usage: Arena.LoadTest [--host 127.0.0.1] [--port 7777] [--clients 30] [--seconds 10]";

string host = "127.0.0.1";
int port = 7777, clients = 30, seconds = 10;
for (int i = 0; i < args.Length; i += 2)
{
    int value = 0;
    bool valid = i + 1 < args.Length && (args[i] == "--host" || int.TryParse(args[i + 1], out value) && value > 0);
    if (valid)
    {
        switch (args[i])
        {
            case "--host": host = args[i + 1]; break;
            case "--port": port = value; break;
            case "--clients": clients = value; break;
            case "--seconds": seconds = value; break;
            default: valid = false; break;
        }
    }
    if (valid) continue;
    Console.Error.WriteLine(Usage);
    return 1;
}

Console.WriteLine($"{clients} clients on {host}:{port} for {seconds} s");
LoadResult result = await LoadRun.RunAsync(host, port, clients, seconds);
Console.WriteLine($"joined      {result.Joined} of {result.Clients}, {result.Lost} lost on the way");
Console.WriteLine($"states      {result.States:N0} received, {result.Expected:N0} expected");
Console.WriteLine($"input to confirmation, wait for the tick included:");
Console.WriteLine($"            p50 {LoadResult.Percentile(result.RoundTrips, 0.50):0} ms, " +
    $"p95 {LoadResult.Percentile(result.RoundTrips, 0.95):0} ms, p99 {LoadResult.Percentile(result.RoundTrips, 0.99):0} ms");
Console.WriteLine(result.Passed ? "PASSED" : "FAILED");
return result.Passed ? 0 : 1;
