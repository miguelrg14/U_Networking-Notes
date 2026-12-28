using System;
using UnityEngine;

namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>One server, four clients, one of them slow.</summary>
    public sealed partial class BackpressureDemo : DemoBase
    {
        private const float QueueX = -2.3f, PipeEnd = 3.3f, ClientX = 4.1f;
        private const float BoxStep = 0.1f;
        private const int TowerBoxes = 42;
        private const double TravelSeconds = 0.6;

        private static readonly Color groundColor = DemoUI.Hex(0x222836);
        private static readonly Color pipeColor = DemoUI.Hex(0x3A445C);
        private static readonly Color rackColor = DemoUI.Hex(0x4A5270);
        private static readonly Color darkColor = DemoUI.Hex(0x171A22);
        private static readonly Color lampColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color freshColor = DemoUI.Hex(0x5CC27A);
        private static readonly Color staleColor = DemoUI.Hex(0xF0B03C);
        private static readonly Color oldColor = DemoUI.Hex(0xE0533D);
        private static readonly Color slowColor = DemoUI.Hex(0xC9785A);
        private static readonly Color fastColor = DemoUI.Hex(0x6F83B5);

        private readonly Transform[] screens = new Transform[BroadcastSimulation.Clients];
        private BroadcastSimulation simulation;
        private DroppingBroadcaster dropping;
        private SimulatedLink<StateUpdate>[] pipes;
        private PacketView boxes, packets;
        private Transform counter;
        private float slowRate = 6f, pending;
        private int limit = 5, droppedSeen;
        private double nextLog;

        protected override void Build(DemoMode mode)
        {
            dropping = mode == DemoMode.With ? new DroppingBroadcaster(BroadcastSimulation.Clients, limit) : null;
            simulation = new BroadcastSimulation(dropping ?? (IBroadcaster)new NaiveBroadcaster(BroadcastSimulation.Clients))
            {
                SlowRate = slowRate
            };
            pipes = new SimulatedLink<StateUpdate>[BroadcastSimulation.Clients];
            for (int i = 0; i < pipes.Length; i++) pipes[i] = new SimulatedLink<StateUpdate>(TravelSeconds, new System.Random(4 + i));
            pending = 0f;
            droppedSeen = 0;
            nextLog = 1;

            BuildScene();
            boxes = new PacketView(Stage, PrimitiveType.Cube, new Vector3(0.75f, 0.075f, 0.6f));
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.24f);
            Stage.Frame(new Vector3(0f, 1.1f, 0f), 9.6f, 38f);
            Show();
        }

        protected override void Tick(float dt)
        {
            pending += Mathf.Min(dt, 0.25f);
            while (pending >= BroadcastSimulation.StepSeconds)
            {
                pending -= (float)BroadcastSimulation.StepSeconds;
                Step();
            }
            Show();
        }

        protected override void DrawControls()
        {
            Slider("Slow client (messages/s)", slowRate, 2f, 20f, value =>
            {
                slowRate = Mathf.Round(value);
                simulation.SlowRate = slowRate;
            });
            if (Mode == DemoMode.With)
                Slider("Queue limit (messages)", limit, 2f, 30f, value =>
                {
                    int next = Mathf.RoundToInt(value);
                    if (next == limit) return;
                    limit = next;
                    Rebuild();
                });
        }

        protected override void Showcase()
        {
            slowRate = 3f;
            limit = 5;
            Rebuild();
        }

        private void Step()
        {
            simulation.Step();
            foreach (Delivery delivery in simulation.Delivered)
                pipes[delivery.Client].Send(delivery.Update, simulation.Now);
            foreach (SimulatedLink<StateUpdate> pipe in pipes) pipe.Receive(simulation.Now);

            if (simulation.Now < nextLog) return;
            nextLog += 2;
            Flash(simulation);
            Flash(nameof(StateUpdate));
            if (dropping == null)
            {
                Flash(nameof(NaiveBroadcaster));
                Log(simulation.Waiting(0) + " messages wait for the slow client", LogKind.Bad);
                return;
            }
            Flash(dropping);
            Flash(nameof(SendQueue<StateUpdate>));
            if (dropping.Dropped > droppedSeen)
                Log("Queue full: " + (dropping.Dropped - droppedSeen) + " old updates dropped", LogKind.Good);
            droppedSeen = dropping.Dropped;
        }

        private static float Row(int client) => 2.4f - client * 1.7f;

        private static Color AgeColor(double age) =>
            age < 0.5 ? freshColor : Color.Lerp(staleColor, oldColor, (float)(age - 1) / 1.5f);

        private void Show()
        {
            boxes.Begin();
            packets.Begin();
            for (int client = 0; client < BroadcastSimulation.Clients; client++)
            {
                int waiting = simulation.Waiting(client);
                int shown = Math.Min(waiting, TowerBoxes);
                for (int i = 0; i < shown; i++)
                    boxes.Show(new Vector3(QueueX, 0.3f + i * BoxStep, Row(client)),
                        i % 2 == 0 ? slowColor : staleColor);

                foreach (SimulatedLink<StateUpdate>.Flight flight in pipes[client].InFlight)
                {
                    float along = (float)flight.Progress(simulation.Now);
                    packets.Show(new Vector3(Mathf.Lerp(QueueX + 0.6f, PipeEnd, along), 0.3f, Row(client)),
                        AgeColor(flight.SentAt - flight.Message.SentAt));
                }

                double age = simulation.Age(client);
                Stage.Tint(screens[client], AgeColor(age));
                Stage.SetLabel(screens[client], client == BroadcastSimulation.SlowClient
                    ? "slow: " + age.ToString("0.0") + " s old"
                    : "");
            }
            boxes.End();
            packets.End();

            int slow = simulation.Waiting(BroadcastSimulation.SlowClient);
            counter.position = new Vector3(QueueX, 0.3f + Math.Min(slow, TowerBoxes) * BoxStep, Row(0));
            Stage.SetLabel(counter, slow + " waiting");

            double seen = simulation.Age(BroadcastSimulation.SlowClient);
            float kilobytes = simulation.TotalWaiting * StateUpdate.Size / 1024f;
            Metric("messages waiting", simulation.TotalWaiting.ToString(), simulation.TotalWaiting > 40);
            Metric("slow client sees (age)", seen.ToString("0.0") + " s", seen > 2);
            Metric("queue memory", kilobytes.ToString("0") + " KB", kilobytes > 40);
            Metric("old updates dropped", dropping == null ? "0" : dropping.Dropped.ToString());
            Plot("messages waiting", simulation.TotalWaiting, 150f);
            Plot("age at slow client (s)", (float)seen, 10f);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, -0.1f), new Vector3(11.8f, 0.2f, 7.4f), groundColor);

            // The server rack, with a lamp on each shelf
            Stage.Add(PrimitiveType.Cube, new Vector3(-4.6f, 0.9f, -0.1f), new Vector3(1.3f, 2f, 5.8f), rackColor, "server");
            for (int i = 0; i < BroadcastSimulation.Clients; i++)
            {
                float z = Row(i);
                Stage.Add(PrimitiveType.Cube, new Vector3(-3.93f, 0.6f, z), new Vector3(0.05f, 0.5f, 1.1f), darkColor);
                Stage.Add(PrimitiveType.Sphere, new Vector3(-3.9f, 0.6f, z + 0.35f), Vector3.one * 0.14f, lampColor);

                // Queue tray and cable: the slow one is thinner
                float width = i == BroadcastSimulation.SlowClient ? 0.14f : 0.34f;
                Stage.Add(PrimitiveType.Cube, new Vector3(QueueX, 0.12f, z), new Vector3(0.95f, 0.12f, 0.8f), rackColor);
                Stage.Line(new Vector3(-3.9f, 0.08f, z), new Vector3(ClientX, 0.08f, z), pipeColor, width);

                Color body = i == BroadcastSimulation.SlowClient ? slowColor : fastColor;
                Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 0.05f, z), new Vector3(1f, 0.1f, 0.8f), body);
                Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 0.55f, z + 0.1f), new Vector3(1.1f, 0.8f, 0.14f), body);
                screens[i] = Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 0.55f, z), new Vector3(0.9f, 0.6f, 0.06f), freshColor);
                // A little player in front of each computer
                Stage.Add(PrimitiveType.Capsule, new Vector3(ClientX + 0.95f, 0.3f, z), Vector3.one * 0.36f, body);
                Stage.Add(PrimitiveType.Sphere, new Vector3(ClientX + 0.95f, 0.8f, z), Vector3.one * 0.3f, DemoUI.Text);
            }
            counter = Stage.Add(PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.04f, rackColor);
        }
    }
}
