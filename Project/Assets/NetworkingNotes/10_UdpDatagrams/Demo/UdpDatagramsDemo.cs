using System;
using NetworkingNotes.D01_MessageFraming;
using UnityEngine;

namespace NetworkingNotes.D10_UdpDatagrams
{
    /// <summary>A car on one computer, and the car that the other player sees.</summary>
    public sealed partial class UdpDatagramsDemo : DemoBase
    {
        private const float StepSeconds = 0.01f, TurnSpeed = 1.3f, RadiusX = 2.1f, RadiusZ = 1.9f;
        private const int StepsPerSend = 5, QueueShown = 14;
        private const double Jitter = 0.06;

        private static readonly Vector3 SenderCentre = new Vector3(-3.1f, 0f, 0f), SeenCentre = new Vector3(3.1f, 0f, 0f);
        private static readonly Color groundColor = DemoUI.Hex(0x2F3830);
        private static readonly Color roadColor = DemoUI.Hex(0x4B4F58);
        private static readonly Color markColor = DemoUI.Hex(0x9A9C8E);
        private static readonly Color realColor = DemoUI.Hex(0xF0C24A);
        private static readonly Color seenColor = DemoUI.Hex(0x5AB4F0);
        private static readonly Color ghostColor = DemoUI.Hex(0x8C7A45);
        private static readonly Color glassColor = DemoUI.Hex(0xD8E4F0);
        private static readonly Color packetColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color lostColor = DemoUI.Hex(0xE0533D);
        private static readonly Color blockedColor = DemoUI.Hex(0xF08A3C);
        private static readonly Color darkColor = DemoUI.Hex(0x22252F);

        private SimulatedStream stream;
        private SimulatedLink<byte[]> link;
        private TcpPositions tcp;
        private UdpPositions udp;
        private PacketView packets, queued;
        private Transform car, cabin, seen, seenCabin, ghost, queueSign;
        private float latency, loss, accumulator;
        private int step, sequence;
        private bool frozen;

        protected override void Build(DemoMode mode)
        {
            latency = 0.1f;
            loss = 0.1f;
            accumulator = 0f;
            step = 0;
            sequence = 0;
            frozen = false;
            stream = null;
            link = null;
            tcp = null;
            udp = null;
            if (mode == DemoMode.Without)
            {
                stream = new SimulatedStream(latency, new System.Random(7));
                tcp = new TcpPositions(stream);
            }
            else
            {
                link = new SimulatedLink<byte[]>(latency, new System.Random(7)) { Jitter = Jitter };
                udp = new UdpPositions(link);
            }
            ApplyNetwork();
            BuildScene();
            Stage.Frame(new Vector3(0f, 0.2f, -0.2f), 9.2f, 42f);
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
            Slider("Loss (%)", loss * 100f, 0f, 40f, value =>
            {
                loss = Mathf.Round(value) / 100f;
                ApplyNetwork();
            });
            Slider("Latency, one way (ms)", latency * 1000f, 20f, 300f, value =>
            {
                latency = Mathf.Round(value) / 1000f;
                ApplyNetwork();
            });
        }

        protected override void Showcase()
        {
            loss = 0.2f;
            latency = 0.2f;
            ApplyNetwork();
        }

        private void ApplyNetwork()
        {
            if (stream != null)
            {
                stream.Latency = latency;
                stream.Loss = loss;
            }
            else
            {
                link.Latency = latency;
                link.Loss = loss;
            }
        }

        private RemoteView View => tcp != null ? tcp.View : udp.View;

        private double Now => step * (double)StepSeconds;

        private static Vector3 OnTrack(float time) =>
            new Vector3(Mathf.Cos(time * TurnSpeed) * RadiusX, 0f, Mathf.Sin(time * TurnSpeed) * RadiusZ);

        private void Advance()
        {
            step++;
            double now = Now;
            if (step % StepsPerSend == 0)
            {
                Vector3 position = OnTrack((float)now);
                var update = new PositionUpdate(sequence++, (float)now, position.x, position.z);
                if (tcp != null) tcp.Send(update, now);
                else udp.Send(update, now);
                Flash(nameof(PositionUpdate));
                if (tcp != null) Flash(nameof(SimulatedStream));
                else Flash(link);
            }

            float before = View.HasPosition ? View.Latest.Sequence : -1;
            if (tcp != null) tcp.Receive(now);
            else udp.Receive(now);
            bool news = View.HasPosition && View.Latest.Sequence != before;
            if (news)
            {
                Flash(View);
                if (tcp != null)
                {
                    Flash(tcp);
                    Flash(nameof(MessageFramer));
                }
                else Flash(udp);
                if (frozen) Log("New position again: the car jumps", LogKind.Info);
                frozen = false;
            }
            else if (!frozen && View.HasPosition && View.Age(now) > latency + 0.3)
            {
                frozen = true;
                Log(tcp != null ? "Frozen: newer positions wait for a resend" : "Frozen: several datagrams lost", LogKind.Bad);
            }
        }

        private void Draw()
        {
            double now = Now;
            PlaceCar(car, cabin, SenderCentre, OnTrack((float)now));
            ghost.position = SeenCentre + OnTrack((float)now) + Vector3.up * 0.12f;
            Vector3 shown = View.HasPosition ? new Vector3(View.Latest.X, 0f, View.Latest.Z) : OnTrack(0f);
            PlaceCar(seen, seenCabin, SeenCentre, shown);

            packets.Begin();
            queued.Begin();
            int blocked = 0;
            if (tcp != null)
            {
                foreach (SimulatedStream.Segment segment in stream.Waiting)
                {
                    if (segment.ArrivesAt > now)
                        ShowPacket(segment.Bytes, MessageFramer.HeaderSize, segment.Progress(now),
                            segment.Losses > 0 ? lostColor : packetColor);
                    else if (blocked++ < QueueShown)
                        queued.Show(new Vector3(0.9f + (blocked - 1) * 0.34f, 0.2f, -3.2f), blockedColor);
                }
            }
            else
            {
                foreach (SimulatedLink<byte[]>.Flight flight in link.InFlight)
                    ShowPacket(flight.Message, 0, flight.Progress(now), flight.Lost ? lostColor : packetColor);
            }
            packets.End();
            queued.End();
            Stage.SetLabel(queueSign, tcp == null ? "no queue" : "held back: " + blocked);

            double age = View.Age(now);
            double freeze = View.WorstFreeze(now);
            Plot("Age of the position shown (ms)", (float)(age * 1000), 1500f);
            Metric("worst freeze", (freeze * 1000).ToString("0") + " ms", freeze > 0.3);
            int lost = tcp != null ? stream.Resent : link.LostCount;
            Metric("lost / late", lost + " / " + (udp?.Late ?? 0));
        }

        private void ShowPacket(byte[] bytes, int offset, double progress, Color color)
        {
            var payload = new byte[bytes.Length - offset];
            Array.Copy(bytes, offset, payload, 0, payload.Length);
            PositionUpdate update = PositionUpdate.Decode(payload);
            var position = new Vector3(update.X, 0.3f, update.Z);
            float t = (float)progress;
            packets.Show(Vector3.Lerp(SenderCentre + position, SeenCentre + position, t)
                + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 1.3f), color);
        }

        private static void PlaceCar(Transform body, Transform top, Vector3 centre, Vector3 position)
        {
            // Tangent of the oval at this point
            var forward = new Vector3(-position.z * RadiusX / RadiusZ, 0f, position.x * RadiusZ / RadiusX);
            Quaternion rotation = Quaternion.LookRotation(forward);
            body.SetPositionAndRotation(centre + position + Vector3.up * 0.25f, rotation);
            top.SetPositionAndRotation(centre + position + Vector3.up * 0.5f - forward.normalized * 0.08f, rotation);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(12f, 0.2f, 7.6f), groundColor);
            BuildTrack(SenderCentre, "your computer");
            BuildTrack(SeenCentre, "other player");
            car = Stage.Add(PrimitiveType.Cube, SenderCentre, new Vector3(0.45f, 0.28f, 0.85f), realColor, "real car");
            cabin = Stage.Add(PrimitiveType.Cube, SenderCentre, new Vector3(0.38f, 0.22f, 0.36f), glassColor);
            ghost = Stage.Add(PrimitiveType.Sphere, SeenCentre, new Vector3(0.45f, 0.2f, 0.45f), ghostColor);
            seen = Stage.Add(PrimitiveType.Cube, SeenCentre, new Vector3(0.45f, 0.28f, 0.85f), seenColor, "car seen");
            seenCabin = Stage.Add(PrimitiveType.Cube, SeenCentre, new Vector3(0.38f, 0.22f, 0.36f), glassColor);
            queueSign = Stage.Add(PrimitiveType.Cube, new Vector3(0.2f, 0.05f, -3.2f), new Vector3(0.3f, 0.3f, 0.3f), darkColor);
            packets = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.24f);
            queued = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.28f);
        }

        private void BuildTrack(Vector3 centre, string name)
        {
            const int Pieces = 36;
            for (int i = 0; i < Pieces; i++)
            {
                float a = i * Mathf.PI * 2f / Pieces, b = (i + 1) * Mathf.PI * 2f / Pieces;
                Vector3 from = centre + new Vector3(Mathf.Cos(a) * RadiusX, -0.07f, Mathf.Sin(a) * RadiusZ);
                Vector3 to = centre + new Vector3(Mathf.Cos(b) * RadiusX, -0.07f, Mathf.Sin(b) * RadiusZ);
                Stage.Line(from, to, roadColor, 0.1f).localScale = new Vector3(0.75f, 0.06f, Vector3.Distance(from, to) + 0.15f);
                if (i % 2 == 0) Stage.Line(Vector3.Lerp(from, to, 0.25f) + Vector3.up * 0.04f,
                    Vector3.Lerp(from, to, 0.75f) + Vector3.up * 0.04f, markColor, 0.04f);
            }
            Stage.Add(PrimitiveType.Cube, centre + new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.1f, 0.4f), darkColor);
            Stage.Add(PrimitiveType.Cube, centre + new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 0.9f, 0.12f), darkColor, name);
            Stage.Add(PrimitiveType.Cube, centre + new Vector3(0f, 0.55f, -0.07f), new Vector3(1.2f, 0.7f, 0.02f), roadColor);
        }
    }
}
