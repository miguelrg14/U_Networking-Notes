using UnityEngine;

namespace NetworkingNotes.D05_AsyncIO
{
    /// <summary>Four server threads drawn as workers at counters; requests are tickets.</summary>
    public sealed partial class AsyncIODemo : DemoBase
    {
        private const int ThreadCount = 4, StepsPerSecond = 60, Seed = 5;
        private const float StepSeconds = 1f / StepsPerSecond;
        private const float CounterZ = -0.6f, DatabaseZ = 2.9f;
        private const int DoorTickets = 40;

        private static readonly int[] counts = { 8, 16, 32 };
        private static readonly string[] countNames = { "8", "16", "32" };
        private static readonly Color floorColor = DemoUI.Hex(0x232A34);
        private static readonly Color matColor = DemoUI.Hex(0x2D3644);
        private static readonly Color woodColor = DemoUI.Hex(0x8A6A48);
        private static readonly Color databaseColor = DemoUI.Hex(0x5468A8);
        private static readonly Color freeColor = DemoUI.Hex(0x6B7280);
        private static readonly Color workColor = DemoUI.Hex(0x5CC27A);
        private static readonly Color blockedColor = DemoUI.Hex(0xE0533D);
        private static readonly Color newColor = DemoUI.Hex(0xF5E663);
        private static readonly Color waitColor = DemoUI.Hex(0x7FB8E8);
        private static readonly Color skinColor = DemoUI.Hex(0xE8C8A0);

        private readonly Transform[] bodies = new Transform[ThreadCount];
        private readonly Transform[] wires = new Transform[ThreadCount];
        private Server server;
        private ClientLoad load;
        private PacketView tickets;
        private Transform door, database;
        private float wait = 1.5f, pending;
        private int choice = 1, steps, nextLog;

        protected override void Build(DemoMode mode)
        {
            server = mode == DemoMode.With ? new AsyncServer(ThreadCount) : (Server)new NaiveThreadPoolServer(ThreadCount);
            server.WaitSeconds = wait;
            load = new ClientLoad(counts[choice], Seed);
            pending = 0f;
            steps = 0;
            nextLog = StepsPerSecond;

            BuildScene();
            tickets = new PacketView(Stage, PrimitiveType.Cube, new Vector3(0.42f, 0.12f, 0.3f));
            Stage.Frame(new Vector3(0f, 0.6f, 0.2f), 8.8f, 42f);
            Show();
        }

        protected override void Tick(float dt)
        {
            pending += Mathf.Min(dt, 0.25f);
            while (pending >= StepSeconds)
            {
                pending -= StepSeconds;
                Step();
            }
            Show();
        }

        protected override void DrawControls()
        {
            Choice("Clients", choice, countNames, value =>
            {
                choice = value;
                Rebuild();
            });
            Slider("Database wait (s)", wait, 0.2f, 3f, value =>
            {
                wait = value;
                server.WaitSeconds = value;
            });
        }

        protected override void Showcase()
        {
            choice = 2;
            wait = 2.5f;
            Rebuild();
            // The picture falls in the middle of a wait
            while (steps < 1.7f * StepsPerSecond) Step();
        }

        private void Step()
        {
            load.Send(steps * (1.0 / StepsPerSecond), server);
            server.Step(1.0 / StepsPerSecond);
            if (++steps >= nextLog) Report();
        }

        private void Report()
        {
            nextLog += 2 * StepsPerSecond;
            Flash(nameof(ClientLoad));
            Flash(server);
            Flash(nameof(Server));
            Flash(nameof(Request));
            if (server.Blocked == ThreadCount) Log("All threads blocked, " + server.Queued + " at the door", LogKind.Bad);
            else if (server.Away.Count > 0) Log(server.Away.Count + " requests wait, no thread held", LogKind.Good);
        }

        private static float Column(int thread) => -2.1f + thread * 1.9f;

        private void Show()
        {
            tickets.Begin();
            for (int i = 0; i < ThreadCount; i++)
            {
                Request request = server.Threads[i];
                bool blocked = request?.Phase == RequestPhase.Waiting;
                Stage.Tint(bodies[i], request == null ? freeColor : blocked ? blockedColor : workColor);
                Stage.SetLabel(bodies[i], request == null ? "free" : blocked ? "blocked" : "working");
                // A blocked thread stays tied to the answer it waits for
                var home = new Vector3(Column(i), 0.5f, CounterZ);
                var answer = new Vector3(Column(i), 0.5f, DatabaseZ - 0.6f);
                Stage.Stretch(wires[i], home, blocked ? answer : home, blocked ? 0.06f : 0f);
                if (request == null) continue;
                if (blocked) tickets.Show(answer, waitColor);
                else tickets.Show(new Vector3(Column(i), 0.78f, CounterZ - 0.7f),
                    request.Phase == RequestPhase.Starting ? newColor : waitColor, "#" + request.Number);
            }

            for (int i = 0; i < server.Away.Count && i < 32; i++)
                tickets.Show(new Vector3(-2.3f + i % 16 * 0.45f, 0.5f, DatabaseZ - 0.6f - i / 16 * 0.45f), waitColor);

            for (int i = 0; i < server.Queued && i < DoorTickets; i++)
                tickets.Show(new Vector3(-5.2f + i % 4 * 0.48f, 0.1f, 2f - i / 4 * 0.42f), newColor);
            tickets.End();

            Stage.SetLabel(door, "queue: " + server.Queued);
            Stage.SetLabel(database, "database: " + (server.Away.Count + server.Blocked) + " waiting");

            Metric("requests served", server.Served.ToString());
            Metric("requests at the door", server.Queued.ToString(), server.Queued > 4);
            Metric("threads blocked now", server.Blocked + " of " + ThreadCount, server.Blocked > 0);
            Metric("thread time on CPU work", (server.Work * 100).ToString("0") + " %");
            Metric("waiting with no thread", server.Away.Count.ToString());
            Plot("requests at the door", server.Queued, 40f);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0.2f), new Vector3(11.8f, 0.2f, 7.4f), floorColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(-4.48f, -0.08f, 0.1f), new Vector3(2.2f, 0.05f, 4.8f), matColor);
            door = Stage.Add(PrimitiveType.Cube, new Vector3(-4.48f, 0.15f, 2.7f), new Vector3(2.2f, 0.5f, 0.15f), woodColor);

            for (int i = 0; i < ThreadCount; i++)
            {
                float x = Column(i);
                Stage.Add(PrimitiveType.Cube, new Vector3(x, 0.3f, CounterZ - 0.7f), new Vector3(1.4f, 0.8f, 0.6f), woodColor);
                bodies[i] = Stage.Add(PrimitiveType.Capsule, new Vector3(x, 0.55f, CounterZ), new Vector3(0.6f, 0.6f, 0.6f), freeColor);
                Stage.Add(PrimitiveType.Sphere, new Vector3(x, 1.38f, CounterZ), Vector3.one * 0.44f, skinColor);
                Stage.Add(PrimitiveType.Cylinder, new Vector3(x, 1.65f, CounterZ), new Vector3(0.34f, 0.1f, 0.34f), DemoUI.Text);
                Stage.Add(PrimitiveType.Cube, new Vector3(x, -0.05f, -2.4f), new Vector3(1.2f, 0.1f, 0.5f), matColor,
                    "thread " + (i + 1));
                wires[i] = Stage.Line(new Vector3(x, 0.5f, CounterZ), new Vector3(x, 0.5f, CounterZ), blockedColor, 0f);
            }

            for (int i = 0; i < 3; i++)
            {
                Transform disk = Stage.Add(PrimitiveType.Cylinder, new Vector3(4.9f, 0.2f + i * 0.45f, DatabaseZ),
                    new Vector3(1.2f, 0.18f, 1.2f), databaseColor);
                if (i == 2) database = disk;
            }
            Stage.Add(PrimitiveType.Cube, new Vector3(1.1f, 0.05f, DatabaseZ - 0.8f), new Vector3(7.6f, 0.15f, 1.1f), matColor);
        }
    }
}
