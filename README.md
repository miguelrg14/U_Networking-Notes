# U_Networking-Notes

A playable gallery of **networking techniques** for games and servers, made with Unity and C#, plus a **real TCP game server**
in .NET that runs the same classes.

![Menu of the gallery](docs/screenshots/00_Menu.jpg)

Each scene runs the same situation **without** and **with** one technique. The packets are visible on their way, so you can see
what breaks and what fixes it. In every scene there is:

- a switch between both versions, with the same input and the same bad luck in both;
- sliders for the network: latency, loss, jitter, message rate;
- numbers and charts that compare them, measured from the code that runs;
- a class diagram that lights up when a class does something;
- a note with the problem, the solution and **when not to use it**, plus the code that matters.

For example, Backpressure: a server sends the state of the game to four clients, and one of them has a slow connection.

| Without backpressure | With backpressure |
|---|---|
| ![Backpressure, without](docs/screenshots/04_Backpressure_without.jpg) | ![Backpressure, with](docs/screenshots/04_Backpressure_with.jpg) |

## The demos

Click a picture to read the notes of that demo, with both versions side by side.

### TCP connections

What TCP does not do for you.

<table>
<tr>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/01_MessageFraming/README.md"><img src="docs/screenshots/01_MessageFraming_with.jpg" alt="Message Framing"></a><br><sub><b>01</b> · <b>Message Framing</b><br>Where one message ends and the next begins</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/02_Heartbeat/README.md"><img src="docs/screenshots/02_Heartbeat_with.jpg" alt="Heartbeat"></a><br><sub><b>02</b> · <b>Heartbeat</b><br>Noticing that a cable was pulled</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/03_ExponentialBackoff/README.md"><img src="docs/screenshots/03_ExponentialBackoff_with.jpg" alt="Exponential Backoff"></a><br><sub><b>03</b> · <b>Exponential Backoff</b><br>Coming back without a stampede</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/04_Backpressure/README.md"><img src="docs/screenshots/04_Backpressure_with.jpg" alt="Backpressure"></a><br><sub><b>04</b> · <b>Backpressure</b><br>A slow client must not fill the memory</sub></td>
</tr>
</table>

### Server design

How one server attends many clients, also the bad ones.

<table>
<tr>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/05_AsyncIO/README.md"><img src="docs/screenshots/05_AsyncIO_with.jpg" alt="Async I/O"></a><br><sub><b>05</b> · <b>Async I/O</b><br>Waiting without holding a thread</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/06_InterestManagement/README.md"><img src="docs/screenshots/06_InterestManagement_with.jpg" alt="Interest Management"></a><br><sub><b>06</b> · <b>Interest Management</b><br>Sending only what is near</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/07_RateLimiting/README.md"><img src="docs/screenshots/07_RateLimiting_with.jpg" alt="Rate Limiting"></a><br><sub><b>07</b> · <b>Rate Limiting</b><br>One client cannot take it all</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/08_ServerAuthority/README.md"><img src="docs/screenshots/08_ServerAuthority_with.jpg" alt="Server Authority"></a><br><sub><b>08</b> · <b>Server Authority</b><br>The client asks, the server decides</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/09_GracefulShutdown/README.md"><img src="docs/screenshots/09_GracefulShutdown_with.jpg" alt="Graceful Shutdown"></a><br><sub><b>09</b> · <b>Graceful Shutdown</b><br>Closing without losing work</sub></td>
</tr>
</table>

### Real time

How games hide a network that is late and loses packets.

<table>
<tr>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/10_UdpDatagrams/README.md"><img src="docs/screenshots/10_UdpDatagrams_with.jpg" alt="UDP Datagrams"></a><br><sub><b>10</b> · <b>UDP Datagrams</b><br>The newest position is worth more than the lost one</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/11_ReliableUdp/README.md"><img src="docs/screenshots/11_ReliableUdp_with.jpg" alt="Reliable UDP"></a><br><sub><b>11</b> · <b>Reliable UDP</b><br>Sequence numbers, acknowledgements and resends</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/12_DeltaCompression/README.md"><img src="docs/screenshots/12_DeltaCompression_with.jpg" alt="Delta Compression"></a><br><sub><b>12</b> · <b>Delta Compression</b><br>Only what changed since the confirmed state</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/13_SnapshotInterpolation/README.md"><img src="docs/screenshots/13_SnapshotInterpolation_with.jpg" alt="Snapshot Interpolation"></a><br><sub><b>13</b> · <b>Snapshot Interpolation</b><br>Others move smoothly, a little in the past</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/14_ClientPrediction/README.md"><img src="docs/screenshots/14_ClientPrediction_with.jpg" alt="Client Prediction"></a><br><sub><b>14</b> · <b>Client Prediction</b><br>Your player answers at once</sub></td>
<td align="center" valign="top" width="33%"><a href="Project/Assets/NetworkingNotes/15_LagCompensation/README.md"><img src="docs/screenshots/15_LagCompensation_with.jpg" alt="Lag Compensation"></a><br><sub><b>15</b> · <b>Lag Compensation</b><br>The server checks what the shooter saw</sub></td>
</tr>
</table>

### All together: Live Arena

<a href="Project/Assets/NetworkingNotes/16_LiveArena/README.md"><img src="docs/screenshots/16_LiveArena_with.jpg" alt="Live Arena"></a>

A small online game: you and five bots collect orbs. Pull a cable, restart the server or flood it, and see it recover.
In the browser the network is simulated. On a computer, a button joins the real server described below.

## The real server

[`Server/`](Server) has a TCP server in .NET 10 for the Live Arena. It is not a copy of the demos: it compiles the same `Core`
folders, so the classes explained in the scenes are the ones that attend real sockets.

| Class | Explained in | Its job in the server |
|---|---|---|
| `MessageFramer` | 01 | Cuts the bytes of TCP into messages, and refuses impossible lengths |
| `HeartbeatMonitor` | 02 | Frees the place of a client that went silent |
| `SendQueue` | 04 | Limits what waits for a slow client; a full queue disconnects it |
| `TokenBucket` | 07 | Refuses a flood of messages |
| `PendingInputs` | 14 | In the client: prediction and correction |
| `SnapshotBuffer` | 13 | In the client: smooth movement of the others |

The ideas of 05 (asynchronous sockets, no thread per client), 08 (clients send directions, never positions) and 09 (goodbye,
flush, close, with a deadline) are in its design too. `ReconnectBackoff` (03) is used by the arena inside Unity.

```
 Unity client ─┐                        ┌─ accept loop
 bots ─────────┼── TcpConnection ───────┤                    only the tick loop
 load test ────┘   framing, send queue  └─ tick loop, 20 Hz ─ touches ArenaHost:
                                                              no locks in the game
```

`ArenaHost` and `ArenaClient` only know an interface, `IMessageConnection`. One implementation is a TCP socket and the other a
simulated cable, so the tests can pull that cable, and the web version works where a page cannot open sockets.

### Run it

With the .NET 10 SDK:

```
dotnet run -c Release --project Server/Arena.Server
dotnet run -c Release --project Server/Arena.LoadTest -- --clients 30 --seconds 10
```

Or with Docker, from the root of the repository:

```
docker build -f Server/Dockerfile -t arena-server .
docker run --rm -p 7777:7777 arena-server
```

Then open the Live Arena in Unity (or in the Windows build) and press *Join the real server*.

![The Live Arena inside the real server](docs/screenshots/16_LiveArena_real_server.jpg)

*Unity connected over TCP to the server, together with eight bots of the load test.*

### Load test

Every client of the load test is a bot with its own socket that plays 20 times per second. The time goes from sending an input to
reading its confirmation, and includes the wait for the next tick of the server (up to 50 ms) and of the client (up to 50 ms).
One run of 10 s for each row, server and clients on the same PC (Windows 10, Intel Core i7-10750H), over loopback:

| Clients | Lost | States received | p50 | p95 | p99 |
|---|---|---|---|---|---|
| 30 | 0 | 5,999 of 6,000 | 95 ms | 129 ms | 146 ms |
| 100 | 0 | 20,120 of 20,000 | 101 ms | 138 ms | 154 ms |
| 200 | 0 | 40,180 of 40,000 | 107 ms | 261 ms | 289 ms |

A few states more than expected are normal, because the measure does not start exactly on a tick. Every client receives every
player, so the bytes grow with the square of the players: with 200 the tail is already longer. The next step would be demo 06.

### Limits

It is made to learn from. It has no encryption, no accounts and one room, so do not open it to the internet as it is.

## How to run the gallery

- **Unity 6000.7.0f1**, Universal Render Pipeline. Add the `Project` folder in Unity Hub (*Add > Add project from disk*).
- Open `Assets/NetworkingNotes/_Common/Scenes/00_Menu.unity` and press Play.

| Key | Action |
|---|---|
| Tab | Switch between without and with |
| N / B | Next / previous demo |
| R | Reset the demo |
| H | Hide the side panels |
| M | Menu |
| Arrows or WASD | Move, in the Live Arena with the autopilot off |

## How it is built

```
Project/Assets/NetworkingNotes/
  NN_Name/
    Core/    the technique, in plain C#
    Demo/    the Unity side: stage, controls, texts and diagram
    Tests/   NUnit tests of the core
    README.md
  _Common/
    Core/    the simulated network
    ...      shared stage, panels, menu and editor tools
Server/      the real server, its load test and its tests over sockets
CoreTests/   .NET projects that compile and test every Core folder without Unity
```

- **The network of the demos is simulated.** `SimulatedLink` behaves like UDP (delay, jitter, loss, no order) and
  `SimulatedStream` like TCP (order, resends, waiting behind a lost segment). Both are simple models: real TCP also has congestion
  control and faster resends. The random numbers have a fixed seed, so both versions of a demo meet the same luck.
- **The techniques do not know about Unity.** All the `Core` folders form one assembly with `noEngineReferences`, compiled for
  .NET Standard 2.1. That is what lets the server use them.
- **The naive versions are real code too**, and the tests also check their defect.
- **The names in the diagrams are the names in the code**, so a class can be searched for and found.
- **The art is made of Unity primitives**, created from code. There are no imported models or textures.
- **Scenes and notes are generated.** *Tools > Networking Notes > Build Gallery* rebuilds every scene, the build settings and the
  README of each demo, from the text that the demo itself shows.

## Tests

They need only the .NET 10 SDK, and run on GitHub Actions on every push:

```
dotnet test CoreTests/Tests/Tests.csproj     # the techniques
dotnet test Server/Arena.slnx                # the server, over real sockets
```

GitHub Actions also builds the Docker image, runs the load test against the container and checks that it closes in order. The tests
of the techniques appear in Unity too, in *Window > General > Test Runner > EditMode*.

## Builds

`.github/workflows/build.yml` builds the web version for GitHub Pages on every push to `main`, and a Windows build attached to
a release on every `v*` tag. It needs the repository secrets `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD`, and
*Settings > Pages > Source* set to *GitHub Actions*.

## Related

- [VS_CSharp-Networking](https://github.com/miguelrg14/VS_CSharp-Networking): a chat over TCP for the console, with TLS and a SQLite history.
- [U_Design-Patterns-Notes](https://github.com/miguelrg14/U_Design-Patterns-Notes): the sister gallery, about SOLID and design patterns.

## Licence

[MIT](LICENSE)
