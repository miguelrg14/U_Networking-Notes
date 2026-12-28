using System;
using UnityEngine;

namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>A skater on the server, seen through a network with jitter and loss.</summary>
    public sealed partial class SnapshotInterpolationDemo : DemoBase
    {
        private const double StepSeconds = 1.0 / 60, Latency = 0.06, Loss = 0.05;
        private const int TrailDots = 24, TrailEvery = 3, Marks = 16;

        private static readonly Color groundColor = DemoUI.Hex(0x2C3442);
        private static readonly Color iceColor = DemoUI.Hex(0x45607A);
        private static readonly Color boardColor = DemoUI.Hex(0x8E9BB3);
        private static readonly Color darkColor = DemoUI.Hex(0x1C1F2B);
        private static readonly Color lineColor = DemoUI.Hex(0x5E7C99);
        private static readonly Color ghostColor = DemoUI.Hex(0xAFC3D6);
        private static readonly Color skaterColor = DemoUI.Hex(0xF08A3C);
        private static readonly Color trailColor = DemoUI.Hex(0xFFD08A);
        private static readonly Color packetColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color lostColor = DemoUI.Hex(0xE0533D);
        private static readonly Color screenColor = DemoUI.Hex(0x7FD6E8);

        private static readonly Vector3 serverEnd = new Vector3(-5.4f, 0.9f, 3.5f);
        private static readonly Vector3 clientEnd = new Vector3(5.4f, 0.9f, 3.5f);

        private readonly Transform[] trail = new Transform[TrailDots];
        private readonly Transform[] marks = new Transform[Marks];
        private readonly Transform[] ghost = new Transform[2];
        private readonly Transform[] skater = new Transform[2];
        private Transform ghostTag;
        private SimulatedLink<SnapshotMessage> link;
        private NaiveView naive;
        private InterpolatedView view;
        private MotionMeter meter;
        private PacketView packets;
        private double now, nextSend, starved;
        private float accumulator, rate = 10f, jitter = 120f, delay = 250f;
        private int steps, marked, trailed;

        protected override void Build(DemoMode mode)
        {
            link = new SimulatedLink<SnapshotMessage>(Latency, new System.Random(13)) { Loss = Loss };
            naive = mode == DemoMode.With ? null : new NaiveView();
            view = mode == DemoMode.With ? new InterpolatedView() : null;
            meter = new MotionMeter(StepSeconds);
            now = 0;
            nextSend = 0;
            starved = 0;
            accumulator = 0f;
            steps = 0;
            marked = 0;
            trailed = 0;

            BuildScene();
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.28f);
            Stage.Frame(new Vector3(0f, 0.2f, 0.3f), 9.2f, 42f);
            ShowMetrics();
        }

        protected override void Tick(float dt)
        {
            // A long frame is cut, so that a pause does not turn into a burst of steps
            accumulator += Mathf.Min(dt, 0.1f);
            while (accumulator >= StepSeconds)
            {
                accumulator -= (float)StepSeconds;
                Step();
            }
            Show();
        }

        protected override void DrawControls()
        {
            Slider("Snapshots per second", rate, 5f, 30f, value => rate = Mathf.Round(value));
            Slider("Jitter (ms)", jitter, 0f, 200f, value => jitter = Mathf.Round(value / 10f) * 10f);
            if (Mode == DemoMode.With)
                Slider("Delay (ms)", delay, 0f, 500f, value => delay = Mathf.Round(value / 10f) * 10f);
        }

        private void Step()
        {
            now += StepSeconds;
            link.Jitter = jitter / 1000.0;
            if (now >= nextSend)
            {
                nextSend += 1.0 / rate;
                SnapshotMessage message = SkaterPath.At(now);
                bool lost = link.Send(message, now).Lost;
                Transform mark = marks[marked++ % Marks];
                mark.gameObject.SetActive(true);
                mark.position = new Vector3(message.X, 0.04f, message.Z);
                Stage.Tint(mark, lost ? lostColor : packetColor);
                Flash(nameof(SkaterPath));
                Flash(nameof(SnapshotMessage));
            }

            foreach (SnapshotMessage message in link.Receive(now))
            {
                Flash(link);
                if (naive != null)
                {
                    naive.Receive(message);
                    Flash(naive);
                }
                else view.Receive(message);
            }

            if (view != null)
            {
                view.Update(now - Latency - delay / 1000.0);
                if (!view.HasPosition) return;
                Flash(view);
                Flash(nameof(SnapshotBuffer));
                if (view.Starved) starved += StepSeconds;
                meter.Add(view.X, view.Z, view.ShownTime);
            }
            else if (naive.HasPosition) meter.Add(naive.X, naive.Z, naive.ShownTime);
            else return;

            if (++steps % TrailEvery != 0) return;
            Transform dot = trail[trailed++ % TrailDots];
            dot.gameObject.SetActive(true);
            dot.position = new Vector3(Drawn.x, 0.1f, Drawn.z);
        }

        private Vector3 Drawn => view != null ? new Vector3(view.X, 0f, view.Z) : new Vector3(naive.X, 0f, naive.Z);

        private void Show()
        {
            SnapshotMessage truth = SkaterPath.At(now);
            Place(ghost, new Vector3(truth.X, 0f, truth.Z));
            // The label sits in front of the feet, so that it never covers the other one
            ghostTag.position = new Vector3(truth.X, 0.02f, truth.Z - 0.45f);
            if (view != null ? view.HasPosition : naive.HasPosition) Place(skater, Drawn);

            packets.Begin();
            foreach (SimulatedLink<SnapshotMessage>.Flight flight in link.InFlight)
            {
                float progress = (float)flight.Progress(now);
                Vector3 position = Vector3.Lerp(serverEnd, clientEnd, progress);
                position.y += Mathf.Sin(progress * Mathf.PI) * 0.5f;
                packets.Show(position, flight.Lost ? lostColor : packetColor, flight.Lost ? "lost" : "");
            }
            packets.End();

            Plot("speed on screen (m/s)", meter.Speed, 15f);
            ShowMetrics();
        }

        private void ShowMetrics()
        {
            Metric("biggest jump", meter.BiggestJump.ToString("0.00") + " m", meter.BiggestJump > 0.2f);
            Metric("delay added", (view != null ? delay : 0f) + " ms");
            Metric("steps backwards", meter.StepsBack.ToString(), meter.StepsBack > 0);
            Metric("time waiting for data", view != null ? starved.ToString("0.0") + " s" : "-", starved > 0.5);
        }

        private static void Place(Transform[] figure, Vector3 ground)
        {
            figure[0].position = ground + Vector3.up * 0.45f;
            figure[1].position = ground + Vector3.up * 1.1f;
        }

        private void Figure(Transform[] figure, Color color, float width, string label)
        {
            figure[0] = Stage.Add(PrimitiveType.Capsule, Vector3.zero, new Vector3(width, 0.4f, width), color);
            figure[1] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * width * 0.85f, color, label);
            Place(figure, Vector3.zero);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.3f, 0.4f), new Vector3(12.4f, 0.2f, 8.2f), groundColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.15f, 0f), new Vector3(9.2f, 0.1f, 5.4f), iceColor);
            for (int side = -1; side <= 1; side += 2)
            {
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.05f, side * 2.75f), new Vector3(9.3f, 0.3f, 0.12f), boardColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(side * 4.65f, 0.05f, 0f), new Vector3(0.12f, 0.3f, 5.6f), boardColor);
            }
            // The path, as a guide for the eye
            const int parts = 48;
            double period = 2 * Math.PI / 0.7;
            for (int i = 0; i < parts; i++)
            {
                SnapshotMessage a = SkaterPath.At(period * i / parts), b = SkaterPath.At(period * (i + 1) / parts);
                Stage.Line(new Vector3(a.X, -0.09f, a.Z), new Vector3(b.X, -0.09f, b.Z), lineColor, 0.03f);
            }

            Stage.Add(PrimitiveType.Cube, new Vector3(-5.4f, 0.55f, 3.5f), new Vector3(0.9f, 1.5f, 0.8f), darkColor, "server");
            for (int i = 0; i < 4; i++)
                Stage.Add(PrimitiveType.Cube, new Vector3(-5.4f, 0.15f + 0.3f * i, 3.08f), new Vector3(0.65f, 0.08f, 0.05f), packetColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(5.4f, 0.75f, 3.6f), new Vector3(1.3f, 0.9f, 0.12f), darkColor, "your game");
            Stage.Add(PrimitiveType.Cube, new Vector3(5.4f, 0.75f, 3.52f), new Vector3(1.1f, 0.7f, 0.05f), screenColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(5.4f, 0.05f, 3.6f), new Vector3(0.2f, 0.5f, 0.2f), boardColor);
            Stage.Line(new Vector3(-5f, -0.15f, 3.5f), new Vector3(4.8f, -0.15f, 3.5f), darkColor, 0.1f);

            for (int i = 0; i < Marks; i++)
            {
                marks[i] = Stage.Add(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.26f, 0.02f, 0.26f), packetColor);
                marks[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < TrailDots; i++)
            {
                trail[i] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.15f, trailColor);
                trail[i].gameObject.SetActive(false);
            }
            Figure(ghost, ghostColor, 0.3f, "");
            ghostTag = Stage.Add(PrimitiveType.Cylinder, new Vector3(0f, 0.02f, -0.45f), new Vector3(0.12f, 0.01f, 0.12f), ghostColor, "on server");
            Figure(skater, skaterColor, 0.55f, "you see");
        }
    }
}
