using System.Collections.Generic;
using NetworkingNotes.D02_Heartbeat;
using UnityEngine;

namespace NetworkingNotes.D09_GracefulShutdown
{
    /// <summary>A shop server restarts while orders are on their way: killed, or stopped step by step.</summary>
    public sealed partial class GracefulShutdownDemo : DemoBase
    {
        private const int Clients = 6, Stuck = 5, TableColumns = 12;
        private const double StepSeconds = 0.02, Latency = 0.6, Deadline = 6, Timeout = 3;
        private const float ClientZ = -3.4f, OutboxZ = -1.5f, TableZ = 0.2f, ServerZ = 2.2f, LampZ = 3.9f, PacketY = 0.45f;

        private enum Message { Ping, Confirm, Goodbye }

        private static readonly string[] stepNames = { "1 stop", "2 tell", "3 finish", "4 flush", "5 close" };
        private static readonly Color groundColor = DemoUI.Hex(0x34302C);
        private static readonly Color floorColor = DemoUI.Hex(0x4A433B);
        private static readonly Color darkColor = DemoUI.Hex(0x1C202A);
        private static readonly Color metalColor = DemoUI.Hex(0x6B7280);
        private static readonly Color clientColor = DemoUI.Hex(0x5FB4F0);
        private static readonly Color orderColor = DemoUI.Hex(0xFFD24A);
        private static readonly Color replyColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color noticeColor = DemoUI.Hex(0xE8894A);
        private static readonly Color pingColor = DemoUI.Hex(0x8A93A8);
        private static readonly Color badColor = DemoUI.Hex(0xE0533D);

        private readonly HeartbeatMonitor[] monitors = new HeartbeatMonitor[Clients];
        private readonly bool[] online = new bool[Clients];
        private readonly double[] orderAt = new double[Clients];
        private readonly Transform[] screens = new Transform[Clients], lamps = new Transform[5], rackLamps = new Transform[12];
        private readonly List<int> sentTo = new List<int>(), warn = new List<int>();
        private System.Random random;
        private OrderDesk desk;
        private NaiveServer naive;
        private GracefulServer graceful;
        private SimulatedLink<int> orders;
        private SimulatedLink<(int Client, Message Kind)> replies;
        private PacketView packets, table, waiting;
        private Transform sign, deadlineBar;
        private double now, accumulator, pingAt, stoppedAt, foundOutAfter;
        private float work;
        private bool stuck, stopping;
        private int warned, refused, toNobody;
        private ShutdownPhase phase;

        protected override void Build(DemoMode mode)
        {
            random = new System.Random(11);
            desk = new OrderDesk(Clients);
            naive = mode == DemoMode.With ? null : new NaiveServer(desk);
            graceful = mode == DemoMode.With ? new GracefulServer(desk, Deadline) : null;
            orders = new SimulatedLink<int>(Latency, new System.Random(2));
            replies = new SimulatedLink<(int Client, Message Kind)>(Latency, new System.Random(3));
            now = accumulator = pingAt = stoppedAt = foundOutAfter = 0;
            work = 2f;
            stuck = stopping = false;
            warned = refused = toNobody = 0;
            phase = ShutdownPhase.Running;
            for (int i = 0; i < Clients; i++)
            {
                monitors[i] = new HeartbeatMonitor(1, Timeout, 0);
                online[i] = true;
                orderAt[i] = random.NextDouble();
            }

            BuildScene();
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.26f);
            table = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.34f);
            waiting = new PacketView(Stage, PrimitiveType.Cube, new Vector3(0.45f, 0.12f, 0.32f));
            Draw();
            Stage.Frame(new Vector3(0f, 0.3f, 0.1f), 9.4f, 42f);
        }

        protected override void Tick(float dt)
        {
            for (accumulator += Mathf.Min(dt, 0.25f); accumulator >= StepSeconds; accumulator -= StepSeconds) Step();
            Draw();
        }

        protected override void DrawControls()
        {
            Button("Update server", UpdateServer, !stopping);
            Toggle("Stuck client", stuck, SetStuck);
            Slider("Work per order (s)", work, 0.5f, 8f, value => work = Mathf.Round(value * 2f) * 0.5f);
        }

        protected override void Showcase()
        {
            SetStuck(true);
            Stage.After(1.8f, UpdateServer);
        }

        private void SetStuck(bool value)
        {
            stuck = value;
            desk.StuckClient = value ? Stuck : -1;
            // Its silence while stuck was its own, not the server's
            if (!value && online[Stuck]) monitors[Stuck].Heard(now);
        }

        private void UpdateServer()
        {
            if (stopping) return;
            stopping = true;
            stoppedAt = now;
            if (naive != null)
            {
                naive.Kill();
                Flash(naive);
                Flash(desk);
                Log("Process killed: " + naive.LostOrders + " paid orders lost", LogKind.Bad);
                return;
            }
            warn.Clear();
            graceful.BeginShutdown(now, warn);
            foreach (int client in warn) replies.Send((client, Message.Goodbye), now);
            Flash(graceful);
            Flash(nameof(ShutdownPhase));
            Log("Step 1: no new orders. Step 2: clients told", LogKind.Good);
        }

        private bool Running => naive != null ? naive.Running : graceful.Phase != ShutdownPhase.Closed;

        private void Step()
        {
            now += StepSeconds;
            for (int i = 0; i < Clients; i++)
            {
                if (!online[i] || now < orderAt[i]) continue;
                orderAt[i] = now + 0.8 + random.NextDouble();
                orders.Send(i, now);
            }
            foreach (int client in orders.Receive(now)) Receive(client);

            sentTo.Clear();
            if (naive != null) naive.Update(now, sentTo);
            else graceful.Update(now, sentTo);
            foreach (int client in sentTo)
            {
                replies.Send((client, Message.Confirm), now);
                Flash("SendQueue");
                Flash(desk);
            }
            if (Running && now >= pingAt)
            {
                pingAt = now + 1;
                for (int i = 0; i < Clients; i++) replies.Send((i, Message.Ping), now);
            }

            foreach ((int client, Message kind) in replies.Receive(now))
            {
                // The stuck client reads nothing, the goodbye included
                if (client == desk.StuckClient) continue;
                monitors[client].Heard(now);
                if (kind == Message.Ping) Flash(monitors[client]);
                if (kind != Message.Goodbye || !online[client]) continue;
                online[client] = false;
                warned++;
            }
            for (int i = 0; i < Clients; i++)
            {
                if (!online[i] || i == desk.StuckClient || monitors[i].Check(now) != HeartbeatAction.Close) continue;
                online[i] = false;
                foundOutAfter = now - stoppedAt;
                Flash(monitors[i]);
                if (warned == 0) Log("Client " + (i + 1) + " gave up after silence", LogKind.Bad);
            }
            if (graceful != null && graceful.Phase != phase) NextPhase();
        }

        private void Receive(int client)
        {
            bool accepted = naive != null ? naive.Accept(client, now, work) : graceful.Accept(client, now, work);
            if (accepted)
            {
                Flash(desk);
                Flash(nameof(Order));
            }
            else if (!Running) toNobody++;
            else
            {
                refused++;
                Flash(graceful);
            }
        }

        private void NextPhase()
        {
            phase = graceful.Phase;
            Flash(graceful);
            Flash(nameof(ShutdownPhase));
            if (phase == ShutdownPhase.Flushing) Log("Step 3 done: all orders saved. Step 4: flush", LogKind.Good);
            if (phase != ShutdownPhase.Closed) return;
            string after = " after " + graceful.ClosedAfter.ToString("0.0") + " s";
            if (graceful.DeadlinePassed)
                Log("Deadline: closed" + after + ", " + graceful.LostOrders + " orders lost, " +
                    graceful.UnsentReplies + " unsent", LogKind.Bad);
            else Log("Step 5: closed cleanly" + after, LogKind.Good);
        }

        private static float ClientX(int client) => (client - 2.5f) * 2f;

        private void Draw()
        {
            var server = new Vector3(0f, PacketY, ServerZ - 0.6f);
            packets.Begin();
            foreach (var flight in orders.InFlight)
                packets.Show(Vector3.Lerp(new Vector3(ClientX(flight.Message), PacketY, ClientZ), server,
                    (float)flight.Progress(now)), orderColor);
            foreach (var flight in replies.InFlight)
            {
                (int client, Message kind) = flight.Message;
                Transform item = packets.Show(Vector3.Lerp(server, new Vector3(ClientX(client), PacketY, ClientZ),
                    (float)flight.Progress(now)) + Vector3.right * 0.25f,
                    kind == Message.Confirm ? replyColor : kind == Message.Goodbye ? noticeColor : pingColor);
                item.localScale = Vector3.one * (kind == Message.Ping ? 0.12f : 0.26f);
            }
            packets.End();

            // What a killed process held in memory turns red
            bool killed = naive != null && !naive.Running;
            bool closed = graceful != null && graceful.Phase == ShutdownPhase.Closed;
            table.Begin();
            for (int i = 0; i < desk.Working.Count && i < TableColumns * 2; i++)
            {
                Order order = desk.Working[i];
                double done = (System.Math.Min(killed ? stoppedAt : now, order.DoneAt) - order.StartedAt) /
                    (order.DoneAt - order.StartedAt);
                table.Show(new Vector3((i % TableColumns - (TableColumns - 1) * 0.5f) * 0.5f,
                        0.2f + 0.3f * (float)done, TableZ + i / TableColumns * 0.5f),
                    killed || closed ? badColor : orderColor);
            }
            table.End();
            waiting.Begin();
            for (int client = 0; client < Clients; client++)
                for (int i = 0; i < desk.Unsent(client) && i < 8; i++)
                    waiting.Show(new Vector3(ClientX(client) * 0.75f, 0.05f + i * 0.16f, OutboxZ),
                        killed || closed ? badColor : replyColor);
            waiting.End();

            for (int i = 0; i < Clients; i++)
            {
                bool isStuck = i == desk.StuckClient;
                Stage.Tint(screens[i], isStuck ? badColor : online[i] ? clientColor : metalColor);
                Stage.SetLabel(screens[i], isStuck ? "stuck" : online[i] ? "client " + (i + 1) : killed ? "timeout" : "told");
            }
            for (int i = 0; i < rackLamps.Length; i++)
                Stage.Tint(rackLamps[i], Running ? replyColor : killed ? badColor : metalColor);
            Stage.SetLabel(sign, killed ? "server killed" : closed ? "server closed" : stopping ? "stopping" : "server");

            // Steps 1 and 2 are instant: they light one after the other only so that they can be seen
            int lit = graceful == null || !stopping ? 0
                : closed ? 5 : graceful.Phase == ShutdownPhase.Flushing ? 4 : Mathf.Min(3, 1 + (int)((now - stoppedAt) / 0.25));
            for (int i = 0; i < lamps.Length; i++)
                Stage.Tint(lamps[i], i >= lit ? darkColor : !closed && i == lit - 1 ? orderColor : replyColor);

            bool counting = graceful != null && stopping;
            deadlineBar.gameObject.SetActive(counting);
            if (counting)
            {
                double left = System.Math.Max(0, closed ? Deadline - graceful.ClosedAfter : graceful.TimeLeft(now));
                float width = Mathf.Max(0.05f, (float)(left / Deadline) * 5f);
                deadlineBar.localScale = new Vector3(width, 0.15f, 0.2f);
                Stage.Tint(deadlineBar, left < 2 ? badColor : noticeColor);
                Stage.SetLabel(deadlineBar, "deadline: " + left.ToString("0.0") + " s left");
            }
            else Stage.SetLabel(deadlineBar, "");

            int lost = naive?.LostOrders ?? graceful.LostOrders;
            int unsent = naive?.UnsentReplies ?? graceful.UnsentReplies;
            Metric("orders saved", desk.Saved.ToString());
            Metric("paid orders lost", lost.ToString(), lost > 0);
            Metric("replies never sent", unsent.ToString(), unsent > 0);
            Metric("sent to a dead server", toNobody.ToString(), toNobody > 0);
            Metric("told to retry later", refused.ToString());
            Metric("clients warned", warned + " / " + Clients, stopping && warned == 0);
            Metric("time to close", !stopping || Running ? "-" : (graceful?.ClosedAfter ?? 0).ToString("0.0") + " s");
            Metric("last timeout after", foundOutAfter > 0 ? foundOutAfter.ToString("0.0") + " s" : "-", foundOutAfter > 0);
            Plot("Work held in memory", killed || closed ? 0 : desk.Working.Count + desk.Unsent(), 30f);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.25f, 0.2f), new Vector3(12.6f, 0.2f, 9.4f), groundColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.11f, TableZ + 0.25f), new Vector3(6.4f, 0.1f, 1.4f), floorColor);
            for (int i = 0; i < Clients; i++)
            {
                float x = ClientX(i);
                Stage.Add(PrimitiveType.Cube, new Vector3(x, 0f, ClientZ), new Vector3(1f, 0.25f, 0.5f), darkColor);
                screens[i] = Stage.Add(PrimitiveType.Cube, new Vector3(x, 0.45f, ClientZ + 0.1f), new Vector3(0.75f, 0.55f, 0.08f), clientColor);
                Stage.Add(PrimitiveType.Sphere, new Vector3(x, 0.35f, ClientZ - 0.55f), Vector3.one * 0.36f, orderColor);
                Stage.Add(PrimitiveType.Capsule, new Vector3(x, 0f, ClientZ - 0.55f), new Vector3(0.4f, 0.22f, 0.3f), metalColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(x * 0.75f, -0.08f, OutboxZ), new Vector3(0.6f, 0.06f, 0.45f), darkColor);
            }

            for (int rack = 0; rack < 3; rack++)
            {
                var position = new Vector3((rack - 1) * 1.15f, 0.6f, ServerZ);
                Transform body = Stage.Add(PrimitiveType.Cube, position, new Vector3(1f, 1.4f, 0.7f), darkColor);
                if (rack == 1) sign = body;
                for (int i = 0; i < 4; i++)
                    rackLamps[rack * 4 + i] = Stage.Add(PrimitiveType.Cube, position + new Vector3(0f, -0.45f + i * 0.3f, -0.37f),
                        new Vector3(0.75f, 0.07f, 0.03f), replyColor);
            }
            for (int i = 0; i < lamps.Length; i++)
                lamps[i] = Stage.Add(PrimitiveType.Sphere, new Vector3((i - 2) * 2.1f, 0.3f, LampZ), Vector3.one * 0.5f,
                    darkColor, stepNames[i]);
            deadlineBar = Stage.Add(PrimitiveType.Cube, new Vector3(4.2f, 0.3f, ServerZ), Vector3.one, noticeColor);
        }
    }
}
