using UnityEngine;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>Sixty computers around a server that restarts.</summary>
    public sealed partial class ExponentialBackoffDemo : DemoBase
    {
        private const float InnerCount = 24, FirstRestartAt = 1f;

        private static readonly Color groundColor = DemoUI.Hex(0x2E3440);
        private static readonly Color yardColor = DemoUI.Hex(0x3D3A52);
        private static readonly Color deskColor = DemoUI.Hex(0x4A4638);
        private static readonly Color metalColor = DemoUI.Hex(0x8A93A8);
        private static readonly Color darkColor = DemoUI.Hex(0x1A1F2B);
        private static readonly Color onlineColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color waitingColor = DemoUI.Hex(0x57607A);
        private static readonly Color tryColor = DemoUI.Hex(0xE8D35C);
        private static readonly Color refusedColor = DemoUI.Hex(0xE0533D);
        private static readonly Vector3 door = new Vector3(0f, 0.7f, 0f);

        private readonly Transform[] screens = new Transform[ReconnectStorm.ClientCount];
        private readonly Transform[] lamps = new Transform[3];
        private ReconnectStorm storm;
        private PacketView packets;
        private Transform rack, sign;
        private float downtime = 4f, pending;
        private bool jitter = true, restarted, wasDown, recovered, overloaded;

        protected override void Build(DemoMode mode)
        {
            storm = new ReconnectStorm(mode == DemoMode.With, jitter);
            pending = 0f;
            restarted = wasDown = recovered = overloaded = false;
            BuildScene();
            packets = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.22f);
            ShowAll();
            Stage.Frame(new Vector3(0f, 0.2f, -0.1f), 9.6f, 45f);
        }

        protected override void Tick(float dt)
        {
            pending += dt;
            while (pending >= (float)ReconnectStorm.Step)
            {
                pending -= (float)ReconnectStorm.Step;
                Advance();
            }
            ShowAll();
            Plot("tries per second", storm.TriesPerSecond, ReconnectStorm.ClientCount);
        }

        protected override void DrawControls()
        {
            Button("Restart the server", Restart);
            Slider("Downtime (s)", downtime, 1f, 10f, value => downtime = Mathf.Round(value));
            if (Mode == DemoMode.With)
                Toggle("Jitter", jitter, value =>
                {
                    jitter = value;
                    Rebuild();
                });
        }

        protected override void Showcase()
        {
            Restart();
            // So that the screenshot, 3 s later, is after the server is up again
            for (int i = 0; i < 120; i++) Advance();
        }

        private void Restart()
        {
            restarted = true;
            recovered = false;
            storm.Restart(downtime);
            Log("Server restarts: " + ReconnectStorm.ClientCount + " clients dropped", LogKind.Bad);
            Stage.Punch(rack);
        }

        private void Advance()
        {
            // The first restart needs no click, so the scene tells its story alone
            if (!restarted && storm.Now >= FirstRestartAt) Restart();
            int tries = storm.Tries, refused = storm.Refused, connected = storm.Connected;
            storm.Advance();

            if (storm.Tries > tries)
            {
                Flash(nameof(ReconnectClient));
                Flash(Mode == DemoMode.With ? nameof(ReconnectBackoff) : nameof(NaiveReconnect));
            }
            if (storm.Refused > refused || storm.Connected > connected)
            {
                Flash(storm.Server);
                Flash(storm);
                Stage.Punch(rack);
                bool now = !storm.Down && storm.LastWindowAccepted < RestartingServer.Capacity
                    && storm.LastWindowTries > RestartingServer.Capacity;
                if (now && !overloaded)
                    Log(storm.LastWindowTries + " tries at once: only " + storm.LastWindowAccepted + " accepted", LogKind.Bad);
                overloaded = now;
            }
            if (wasDown && !storm.Down) Log("Server is up again");
            wasDown = storm.Down;
            if (!recovered && storm.RecoveredAfter != null)
            {
                recovered = true;
                Log("Everybody is back after " + storm.RecoveredAfter.Value.ToString("0.0") + " s", LogKind.Good);
            }
        }

        private static Vector3 Place(int client)
        {
            bool inner = client < InnerCount;
            float share = inner ? client / InnerCount : (client - InnerCount + 0.5f) / (ReconnectStorm.ClientCount - InnerCount);
            float angle = share * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(angle) * (inner ? 4.3f : 6f), 0f, Mathf.Cos(angle) * (inner ? 2.9f : 4.2f));
        }

        private void ShowAll()
        {
            packets.Begin();
            for (int i = 0; i < screens.Length; i++)
            {
                ReconnectClient client = storm.Clients[i];
                bool refused = client.State == ClientState.Answered && !client.Accepted;
                Stage.Tint(screens[i], client.State == ClientState.Connected ? onlineColor
                    : refused ? refusedColor : client.State == ClientState.Waiting ? waitingColor : tryColor);

                if (client.State != ClientState.Trying && client.State != ClientState.Answered) continue;
                float t = Mathf.InverseLerp((float)client.Since, (float)client.Until, (float)storm.Now);
                Vector3 home = Place(i) + Vector3.up * 0.6f;
                bool going = client.State == ClientState.Trying;
                Vector3 position = going ? Vector3.Lerp(home, door, t) : Vector3.Lerp(door, home, t);
                // A refused try bounces back in an arc
                if (refused) position += Vector3.up * Mathf.Sin(t * Mathf.PI);
                packets.Show(position, going ? tryColor : refused ? refusedColor : onlineColor);
            }
            packets.End();
            ShowServer();

            Metric("tries since restart", storm.Tries.ToString(), storm.Tries > ReconnectStorm.ClientCount * 6);
            Metric("refused", storm.Refused.ToString(), storm.Refused > ReconnectStorm.ClientCount * 5);
            Metric("clients back", storm.Connected + " / " + ReconnectStorm.ClientCount);
            string time = storm.RecoveredAfter != null ? storm.RecoveredAfter.Value.ToString("0.0") + " s"
                : !restarted ? "-" : storm.Down ? "server down" : (storm.Now - storm.Server.UpAt).ToString("0") + " s...";
            Metric("all back (after server up)", time, restarted && !storm.Down && storm.Now - storm.Server.UpAt > 30);
        }

        private void ShowServer()
        {
            bool down = storm.Down;
            Color color = down ? refusedColor : overloaded ? tryColor : onlineColor;
            foreach (Transform lamp in lamps) Stage.Tint(lamp, color);
            Stage.Tint(rack, down ? darkColor : waitingColor);
            Stage.SetLabel(sign, down ? "server down" : overloaded ? "server overloaded" : "server: 10 a second");
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(13.6f, 0.2f, 9.8f), groundColor);
            Stage.Add(PrimitiveType.Cylinder, new Vector3(0f, -0.15f, 0f), new Vector3(3.2f, 0.03f, 2.4f), yardColor);

            rack = Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.6f, 0.2f), new Vector3(1.3f, 1.4f, 0.9f), waitingColor);
            sign = Stage.Add(PrimitiveType.Cube, new Vector3(0f, 1.4f, 0.2f), new Vector3(0.9f, 0.12f, 0.4f), metalColor);
            for (int i = 0; i < lamps.Length; i++)
            {
                float y = 0.2f + i * 0.4f;
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, y, -0.27f), new Vector3(1.1f, 0.28f, 0.05f), darkColor);
                lamps[i] = Stage.Add(PrimitiveType.Sphere, new Vector3(-0.4f, y, -0.32f), Vector3.one * 0.14f, onlineColor);
            }

            for (int i = 0; i < screens.Length; i++)
            {
                Vector3 place = Place(i);
                Stage.Add(PrimitiveType.Cube, place, new Vector3(0.45f, 0.18f, 0.42f), deskColor);
                screens[i] = Stage.Add(PrimitiveType.Cube, place + new Vector3(0f, 0.34f, 0.08f), new Vector3(0.4f, 0.32f, 0.07f), onlineColor);
            }
        }
    }
}
