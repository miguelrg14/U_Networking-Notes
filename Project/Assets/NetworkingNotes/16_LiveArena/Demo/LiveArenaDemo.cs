using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NetworkingNotes.D01_MessageFraming;
using NetworkingNotes.D02_Heartbeat;
using NetworkingNotes.D03_ExponentialBackoff;
using NetworkingNotes.D04_Backpressure;
using NetworkingNotes.D07_RateLimiting;
using NetworkingNotes.D13_SnapshotInterpolation;
using NetworkingNotes.D14_ClientPrediction;
using UnityEngine;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>
    /// You and five bots in one arena. The server and all the clients run here over simulated cables;
    /// on a computer, the same client can also enter the real server of the Server folder.
    /// </summary>
    public sealed partial class LiveArenaDemo : DemoBase
    {
        private const int Bots = 5, FloodMessages = 300, RealPort = 7777;
        private const string RealHost = "127.0.0.1";
        private const double RestartSeconds = 2;
        private const float ChartMax = 600f;

        private static readonly string[] names = { "you", "ada", "bruno", "carla", "dani", "eva" };
        private static readonly Color groundColor = DemoUI.Hex(0x2E3340);
        private static readonly Color floorColor = DemoUI.Hex(0x3A4258);
        private static readonly Color tileColor = DemoUI.Hex(0x424B64);
        private static readonly Color borderColor = DemoUI.Hex(0x7C89A8);
        private static readonly Color darkColor = DemoUI.Hex(0x1C1F2B);
        private static readonly Color cableColor = DemoUI.Hex(0x566079);
        private static readonly Color brokenColor = DemoUI.Hex(0xE25D5D);
        private static readonly Color orbColor = DemoUI.Hex(0xF7D154);
        private static readonly Color ghostColor = DemoUI.Hex(0xAFC3D6);
        private static readonly Color stateColor = DemoUI.Hex(0xE6E9F0);
        private static readonly Color[] colors =
        {
            DemoUI.Hex(0x5CC27A), DemoUI.Hex(0xE27D60), DemoUI.Hex(0x5AA9E6),
            DemoUI.Hex(0xC38FE0), DemoUI.Hex(0xF2A541), DemoUI.Hex(0x4FD1C5)
        };

        /// <summary>One computer: its cable, its client and, when it falls, its wait to come back.</summary>
        private sealed class Seat
        {
            public string Name;
            public Color Color;
            public SimulatedConnection Cable, ServerEnd;
            public ArenaClient Client;
            public ReconnectBackoff Backoff;
            public double RetryAt;
            public Transform Line, Screen;
        }

        private readonly List<Seat> seats = new List<Seat>();
        private System.Random random;
        private ArenaHost host;
        private PacketView packets, bodies, heads, orbs, ghosts;
        private double now, tickTime, restartAt;
        private float latency = 0.08f;
        private bool autopilot = true;
        private int ticks, refused, scores;

        private Task<TcpConnection> connecting;
        private TcpConnection realConnection;
        private ArenaClient realClient;
        private Transform rack;

        private bool IsReal => realClient != null;
        private ArenaClient You => IsReal ? realClient : seats[0].Client;

        protected override void Build(DemoMode mode)
        {
            LeaveReal();
            seats.Clear();
            random = new System.Random(16);
            host = new ArenaHost(ArenaHost.IdLimit, random);
            now = tickTime = 0;
            restartAt = double.PositiveInfinity;
            ticks = refused = scores = 0;
            BuildStage();
            for (int i = 0; i <= Bots; i++)
            {
                var from = new Vector3(-6.5f + 2.6f * i, 0.4f, 6.9f);
                var seat = new Seat
                {
                    Name = names[i], Color = colors[i], Backoff = new ReconnectBackoff(0.5, 8, random),
                    Line = Stage.Line(from, RackPlug(i), cableColor, 0.07f)
                };
                Stage.Add(PrimitiveType.Cube, from + new Vector3(0f, -0.3f, 0f), new Vector3(1.2f, 0.2f, 0.8f), darkColor);
                seat.Screen = Stage.Add(PrimitiveType.Cube, from + new Vector3(0f, 0.15f, 0f), new Vector3(1f, 0.7f, 0.12f), seat.Color, names[i]);
                seats.Add(seat);
                Connect(seat);
            }
        }

        protected override void Tick(float dt)
        {
            now += dt;
            if (now >= restartAt)
            {
                restartAt = double.PositiveInfinity;
                host = new ArenaHost(ArenaHost.IdLimit, random);
                refused = 0;
                Log("The server is back", LogKind.Good);
            }
            FinishConnecting();
            foreach (Seat seat in seats)
            {
                seat.Cable?.Advance(now);
                seat.ServerEnd?.Advance(now);
                seat.Client?.Receive(now);
                ComeBack(seat);
            }
            ReceiveReal();

            // After a long pause of the browser tab, playing every lost tick at once would freeze it
            tickTime = Math.Max(tickTime, now - 0.25);
            while (tickTime < now)
            {
                tickTime += ArenaRules.TickSeconds;
                Step();
            }
            Draw();
            ShowNumbers();
        }

        protected override void DrawControls()
        {
            if (connecting != null || IsReal)
            {
                GUILayout.Label(IsReal ? "Inside the real server, over TCP" : "Connecting...", DemoUI.Small);
                Toggle("Autopilot", autopilot, value => autopilot = value);
                Button("Leave the real server", Rebuild, IsReal);
                return;
            }
            Slider("Latency, one way (ms)", latency * 1000f, 10f, 250f, SetLatency);
            Button("Pull a cable", PullCable);
            Button("Restart the server", RestartServer, double.IsPositiveInfinity(restartAt));
            Button("Flood the server", Flood);
            Toggle("Autopilot", autopilot, value => autopilot = value);
#if !UNITY_WEBGL || UNITY_EDITOR
            // A browser page cannot open a TCP socket
            Button("Join the real server (localhost)", JoinReal);
#endif
        }

        protected override void Showcase()
        {
            SetLatency(150f);
            PullCable();
            Stage.After(1.2f, Flood);
        }

        private void OnDestroy() => LeaveReal();

        private void SetLatency(float milliseconds)
        {
            latency = milliseconds / 1000f;
            foreach (Seat seat in seats) seat.Cable?.SetLatency(latency);
        }

        private void Connect(Seat seat)
        {
            (seat.Cable, seat.ServerEnd) = SimulatedConnection.Pair(latency, random);
            seat.Cable.Advance(now);
            seat.ServerEnd.Advance(now);
            seat.Client = new ArenaClient(seat.Cable, seat.Name);
            host.Accept(seat.ServerEnd, now);
        }

        private void ComeBack(Seat seat)
        {
            if (seat.Client != null)
            {
                if (seat.Client.IsPlaying) seat.Backoff.Reset();
                if (seat.Client.IsOpen) return;
                Log(seat.Name + ": " + (seat.Client.Goodbye ?? "connection lost"), LogKind.Bad);
                seat.Client = null;
                seat.RetryAt = now + seat.Backoff.NextDelay();
            }
            if (now < seat.RetryAt) return;
            Flash(nameof(ReconnectBackoff));
            if (double.IsPositiveInfinity(restartAt)) Connect(seat);
            else seat.RetryAt = now + seat.Backoff.NextDelay();
        }

        private void Step()
        {
            ticks++;
            foreach (Seat seat in seats)
                if (seat.Client != null) Play(seat.Client, seat != seats[0] || autopilot);
            if (IsReal) Play(realClient, autopilot);

            int players = host.Players;
            if (double.IsPositiveInfinity(restartAt)) host.Tick(now);
            if (host.Players < players) Flash(nameof(HeartbeatMonitor));
            if (host.Refused > refused) Flash(nameof(TokenBucket));
            refused = host.Refused;

            // Often enough to look alive, not so often that nothing stands out
            if (ticks % 20 == 0) Flash(nameof(ArenaClient));
            if (ticks % 20 == 5) Flash(IsReal ? nameof(TcpConnection) : nameof(SimulatedConnection));
            if (ticks % 20 == 8) Flash(nameof(MessageFramer));
            if (ticks % 20 == 11 && IsReal) Flash(nameof(SendQueue<int>));
            if (ticks % 20 == 14 && You != null && You.PendingCount > 0) Flash(nameof(PendingInputs<int>));
            if (ticks % 20 == 17) Flash(nameof(SnapshotBuffer));
            int total = You?.State == null ? 0 : You.State.Players.Sum(player => player.Score);
            if (total > scores) Flash(nameof(ArenaHost));
            scores = total;
        }

        private void Play(ArenaClient client, bool automatic)
        {
            (sbyte x, sbyte z) = automatic ? ArenaBot.Decide(client) : ReadKeys();
            client.Tick(x, z, now);
        }

        private static (sbyte, sbyte) ReadKeys()
        {
            int x = (Held(KeyCode.RightArrow, KeyCode.D) ? 1 : 0) - (Held(KeyCode.LeftArrow, KeyCode.A) ? 1 : 0);
            int z = (Held(KeyCode.UpArrow, KeyCode.W) ? 1 : 0) - (Held(KeyCode.DownArrow, KeyCode.S) ? 1 : 0);
            return ((sbyte)x, (sbyte)z);
        }

        private static bool Held(KeyCode arrow, KeyCode letter) => Input.GetKey(arrow) || Input.GetKey(letter);

        private void PullCable()
        {
            Seat seat = seats.Skip(1).FirstOrDefault(other => other.Client != null && other.Client.IsPlaying && !other.Cable.Cut);
            if (seat == null) return;
            seat.Cable.CutCable();
            Log("The cable of " + seat.Name + " is out. Nobody is told", LogKind.Bad);
        }

        private void RestartServer()
        {
            host.Stop("The server restarts");
            restartAt = now + RestartSeconds;
        }

        private void Flood()
        {
            Seat seat = seats[Bots];
            if (seat.Client == null) return;
            for (int i = 0; i < FloodMessages; i++) seat.Cable.Send(ArenaProtocol.Pong());
            Log($"{seat.Name} sends {FloodMessages} messages at once", LogKind.Bad);
        }

        private void JoinReal()
        {
            connecting = TcpConnection.ConnectAsync(RealHost, RealPort);
        }

        private void FinishConnecting()
        {
            if (connecting == null || !connecting.IsCompleted) return;
            Task<TcpConnection> finished = connecting;
            connecting = null;
            if (finished.IsFaulted)
            {
                Log($"No server on {RealHost}:{RealPort}: {finished.Exception.GetBaseException().Message}", LogKind.Bad);
                return;
            }
            realConnection = finished.Result;
            realClient = new ArenaClient(realConnection, "unity" + random.Next(100, 1000));
            Stage.SetLabel(rack, "real server " + RealHost + ":" + RealPort);
            Log("Connected to the real server", LogKind.Good);
        }

        private void ReceiveReal()
        {
            if (!IsReal) return;
            try
            {
                realClient.Receive(now);
            }
            catch (InvalidDataException exception)
            {
                Log(exception.Message, LogKind.Bad);
                realConnection.Close();
            }
            if (realClient.IsOpen) return;
            string reason = realClient.Goodbye ?? "connection lost";
            LeaveReal();
            Stage.SetLabel(rack, "server");
            Log("Real server: " + reason, LogKind.Bad);
        }

        private void LeaveReal()
        {
            // One that is still on its way is closed when it arrives
            connecting?.ContinueWith(late => late.Result.Close(), TaskContinuationOptions.OnlyOnRanToCompletion);
            connecting = null;
            realConnection?.Close();
            realConnection = null;
            realClient = null;
        }

        private void ShowNumbers()
        {
            ArenaClient you = You;
            bool playing = you != null && you.IsPlaying;
            Metric("Players", playing ? you.State.Players.Count.ToString() : "-");
            Metric("Input to confirmation", playing ? $"{you.RoundTrip * 1000:0} ms" : "-");
            Metric("Inputs not confirmed", playing ? you.PendingCount.ToString() : "-");
            Metric("Corrections", playing ? you.Corrections.ToString() : "-");
            if (!IsReal) Metric("Messages refused", host.Refused.ToString(), host.Refused > 0);
            if (playing) Plot("input to confirmation (ms)", (float)you.RoundTrip * 1000f, ChartMax);
        }

        private void Draw()
        {
            DrawCables();
            bodies.Begin();
            heads.Begin();
            orbs.Begin();
            ghosts.Begin();
            ArenaClient you = You;
            if (you != null && you.IsPlaying)
            {
                float bob = 0.55f + 0.1f * Mathf.Sin((float)now * 3f);
                foreach ((float x, float z) in you.State.Orbs) orbs.Show(new Vector3(x, bob, z), orbColor);
                foreach (PlayerState player in you.State.Players)
                {
                    bool mine = player.Id == you.Id;
                    float x = you.X, z = you.Z;
                    if (!mine && !you.TryGetOther(player.Id, now, out x, out z)) continue;
                    you.Names.TryGetValue(player.Id, out string name);
                    Seat seat = IsReal ? null : seats.Find(other => other.Name == name);
                    Color color = seat?.Color ?? colors[mine ? 0 : 1 + player.Id % Bots];
                    if (mine) ghosts.Show(new Vector3(player.X, 0.06f, player.Z), ghostColor);
                    bodies.Show(new Vector3(x, 0.5f, z), color);
                    heads.Show(new Vector3(x, 1.2f, z), color, (mine ? "you" : name) + " " + player.Score);
                }
            }
            bodies.End();
            heads.End();
            orbs.End();
            ghosts.End();
        }

        private void DrawCables()
        {
            packets.Begin();
            // One side of the cable for each direction
            Vector3 lane = Vector3.right * 0.16f;
            for (int i = 0; i < seats.Count; i++)
            {
                Seat seat = seats[i];
                bool broken = seat.Client == null || seat.Cable.Cut;
                Stage.Tint(seat.Line, IsReal ? groundColor : broken ? brokenColor : cableColor);
                Stage.Tint(seat.Screen, IsReal ? cableColor : broken ? darkColor : seat.Color);
                if (IsReal || broken) continue;
                Vector3 computer = seat.Screen.position + Vector3.up * 0.1f, plug = RackPlug(i) + Vector3.up * 0.1f;
                foreach (SimulatedStream.Segment segment in seat.Cable.Outgoing.Waiting)
                    packets.Show(Vector3.Lerp(computer, plug, (float)segment.Progress(now)) - lane, seat.Color);
                foreach (SimulatedStream.Segment segment in seat.ServerEnd.Outgoing.Waiting)
                    packets.Show(Vector3.Lerp(plug, computer, (float)segment.Progress(now)) + lane, stateColor);
            }
            packets.End();
        }

        private static Vector3 RackPlug(int seat) => new Vector3(-1f + 0.4f * seat, 0.4f, 10.4f);

        private void BuildStage()
        {
            const float width = ArenaRules.HalfWidth * 2f, depth = ArenaRules.HalfDepth * 2f, edge = 0.6f;
            Stage.Frame(new Vector3(0f, 0f, 2.7f), 14.2f, 42f);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.3f, 2.6f), new Vector3(19f, 0.2f, 20f), groundColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.1f, 0f), new Vector3(width + 2f * edge, 0.2f, depth + 2f * edge), floorColor);
            for (int x = 0; x < 8; x++)
            for (int z = 0; z < 5; z++)
                if ((x + z) % 2 == 0)
                    Stage.Add(PrimitiveType.Cube, new Vector3(-7f + 2f * x, 0f, -4f + 2f * z), new Vector3(2f, 0.02f, 2f), tileColor);
            float outX = ArenaRules.HalfWidth + edge, outZ = ArenaRules.HalfDepth + edge;
            foreach (int side in new[] { -1, 1 })
            {
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.1f, side * outZ), new Vector3(outX * 2f, 0.4f, 0.2f), borderColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(side * outX, 0.1f, 0f), new Vector3(0.2f, 0.4f, outZ * 2f), borderColor);
            }

            rack = Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.7f, 10.9f), new Vector3(3f, 1.8f, 0.8f), darkColor, "server");
            for (int i = 0; i < 4; i++)
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.2f + 0.35f * i, 10.48f), new Vector3(2.5f, 0.1f, 0.05f), colors[0]);

            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.24f);
            bodies = new PacketView(Stage, PrimitiveType.Capsule, new Vector3(0.65f, 0.5f, 0.65f));
            heads = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.5f);
            orbs = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.45f);
            ghosts = new PacketView(Stage, PrimitiveType.Cylinder, new Vector3(0.9f, 0.03f, 0.9f));
        }
    }
}
