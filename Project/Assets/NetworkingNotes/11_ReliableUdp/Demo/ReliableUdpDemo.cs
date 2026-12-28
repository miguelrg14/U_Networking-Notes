using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes.D11_ReliableUdp
{
    /// <summary>Two rooms whose doors and chests must match.</summary>
    public sealed partial class ReliableUdpDemo : DemoBase
    {
        private const float StepSeconds = 0.01f, Latency = 0.2f, Jitter = 0.06f, ResendAfter = 0.55f;
        private const int Items = 8, WaitingShown = 8;
        private const float ServerZ = 2.4f, ClientZ = -2.4f, AutoSeconds = 0.9f, RestSeconds = 3f;

        private static readonly Color groundColor = DemoUI.Hex(0x2D2B33);
        private static readonly Color floorColor = DemoUI.Hex(0x46404F);
        private static readonly Color frameColor = DemoUI.Hex(0x6B5A4A);
        private static readonly Color holeColor = DemoUI.Hex(0x14121A);
        private static readonly Color doorColor = DemoUI.Hex(0xB9783F);
        private static readonly Color chestColor = DemoUI.Hex(0x9C6A36);
        private static readonly Color openColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color goldColor = DemoUI.Hex(0xF4D35E);
        private static readonly Color dataColor = DemoUI.Hex(0xF4D35E);
        private static readonly Color resendColor = DemoUI.Hex(0xF08A3C);
        private static readonly Color ackColor = DemoUI.Hex(0x7FD6E8);
        private static readonly Color lostColor = DemoUI.Hex(0xE0533D);

        private readonly Transform[,] doors = new Transform[2, Items];
        private readonly Transform[,] prizes = new Transform[2, Items];
        private readonly bool[,] open = new bool[2, Items];
        private readonly Dictionary<int, int> itemOfSequence = new Dictionary<int, int>();
        private readonly Dictionary<int, double> firstSent = new Dictionary<int, double>();
        private SimulatedLink<byte[]> there, back;
        private NaiveSender naive;
        private ReliableChannel server, client;
        private PacketView packets, waiting;
        private Transform unackedSign;
        private float loss, accumulator, interval;
        private double nextAuto;
        private int step, next, sent, matched;

        protected override void Build(DemoMode mode)
        {
            loss = 0.25f;
            accumulator = 0f;
            interval = AutoSeconds;
            nextAuto = 0.3;
            step = 0;
            next = 0;
            sent = 0;
            matched = 0;
            itemOfSequence.Clear();
            firstSent.Clear();
            System.Array.Clear(open, 0, open.Length);

            there = new SimulatedLink<byte[]>(Latency, new System.Random(11)) { Jitter = Jitter };
            back = new SimulatedLink<byte[]>(Latency, new System.Random(23)) { Jitter = Jitter };
            naive = mode == DemoMode.Without ? new NaiveSender(there) : null;
            server = mode == DemoMode.With ? new ReliableChannel(there, ResendAfter) : null;
            client = mode == DemoMode.With ? new ReliableChannel(back, ResendAfter) : null;
            ApplyLoss();
            BuildScene();
            Stage.Frame(new Vector3(-0.45f, 0.4f, 0f), 9f, 42f);
        }

        protected override void Tick(float dt)
        {
            accumulator += Mathf.Min(dt, 0.25f);
            while (accumulator >= StepSeconds)
            {
                accumulator -= StepSeconds;
                Advance();
            }
            Draw();
        }

        protected override void DrawControls()
        {
            Button("Open next door", OpenNext, next < Items);
            Slider("Loss, both ways (%)", loss * 100f, 0f, 60f, value =>
            {
                loss = Mathf.Round(value) / 100f;
                ApplyLoss();
            });
        }

        protected override void Showcase()
        {
            loss = 0.35f;
            interval = 0.25f;
            ApplyLoss();
        }

        private void ApplyLoss()
        {
            there.Loss = loss;
            back.Loss = loss;
        }

        private double Now => step * (double)StepSeconds;

        private void OpenNext()
        {
            if (next >= Items) return;
            var payload = new[] { (byte)next };
            SetOpen(0, next, true);
            sent++;
            if (naive != null)
            {
                naive.Send(payload, Now);
                Flash(naive);
            }
            else
            {
                int sequence = server.Send(payload, Now);
                itemOfSequence[sequence] = next;
                firstSent[sequence] = Now;
                Flash(server);
                Flash(nameof(ReliablePacket));
            }
            Flash(there);
            next++;
            // After the last one, rest before the next round
            nextAuto = Now + (next < Items ? interval : RestSeconds);
        }

        private void Advance()
        {
            step++;
            double now = Now;
            if (now >= nextAuto)
            {
                if (next < Items) OpenNext();
                // A new round must not start while an event of this one can still arrive
                else if (there.InFlight.Count == 0 && back.InFlight.Count == 0 && (server == null || server.Unacked.Count == 0))
                    NewRound();
            }

            foreach (byte[] datagram in there.Receive(now))
            {
                if (client == null)
                {
                    Apply(datagram[0]);
                    continue;
                }
                int repeats = client.Duplicates;
                foreach (byte[] message in client.Receive(datagram, now)) Apply(message[0]);
                Flash(client);
                if (client.Duplicates > repeats) Log("Repeat discarded: its ack was lost or late");
            }
            if (server == null) return;
            foreach (byte[] datagram in back.Receive(now))
            {
                server.Receive(datagram, now);
                Flash(back);
            }
            int resends = server.Resends;
            server.Update(now);
            if (server.Resends > resends)
            {
                Flash(server);
                Log("No ack yet: sent again", LogKind.Bad);
            }
        }

        private void NewRound()
        {
            next = 0;
            for (int room = 0; room < 2; room++)
                for (int i = 0; i < Items; i++)
                    SetOpen(room, i, false);
            nextAuto = Now + interval;
            Log("New round: all closed");
        }

        private void Apply(int item)
        {
            matched++;
            SetOpen(1, item, true);
            Stage.Punch(doors[1, item]);
        }

        private static float ItemX(int i) => -4.1f + i * 1.17f;

        private void SetOpen(int room, int i, bool value)
        {
            open[room, i] = value;
            bool door = i % 2 == 0;
            Transform item = doors[room, i];
            float z = room == 0 ? ServerZ : ClientZ;
            // A door swings aside; the lid of a chest goes up and back
            if (door)
            {
                item.SetPositionAndRotation(new Vector3(ItemX(i) - (value ? 0.38f : 0f), 0.6f, z - (value ? 0.42f : 0.06f)),
                    Quaternion.Euler(0f, value ? 80f : 0f, 0f));
                Stage.Tint(item, value ? openColor : doorColor);
            }
            else
            {
                item.SetPositionAndRotation(new Vector3(ItemX(i), value ? 0.72f : 0.47f, z + (value ? 0.3f : 0f)),
                    Quaternion.Euler(value ? 60f : 0f, 0f, 0f));
                Stage.Tint(item, value ? openColor : chestColor);
            }
            prizes[room, i].gameObject.SetActive(value);
        }

        private void Draw()
        {
            double now = Now;
            packets.Begin();
            foreach (SimulatedLink<byte[]>.Flight flight in there.InFlight)
            {
                int item;
                bool again = false;
                if (server == null) item = flight.Message[0];
                else
                {
                    ReliablePacket packet = ReliablePacket.Decode(flight.Message);
                    item = itemOfSequence[packet.Sequence];
                    again = flight.SentAt > firstSent[packet.Sequence];
                }
                ShowPacket(ItemX(item) - 0.2f, ServerZ, ClientZ, flight, again ? resendColor : dataColor);
            }
            foreach (SimulatedLink<byte[]>.Flight flight in back.InFlight)
            {
                int item = itemOfSequence[ReliablePacket.Decode(flight.Message).Sequence];
                ShowPacket(ItemX(item) + 0.2f, ClientZ, ServerZ, flight, ackColor);
            }
            packets.End();

            waiting.Begin();
            int count = 0;
            if (server != null)
                foreach (int sequence in server.Unacked)
                    if (count < WaitingShown)
                        waiting.Show(new Vector3(-5.5f, 0.15f, ServerZ - 0.2f - count++ * 0.52f), resendColor, "#" + sequence);
            waiting.End();
            Stage.SetLabel(unackedSign, server == null ? "nothing kept" : "unacked: " + server.Unacked.Count);

            Metric("events matched / missing", matched + " / " + (sent - matched), sent > matched);
            Metric("packets sent", (there.Sent + back.Sent).ToString());
            Metric("resends", (server?.Resends ?? 0).ToString());
            Metric("repeats discarded", (client?.Duplicates ?? 0).ToString());
            Plot("Events not yet on the client", sent - matched, 10f);
        }

        private void ShowPacket(float x, float fromZ, float toZ, SimulatedLink<byte[]>.Flight flight, Color color)
        {
            float t = (float)flight.Progress(Now);
            float z = Mathf.Lerp(fromZ - Mathf.Sign(fromZ) * 0.6f, toZ - Mathf.Sign(toZ) * 0.6f, t);
            packets.Show(new Vector3(x, 0.3f + Mathf.Sin(Mathf.PI * t) * 0.6f, z), flight.Lost ? lostColor : color);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(-0.45f, -0.2f, 0f), new Vector3(11.4f, 0.2f, 7f), groundColor);
            for (int room = 0; room < 2; room++)
            {
                float z = room == 0 ? ServerZ : ClientZ;
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.08f, z), new Vector3(9.6f, 0.05f, 1.6f), floorColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(5f, 0.35f, z), new Vector3(0.35f, 0.9f, 0.5f), holeColor,
                    room == 0 ? "server" : "client");
                for (int i = 0; i < Items; i++) BuildItem(room, i, new Vector3(ItemX(i), 0f, z));
            }
            unackedSign = Stage.Add(PrimitiveType.Cube, new Vector3(-5.4f, 0.1f, ServerZ + 0.5f), new Vector3(0.5f, 0.2f, 0.3f), frameColor);
            packets = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.3f);
            waiting = new PacketView(Stage, PrimitiveType.Cube, new Vector3(0.4f, 0.25f, 0.35f));
        }

        private void BuildItem(int room, int i, Vector3 at)
        {
            if (i % 2 == 0)
            {
                Stage.Add(PrimitiveType.Cube, at + new Vector3(0f, 0.65f, 0.08f), new Vector3(0.95f, 1.4f, 0.12f), frameColor);
                Stage.Add(PrimitiveType.Cube, at + new Vector3(0f, 0.6f, 0f), new Vector3(0.76f, 1.22f, 0.08f), holeColor);
                prizes[room, i] = Stage.Add(PrimitiveType.Sphere, at + new Vector3(0f, 0.7f, -0.05f), Vector3.one * 0.25f, goldColor);
                doors[room, i] = Stage.Add(PrimitiveType.Cube, at, new Vector3(0.74f, 1.2f, 0.08f), doorColor);
            }
            else
            {
                Stage.Add(PrimitiveType.Cube, at + new Vector3(0f, 0.18f, 0f), new Vector3(0.8f, 0.42f, 0.55f), chestColor);
                prizes[room, i] = Stage.Add(PrimitiveType.Sphere, at + new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.3f, 0.35f), goldColor);
                doors[room, i] = Stage.Add(PrimitiveType.Cube, at, new Vector3(0.84f, 0.16f, 0.58f), chestColor);
            }
            SetOpen(room, i, false);
        }
    }
}
