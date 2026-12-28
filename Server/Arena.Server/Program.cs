using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Arena.Server;
using NetworkingNotes.D16_LiveArena;

const string Usage = "Usage: Arena.Server [--port 7777] [--max-players 32]";

int port = 7777, maxPlayers = 32;
for (int i = 0; i < args.Length; i += 2)
{
    bool valid = i + 1 < args.Length && int.TryParse(args[i + 1], out int value) && args[i] switch
    {
        "--port" => value is > 0 and <= 65535 && (port = value) > 0,
        "--max-players" => value is > 0 and <= ArenaHost.IdLimit && (maxPlayers = value) > 0,
        _ => false
    };
    if (valid) continue;
    Console.Error.WriteLine(Usage);
    return 1;
}

void Log(string message) => Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss} {message}");

using var stop = new CancellationTokenSource();
// Ctrl+C sends SIGINT; Docker and systemd send SIGTERM. Cancel keeps the process alive until everything is closed
void OnSignal(PosixSignalContext context)
{
    context.Cancel = true;
    stop.Cancel();
}
using PosixSignalRegistration interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
using PosixSignalRegistration terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);

using var server = new GameServer(IPAddress.Any, port, maxPlayers, Log);
try
{
    server.Start();
}
catch (SocketException exception)
{
    Console.Error.WriteLine($"Cannot open port {port}: {exception.Message}");
    return 1;
}
Log($"Listening on port {server.Port}, up to {maxPlayers} players. Ctrl+C closes the server.");
await server.RunAsync(stop.Token);
return 0;
