using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>The world of the server, the copy of the client and the packets between them.</summary>
    public sealed partial class DeltaCompressionDemo : DemoBase
    {
        private const float StepSeconds = 0.01f, Latency = 0.15f, Jitter = 0.02f;
        private const int StepsPerTick = 5, TicksPerSecond = 20;
        private const float WorldX = 3.6f, BytesPerUnit = 30f, BarZ = -4.7f;

        private static readonly Color groundColor = DemoUI.Hex(0x2B3138);
        private static readonly Color floorColor = DemoUI.Hex(0x3E4650);
        private static readonly Color crateColor = DemoUI.Hex(0x8A6A48);
        private static readonly Color sentColor = DemoUI.Hex(0xF4D35E);
        private static readonly Color wrongColor = DemoUI.Hex(0xE0533D);
        private static readonly Color packetColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color ackColor = DemoUI.Hex(0x7FD6E8);
        private static readonly Color rackColor = DemoUI.Hex(0x20242E);
        private static readonly Color slotColor = DemoUI.Hex(0x4A5270);

        private readonly Transform[] serverCrates = new Transform[CrateWorld.Count];
        private readonly Transform[] clientCrates = new Transform[CrateWorld.Count];
        private readonly Dictionary<int, Snapshot> history = new Dictionary<int, Snapshot>();
        private readonly HashSet<int> inPacket = new HashSet<int>();
        private CrateWorld world;
        private SimulatedLink<byte[]> down;
        private SimulatedLink<int> up;
        private DeltaEncoder encoder;
        private DeltaDecoder decoder;
        private Snapshot shown;
        private PacketView packets;
        private Transform bar;
        private float loss, accumulator;
        private int step, bytes, totalBytes, snapshots, wrong;

        protected override void Build(DemoMode mode)
        {
            loss = 0.1f;
            accumulator = 0f;
            step = 0;
            bytes = 0;
            totalBytes = 0;
            snapshots = 0;
            wrong = 0;
            shown = null;
            history.Clear();
            inPacket.Clear();

            world = new CrateWorld(new System.Random(5)) { Moving = 6 };
            down = new SimulatedLink<byte[]>(Latency, new System.Random(6)) { Jitter = Jitter, Loss = loss };
            up = new SimulatedLink<int>(Latency, new System.Random(8)) { Jitter = Jitter, Loss = loss };
            encoder = mode == DemoMode.With ? new DeltaEncoder() : null;
            decoder = mode == DemoMode.With ? new DeltaDecoder(CrateWorld.Count) : null;
            BuildScene();
            Stage.Frame(new Vector3(0f, 0f, -0.75f), 9.8f, 50f);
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
            Slider("Crates that move", world.Moving, 0f, CrateWorld.Count, value => world.Moving = Mathf.RoundToInt(value));
            Slider("Loss, both ways (%)", loss * 100f, 0f, 50f, value =>
            {
                loss = Mathf.Round(value) / 100f;
                down.Loss = loss;
                up.Loss = loss;
            });
        }

        protected override void Showcase() => world.Moving = 7;

        private void Advance()
        {
            step++;
            double now = step * (double)StepSeconds;
            if (step % StepsPerTick == 0) SendSnapshot(now);

            foreach (byte[] packet in down.Receive(now))
            {
                if (decoder == null)
                {
                    Snapshot read = NaiveSnapshots.Read(packet);
                    if (shown == null || read.Tick > shown.Tick) ShowClient(read, null);
                }
                else if (decoder.Decode(packet))
                {
                    up.Send(decoder.Latest.Tick, now);
                    Flash(decoder);
                    ShowClient(decoder.Latest, decoder.Changed);
                }
            }
            if (encoder == null) return;
            foreach (int tick in up.Receive(now)) encoder.Acknowledge(tick);
        }

        private void SendSnapshot(double now)
        {
            Snapshot current = world.Step();
            history[current.Tick] = current;
            // Nothing in flight is older than this
            history.Remove(current.Tick - 100);

            byte[] packet;
            inPacket.Clear();
            if (encoder == null)
            {
                packet = NaiveSnapshots.Write(current);
                for (int i = 0; i < current.Count; i++) inPacket.Add(i);
                Flash(nameof(NaiveSnapshots));
            }
            else
            {
                packet = encoder.Encode(current);
                DeltaCodec.ReadHeader(packet, out _, out int baselineTick);
                for (int i = 0; i < current.Count; i++)
                    if (baselineTick == DeltaCodec.NoBaseline || !current.Same(history[baselineTick], i)) inPacket.Add(i);
                Flash(encoder);
                Flash(nameof(DeltaCodec));
            }
            down.Send(packet, now);
            Flash(world);
            Flash(current);
            Flash(down);

            bytes = packet.Length;
            totalBytes += bytes;
            snapshots++;
            for (int i = 0; i < current.Count; i++)
                Place(serverCrates[i], -WorldX, current, i, inPacket.Contains(i) ? sentColor : crateColor);
        }

        private void ShowClient(Snapshot snapshot, IReadOnlyList<int> changed)
        {
            shown = snapshot;
            Snapshot truth = history[snapshot.Tick];
            wrong = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                bool differs = !snapshot.Same(truth, i);
                if (differs) wrong++;
                Place(clientCrates[i], WorldX, snapshot, i, differs ? wrongColor : changed == null ? sentColor : crateColor);
            }
            if (changed == null) return;
            foreach (int i in changed) Stage.Tint(clientCrates[i], sentColor);
        }

        private void Place(Transform crate, float centreX, Snapshot snapshot, int i, Color color)
        {
            crate.position = new Vector3(centreX + Snapshot.Metres(snapshot.X[i]), 0.2f, Snapshot.Metres(snapshot.Z[i]));
            Stage.Tint(crate, color);
        }

        private void Draw()
        {
            double now = step * (double)StepSeconds;
            packets.Begin();
            foreach (SimulatedLink<byte[]>.Flight flight in down.InFlight)
            {
                float t = (float)flight.Progress(now);
                Transform box = packets.Show(new Vector3(Mathf.Lerp(-1.1f, 1.1f, t), 0.5f, 1f),
                    flight.Lost ? wrongColor : packetColor);
                // Its length is to scale with its bytes
                box.localScale = new Vector3(0.22f, 0.22f, flight.Message.Length / 100f);
            }
            foreach (SimulatedLink<int>.Flight flight in up.InFlight)
            {
                float t = (float)flight.Progress(now);
                packets.Show(new Vector3(Mathf.Lerp(1.1f, -1.1f, t), 0.3f, -2.2f), flight.Lost ? wrongColor : ackColor)
                    .localScale = Vector3.one * 0.14f;
            }
            packets.End();

            float length = Mathf.Max(0.05f, bytes / BytesPerUnit);
            bar.localScale = new Vector3(length, 0.35f, 0.4f);
            bar.position = new Vector3(-5.2f + length * 0.5f, 0.1f, BarZ);
            Stage.SetLabel(bar, bytes + " bytes");

            float average = snapshots == 0 ? 0f : (float)totalBytes / snapshots;
            Metric("bytes per snapshot", bytes.ToString(), bytes >= 244);
            Metric("average KB/s at 20 per second", (average * TicksPerSecond / 1000f).ToString("0.00"), average >= 244f);
            Metric("wrong crates", wrong.ToString(), wrong > 0);
            Plot("Bytes per snapshot", bytes, 320f);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, -0.7f), new Vector3(11.4f, 0.2f, 9.2f), groundColor);
            var size = new Vector3(CrateWorld.Columns * CrateWorld.Spacing + 0.2f, 0.05f, CrateWorld.Rows * CrateWorld.Spacing + 0.1f);
            Stage.Add(PrimitiveType.Cube, new Vector3(-WorldX, -0.08f, 0f), size, floorColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(WorldX, -0.08f, 0f), size, floorColor);
            for (int i = 0; i < CrateWorld.Count; i++)
            {
                serverCrates[i] = Stage.Add(PrimitiveType.Cube, new Vector3(-WorldX, 0.2f, 0f), Vector3.one * 0.38f, crateColor);
                clientCrates[i] = Stage.Add(PrimitiveType.Cube, new Vector3(WorldX, 0.2f, 0f), Vector3.one * 0.38f, crateColor);
                // Before the first packet the client has no crates to draw
                clientCrates[i].position = new Vector3(WorldX, -1f, 0f);
            }

            // Server rack and player screen between the two worlds
            Stage.Add(PrimitiveType.Cube, new Vector3(-0.7f, 0.5f, 3f), new Vector3(0.7f, 1.2f, 0.7f), rackColor, "server");
            for (int i = 0; i < 4; i++)
                Stage.Add(PrimitiveType.Cube, new Vector3(-0.7f, 0.2f + i * 0.25f, 2.64f), new Vector3(0.5f, 0.07f, 0.03f), packetColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0.7f, 0.65f, 3f), new Vector3(0.9f, 0.7f, 0.1f), rackColor, "client");
            Stage.Add(PrimitiveType.Cube, new Vector3(0.7f, 0.65f, 2.93f), new Vector3(0.75f, 0.55f, 0.02f), slotColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0.7f, 0.15f, 3f), new Vector3(0.2f, 0.35f, 0.15f), rackColor);
            Stage.Line(new Vector3(-1.1f, 0f, 1f), new Vector3(1.1f, 0f, 1f), slotColor, 0.08f);

            float whole = 244f / BytesPerUnit;
            Stage.Add(PrimitiveType.Cube, new Vector3(-5.2f + whole * 0.5f, -0.04f, BarZ), new Vector3(whole, 0.05f, 0.55f), slotColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(-5.2f + whole, 0.1f, BarZ), new Vector3(0.08f, 0.35f, 0.7f), ackColor,
                "whole world: 244");
            bar = Stage.Add(PrimitiveType.Cube, new Vector3(-5.2f, 0.1f, BarZ), Vector3.one * 0.3f, packetColor);
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.2f);
        }
    }
}
