using System;
using UnityEngine;

namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Your own player, moved through a slow network with and without prediction.</summary>
    public sealed partial class ClientPredictionDemo : DemoBase
    {
        private const int TrailDots = 16, ManualSteps = 12;
        private const double CorrectionShown = 1.5, PushDistance = 1.3;

        private static readonly Color groundColor = DemoUI.Hex(0x2E3340);
        private static readonly Color floorColor = DemoUI.Hex(0x424A5E);
        private static readonly Color tileColor = DemoUI.Hex(0x4A536A);
        private static readonly Color darkColor = DemoUI.Hex(0x1C1F2B);
        private static readonly Color keyColor = DemoUI.Hex(0x6B7280);
        private static readonly Color heldColor = DemoUI.Hex(0xF2C14E);
        private static readonly Color playerColor = DemoUI.Hex(0x5CC27A);
        private static readonly Color ghostColor = DemoUI.Hex(0xAFC3D6);
        private static readonly Color inputColor = DemoUI.Hex(0xF2C14E);
        private static readonly Color stateColor = DemoUI.Hex(0x7FD6E8);
        private static readonly Color errorColor = DemoUI.Hex(0xE0533D);

        // The autopilot: seconds and keys, repeated
        private static readonly (double Seconds, float X, float Z)[] script =
        {
            (1.2, 1f, 0f), (0.8, 0f, 0f), (0.8, 0f, 1f), (0.8, 0f, 0f),
            (1.2, -1f, 0f), (0.8, 0f, 0f), (0.8, 0f, -1f), (0.8, 0f, 0f)
        };
        private const double ScriptSeconds = 7.2;

        private static readonly Vector3 clientEnd = new Vector3(-5.3f, 0.5f, 3.7f);
        private static readonly Vector3 serverEnd = new Vector3(5.3f, 0.5f, 3.7f);

        private readonly Transform[] player = new Transform[2];
        private readonly Transform[] ghost = new Transform[2];
        private readonly Transform[] trail = new Transform[TrailDots];
        private readonly Transform[] keys = new Transform[4];
        private SimulatedLink<InputMessage> up;
        private SimulatedLink<StateMessage> down;
        private AuthorityServer server;
        private NaiveClient naive;
        private PredictedClient predicted;
        private ReactionTimer reaction;
        private PacketView packets;
        private Transform correctionLine, ghostTag;
        private MoveInput manual, held;
        private double now, pilotTime, correctedAt;
        private float accumulator, latency = 100f, correction;
        private int manualSteps;
        private bool autopilot = true;

        protected override void Build(DemoMode mode)
        {
            var start = new PlayerState(-1.8f, -1.2f);
            up = new SimulatedLink<InputMessage>(latency / 1000.0, new System.Random(14));
            down = new SimulatedLink<StateMessage>(latency / 1000.0, new System.Random(15));
            server = new AuthorityServer(start);
            naive = mode == DemoMode.With ? null : new NaiveClient(start);
            predicted = mode == DemoMode.With ? new PredictedClient(start) : null;
            reaction = new ReactionTimer();
            now = 0;
            pilotTime = 0;
            manual = held = default;
            manualSteps = 0;
            accumulator = 0f;
            correction = 0f;
            correctedAt = -10;

            BuildScene();
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.22f);
            Stage.Frame(new Vector3(0f, 0.2f, 0.2f), 9.4f, 42f);
            ShowMetrics();
        }

        protected override void Tick(float dt)
        {
            accumulator += Mathf.Min(dt, 0.1f);
            while (accumulator >= Movement.StepSeconds)
            {
                accumulator -= (float)Movement.StepSeconds;
                Step();
            }
            Show();
        }

        protected override void DrawControls()
        {
            Slider("Latency, one way (ms)", latency, 50f, 250f, value => latency = Mathf.Round(value / 10f) * 10f);
            Button("Push from the server", Push);
            Toggle("Autopilot", autopilot, value => autopilot = value);
            Button("Left", () => Burst(-1f, 0f));
            Button("Right", () => Burst(1f, 0f));
            Button("Up", () => Burst(0f, 1f));
            Button("Down", () => Burst(0f, -1f));
        }

        protected override void Showcase()
        {
            // A key goes down just before 3 s, so that the wait can be seen
            pilotTime = ScriptSeconds - 2.9;
            autopilot = true;
            Stage.After(2.55f, Push);
        }

        private PlayerState Drawn => predicted != null ? predicted.State : naive.State;

        private void Burst(float x, float z)
        {
            manual = new MoveInput(x, z);
            manualSteps = ManualSteps;
        }

        private void Push()
        {
            // Towards the middle, so that the player stays on the floor
            PlayerState state = server.State;
            double length = Math.Sqrt(state.X * state.X + state.Z * state.Z);
            double x = length > 0.1 ? -state.X / length : 1, z = length > 0.1 ? -state.Z / length : 0;
            server.Push((float)(x * PushDistance), (float)(z * PushDistance));
            Flash(server);
            Stage.Punch(ghost[1]);
            Log("The server pushes the player", LogKind.Bad);
        }

        private MoveInput Keys()
        {
            if (manualSteps > 0)
            {
                manualSteps--;
                return manual;
            }
            if (!autopilot) return default;
            pilotTime += Movement.StepSeconds;
            double time = pilotTime % ScriptSeconds;
            foreach ((double Seconds, float X, float Z) part in script)
            {
                if (time < part.Seconds) return new MoveInput(part.X, part.Z);
                time -= part.Seconds;
            }
            return default;
        }

        private void Step()
        {
            now += Movement.StepSeconds;
            up.Latency = down.Latency = latency / 1000.0;
            PlayerState before = Drawn;
            held = Keys();
            if (!held.Idle)
            {
                up.Send(predicted != null ? predicted.Press(held) : naive.Press(held), now);
                if (predicted != null)
                {
                    Flash(predicted);
                    Flash(nameof(PendingInputs<MoveInput>));
                    Flash(nameof(Movement));
                }
            }

            foreach (InputMessage message in up.Receive(now))
            {
                server.Receive(message);
                Flash(up);
                Flash(server);
                Flash(nameof(Movement));
            }
            down.Send(server.Message, now);

            foreach (StateMessage message in down.Receive(now))
            {
                if (naive != null)
                {
                    naive.Receive(message);
                    if (!held.Idle) Flash(naive);
                    continue;
                }
                float error = predicted.Receive(message);
                if (error <= 0f) continue;
                correction = error;
                correctedAt = now;
                Stage.Stretch(correctionLine, Ground(before, 0.1f), Ground(predicted.State, 0.1f), 0.12f);
                Log("Corrected by " + error.ToString("0.00") + " m", LogKind.Bad);
                Flash(predicted);
            }
            reaction.Step(!held.Idle, Drawn.DistanceTo(before) > 0f, now);
        }

        private void Show()
        {
            Place(ghost, server.State);
            // The label sits in front of the feet, so that it never covers the other one
            ghostTag.position = Ground(server.State, 0.02f) + Vector3.back * 0.45f;
            Place(player, Drawn);
            correctionLine.gameObject.SetActive(now - correctedAt < CorrectionShown);

            // The pending inputs replayed from the confirmed position, one dot every other input
            int count = 0, index = 0;
            if (predicted != null)
            {
                PlayerState state = predicted.Confirmed;
                foreach (MoveInput input in predicted.Pending)
                {
                    state = Movement.Apply(state, input);
                    if (index++ % 2 != 0 || count == TrailDots) continue;
                    trail[count].position = Ground(state, 0.12f);
                    trail[count++].gameObject.SetActive(true);
                }
            }
            for (; count < TrailDots; count++) trail[count].gameObject.SetActive(false);

            Stage.Tint(keys[0], held.X < 0f ? heldColor : keyColor);
            Stage.Tint(keys[1], held.Z < 0f ? heldColor : keyColor);
            Stage.Tint(keys[2], held.X > 0f ? heldColor : keyColor);
            Stage.Tint(keys[3], held.Z > 0f ? heldColor : keyColor);

            packets.Begin();
            foreach (SimulatedLink<InputMessage>.Flight flight in up.InFlight)
                packets.Show(Vector3.Lerp(clientEnd, serverEnd, (float)flight.Progress(now)), inputColor);
            foreach (SimulatedLink<StateMessage>.Flight flight in down.InFlight)
                packets.Show(Vector3.Lerp(serverEnd, clientEnd, (float)flight.Progress(now)) + Vector3.forward * 0.7f, stateColor);
            packets.End();

            Plot("key held, nothing moves (ms)", (float)(reaction.WaitingFor(now) * 1000), 600f);
            Plot("correction (m)", now - correctedAt < 0.3 ? correction : 0f, 2f);
            ShowMetrics();
        }

        private void ShowMetrics()
        {
            bool slow = reaction.Last > 0.05;
            Metric("key to movement", reaction.Last < 0 ? "-" : (reaction.Last * 1000).ToString("0") + " ms", slow);
            Metric("corrections", predicted != null ? predicted.Corrections.ToString() : "-");
            Metric("biggest correction", predicted != null ? predicted.BiggestCorrection.ToString("0.00") + " m" : "-");
            Metric("inputs pending", predicted != null ? predicted.PendingCount.ToString() : "-");
        }

        private static Vector3 Ground(PlayerState state, float height) => new Vector3(state.X, height, state.Z);

        private static void Place(Transform[] figure, PlayerState state)
        {
            figure[0].position = Ground(state, 0.5f);
            figure[1].position = Ground(state, 1.2f);
        }

        private void Figure(Transform[] figure, Color color, float width, string label)
        {
            figure[0] = Stage.Add(PrimitiveType.Capsule, Vector3.zero, new Vector3(width, 0.45f, width), color);
            figure[1] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * width * 0.85f, color, label);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.3f, 0.2f), new Vector3(12.4f, 0.2f, 9f), groundColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.15f, 0f), new Vector3(9.4f, 0.1f, 5.4f), floorColor);
            for (int x = -4; x <= 4; x++)
            for (int z = -2; z <= 2; z++)
                if ((x + z & 1) == 0)
                    Stage.Add(PrimitiveType.Cube, new Vector3(x, -0.095f, z), new Vector3(0.96f, 0.01f, 0.96f), tileColor);

            Stage.Line(new Vector3(-4.8f, -0.15f, 3.7f), new Vector3(4.8f, -0.15f, 3.7f), darkColor, 0.08f);
            Stage.Line(new Vector3(-4.8f, -0.15f, 4.4f), new Vector3(4.8f, -0.15f, 4.4f), darkColor, 0.08f);
            Stage.Add(PrimitiveType.Cube, new Vector3(-5.4f, 0.65f, 4.1f), new Vector3(1.2f, 0.9f, 0.12f), darkColor, "your PC");
            Stage.Add(PrimitiveType.Cube, new Vector3(-5.4f, 0.65f, 4.02f), new Vector3(1f, 0.7f, 0.05f), stateColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(-5.4f, 0f, 4.1f), new Vector3(0.2f, 0.45f, 0.2f), keyColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(5.4f, 0.55f, 4.05f), new Vector3(0.9f, 1.5f, 0.8f), darkColor, "server");
            for (int i = 0; i < 4; i++)
                Stage.Add(PrimitiveType.Cube, new Vector3(5.4f, 0.15f + 0.3f * i, 3.63f), new Vector3(0.65f, 0.08f, 0.05f), playerColor);

            // Arrow keys: left, down, right, up
            var positions = new[] { new Vector3(-5.6f, 0f, -3.6f), new Vector3(-4.95f, 0f, -3.6f),
                new Vector3(-4.3f, 0f, -3.6f), new Vector3(-4.95f, 0f, -2.95f) };
            for (int i = 0; i < 4; i++)
                keys[i] = Stage.Add(PrimitiveType.Cube, positions[i], new Vector3(0.55f, 0.3f, 0.55f), keyColor, i == 3 ? "keys" : "");

            for (int i = 0; i < TrailDots; i++)
            {
                trail[i] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.16f, inputColor);
                trail[i].gameObject.SetActive(false);
            }
            correctionLine = Stage.Line(Vector3.zero, Vector3.right, errorColor, 0.12f);
            correctionLine.gameObject.SetActive(false);
            Figure(ghost, ghostColor, 0.35f, "");
            ghostTag = Stage.Add(PrimitiveType.Cylinder, Ground(server.State, 0.02f) + Vector3.back * 0.45f,
                new Vector3(0.12f, 0.01f, 0.12f), ghostColor, "on server");
            Figure(player, playerColor, 0.65f, "you");
            Place(ghost, server.State);
            Place(player, Drawn);
        }
    }
}
