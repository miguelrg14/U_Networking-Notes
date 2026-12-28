using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>Five lanes to one server: a flood with and without a token bucket at the door.</summary>
    public sealed partial class RateLimitingDemo : DemoBase
    {
        private const double StepSeconds = 0.02, Latency = 0.6, EffectSeconds = 0.4;
        private const int InboxCapacity = 30, ServerPerSecond = 10, BucketSize = 5, InboxColumns = 10;
        private const float ClientZ = -3.7f, DoorZ = -0.5f, InboxZ = 0.5f, ServerZ = 3.5f, PacketY = 0.3f;

        private struct Effect
        {
            public Vector3 From, To;
            public double At;
            public Color Color;
        }

        private static readonly Color[] clientColors =
        {
            DemoUI.Hex(0x5FB4F0), DemoUI.Hex(0x6ECDA5), DemoUI.Hex(0xF0605A), DemoUI.Hex(0xE8C55A), DemoUI.Hex(0xB48AE8)
        };
        private static readonly Color groundColor = DemoUI.Hex(0x2E3440);
        private static readonly Color laneColor = DemoUI.Hex(0x3A4152);
        private static readonly Color darkColor = DemoUI.Hex(0x1C202A);
        private static readonly Color metalColor = DemoUI.Hex(0x6B7280);
        private static readonly Color screenColor = DemoUI.Hex(0x9FD8F0);
        private static readonly Color tokenColor = DemoUI.Hex(0xFFD24A);

        private readonly Transform[,] tokens = new Transform[Traffic.Clients, BucketSize];
        private readonly List<(int Client, bool Burst)> sent = new List<(int Client, bool Burst)>();
        private readonly List<Request> served = new List<Request>();
        private readonly List<Effect> effects = new List<Effect>();
        private Traffic traffic;
        private Inbox inbox;
        private NaiveServer naive;
        private RateLimitedServer limited;
        private SimulatedLink<(int Client, bool Burst)> link;
        private PacketView packets, queued;
        private Transform inboxSign;
        private double now, accumulator, goodWait, worstWait;
        private float tokensPerSecond;
        private int goodServed, goodLost, floodRefused, burstLeft, burstAccepted;
        private bool saidFull, saidRefused;

        protected override void Build(DemoMode mode)
        {
            traffic = new Traffic(7);
            inbox = new Inbox(InboxCapacity, ServerPerSecond);
            tokensPerSecond = 2f;
            naive = mode == DemoMode.With ? null : new NaiveServer(inbox);
            limited = mode == DemoMode.With
                ? new RateLimitedServer(inbox, Traffic.Clients, BucketSize, tokensPerSecond, 0) : null;
            link = new SimulatedLink<(int Client, bool Burst)>(Latency, new System.Random(1));
            now = accumulator = goodWait = worstWait = 0;
            goodServed = goodLost = floodRefused = burstLeft = burstAccepted = 0;
            saidFull = saidRefused = false;
            effects.Clear();

            BuildScene(mode == DemoMode.With);
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.26f);
            queued = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.36f);
            Draw();
            Stage.Frame(new Vector3(0f, 0.3f, -0.1f), 9.4f, 42f);
        }

        protected override void Tick(float dt)
        {
            for (accumulator += Mathf.Min(dt, 0.25f); accumulator >= StepSeconds; accumulator -= StepSeconds) Step();
            Draw();
        }

        protected override void DrawControls()
        {
            Slider("Flood (requests per second)", (float)traffic.FloodPerSecond, 0f, 60f,
                value => traffic.FloodPerSecond = Mathf.Round(value));
            if (Mode == DemoMode.With)
                Slider("Tokens per second", tokensPerSecond, 0.5f, 10f, value =>
                {
                    tokensPerSecond = Mathf.Round(value * 2f) * 0.5f;
                    limited.SetRate(tokensPerSecond, now);
                });
            Button("Burst from player 1", Burst, burstLeft == 0);
        }

        protected override void Showcase() => Stage.After(2.1f, Burst);

        private void Burst()
        {
            traffic.Burst();
            burstLeft = Traffic.BurstSize;
            burstAccepted = 0;
            Log("Player 1 sends " + Traffic.BurstSize + " requests at once");
        }

        private void Step()
        {
            now += StepSeconds;
            sent.Clear();
            traffic.Step(StepSeconds, sent);
            foreach ((int Client, bool Burst) message in sent)
            {
                link.Send(message, now);
                Flash(traffic);
            }
            foreach ((int client, bool burst) in link.Receive(now)) Receive(client, burst);

            served.Clear();
            inbox.Serve(StepSeconds, served);
            foreach (Request request in served)
            {
                AddEffect(Slot(0), new Vector3(0f, 0.8f, ServerZ), clientColors[request.Client]);
                if (request.Client == Traffic.Flooder) continue;
                goodServed++;
                goodWait = now - request.ArrivedAt;
                worstWait = System.Math.Max(worstWait, goodWait);
            }
            effects.RemoveAll(effect => now - effect.At >= EffectSeconds);
        }

        private void Receive(int client, bool burst)
        {
            Arrival arrival;
            if (naive != null)
            {
                arrival = naive.Receive(client, now);
                Flash(naive);
            }
            else
            {
                arrival = limited.Receive(client, now);
                Flash(limited);
                Flash(nameof(TokenBucket));
            }
            if (arrival == Arrival.Queued) Flash(inbox);

            var door = new Vector3(Lane(client), PacketY, DoorZ);
            if (arrival == Arrival.Refused)
                AddEffect(door, door + new Vector3(client < Traffic.Flooder ? -0.8f : 0.8f, 0.2f, -1.2f), Color.gray);
            else if (arrival == Arrival.Dropped)
                AddEffect(door, door + new Vector3(0f, -0.6f, 0.4f), darkColor);

            if (client == Traffic.Flooder)
            {
                if (arrival == Arrival.Refused) floodRefused++;
            }
            else if (arrival != Arrival.Queued) goodLost++;

            if (arrival == Arrival.Dropped && !saidFull)
            {
                saidFull = true;
                Log("Inbox full: requests are lost, good ones too", LogKind.Bad);
            }
            if (arrival == Arrival.Refused && !saidRefused)
            {
                saidRefused = true;
                Log("Empty bucket: request refused at the door", LogKind.Good);
            }
            if (!burst) return;
            if (arrival == Arrival.Queued) burstAccepted++;
            if (--burstLeft == 0)
                Log("Burst: " + burstAccepted + " of " + Traffic.BurstSize + " accepted",
                    burstAccepted == Traffic.BurstSize ? LogKind.Good : LogKind.Bad);
        }

        private void AddEffect(Vector3 from, Vector3 to, Color color) =>
            effects.Add(new Effect { From = from, To = to, At = now, Color = color });

        private void Draw()
        {
            packets.Begin();
            foreach (var flight in link.InFlight)
            {
                int client = flight.Message.Client;
                var position = new Vector3(Lane(client), PacketY,
                    Mathf.Lerp(ClientZ + 0.5f, DoorZ, (float)flight.Progress(now)));
                packets.Show(position, clientColors[client]);
            }
            foreach (Effect effect in effects)
                packets.Show(Vector3.Lerp(effect.From, effect.To, (float)((now - effect.At) / EffectSeconds)), effect.Color);
            packets.End();

            queued.Begin();
            for (int i = 0; i < inbox.Waiting.Count; i++) queued.Show(Slot(i), clientColors[inbox.Waiting[i].Client]);
            queued.End();
            Stage.SetLabel(inboxSign, "inbox " + inbox.Waiting.Count + " / " + inbox.Capacity);

            if (limited != null)
                for (int client = 0; client < Traffic.Clients; client++)
                {
                    int whole = (int)limited.Tokens(client, now);
                    for (int i = 0; i < BucketSize; i++) tokens[client, i].gameObject.SetActive(i < whole);
                }

            Metric("good requests served", goodServed.ToString());
            Metric("good requests lost", goodLost.ToString(), goodLost > 0);
            Metric("flood refused at door", floodRefused.ToString());
            Metric("good wait (worst)", worstWait.ToString("0.0") + " s", worstWait > 1);
            Plot("Wait of a good request (s)", (float)goodWait, 4f);
        }

        private static float Lane(int client) => (client - 2) * 2.3f;

        private static Vector3 Slot(int index) =>
            new Vector3(-2.7f + index % InboxColumns * 0.6f, 0.2f, InboxZ + index / InboxColumns * 0.6f);

        private void BuildScene(bool withBuckets)
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(12.4f, 0.2f, 9.2f), groundColor);
            for (int i = 0; i < Traffic.Clients; i++)
            {
                float x = Lane(i);
                Stage.Add(PrimitiveType.Cube, new Vector3(x, -0.08f, (ClientZ + DoorZ) * 0.5f),
                    new Vector3(0.6f, 0.05f, DoorZ - ClientZ), laneColor);
                // A little computer: desk, screen and the player behind it
                Stage.Add(PrimitiveType.Cube, new Vector3(x, 0.1f, ClientZ), new Vector3(1f, 0.25f, 0.5f), darkColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(x, 0.55f, ClientZ + 0.1f), new Vector3(0.75f, 0.55f, 0.08f),
                    clientColors[i], i == Traffic.Flooder ? "flooder" : "player " + (i + 1));
                Stage.Add(PrimitiveType.Sphere, new Vector3(x, 0.4f, ClientZ - 0.55f), Vector3.one * 0.36f, clientColors[i]);
                Stage.Add(PrimitiveType.Capsule, new Vector3(x, 0.05f, ClientZ - 0.55f), new Vector3(0.4f, 0.22f, 0.3f), metalColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(x - 0.45f, 0.25f, DoorZ), new Vector3(0.12f, 0.7f, 0.2f), metalColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(x + 0.45f, 0.25f, DoorZ), new Vector3(0.12f, 0.7f, 0.2f), metalColor);
                if (!withBuckets) continue;
                Stage.Add(PrimitiveType.Cylinder, new Vector3(x + 0.85f, -0.05f, DoorZ - 0.7f),
                    new Vector3(0.55f, 0.04f, 0.55f), darkColor);
                for (int t = 0; t < BucketSize; t++)
                    tokens[i, t] = Stage.Add(PrimitiveType.Cylinder, new Vector3(x + 0.85f, 0.06f + t * 0.17f, DoorZ - 0.7f),
                        new Vector3(0.42f, 0.055f, 0.42f), tokenColor);
            }

            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.08f, InboxZ + 0.6f), new Vector3(6.3f, 0.06f, 1.9f), darkColor);
            inboxSign = Stage.Add(PrimitiveType.Cube, new Vector3(-4f, 0.15f, InboxZ + 0.6f), new Vector3(0.25f, 0.5f, 0.25f), metalColor);
            for (int i = -1; i <= 1; i++)
            {
                var position = new Vector3(i * 1.05f, 0.65f, ServerZ);
                Stage.Add(PrimitiveType.Cube, position, new Vector3(0.95f, 1.4f, 0.7f), darkColor,
                    i == 0 ? "server, " + ServerPerSecond + " per second" : "");
                for (int lamp = 0; lamp < 4; lamp++)
                    Stage.Add(PrimitiveType.Cube, position + new Vector3(0f, -0.45f + lamp * 0.3f, -0.37f),
                        new Vector3(0.7f, 0.07f, 0.03f), lamp % 2 == 0 ? screenColor : metalColor);
            }
        }
    }
}
