using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Commands travel as bytes; the server reads them with or without a length header.</summary>
    public sealed partial class MessageFramingDemo : DemoBase
    {
        private const float ClientX = -5.2f, CableStart = -4.2f, CableEnd = 1.6f, CableZ = 1.2f, ByteSize = 0.17f;
        private const int Slabs = 5, TrayWidth = 14;

        private static readonly Color[] messageColors =
        {
            DemoUI.Hex(0xF08A3C), DemoUI.Hex(0x7FD6E8), DemoUI.Hex(0xD778D0),
            DemoUI.Hex(0xE8D35C), DemoUI.Hex(0x7BD88F), DemoUI.Hex(0x8FA2FF)
        };
        private static readonly Color groundColor = DemoUI.Hex(0x2E3440);
        private static readonly Color deskColor = DemoUI.Hex(0x4A4638);
        private static readonly Color metalColor = DemoUI.Hex(0x8A93A8);
        private static readonly Color darkColor = DemoUI.Hex(0x1A1F2B);
        private static readonly Color screenColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color badColor = DemoUI.Hex(0xE0533D);
        private static readonly Color goodColor = DemoUI.Hex(0x3F9E6A);
        private static readonly Color cableColor = DemoUI.Hex(0x4A5270);
        private static readonly Color hostileColor = DemoUI.Hex(0xFF2E2E);

        private readonly Transform[] slabs = new Transform[Slabs];
        private FramingRun run;
        private PacketView bytes;
        private Transform clientScreen, rack, tray;
        private int segmentSize = 4;
        private float readEvery = 1.2f;
        private float pending;
        private int seenSent, seenResults, seenReads, seenRefused;

        protected override void Build(DemoMode mode)
        {
            run = new FramingRun(mode == DemoMode.With) { SegmentSize = segmentSize, ReadEvery = readEvery };
            pending = 0f;
            seenSent = seenResults = seenReads = seenRefused = 0;
            BuildScene();
            bytes = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * ByteSize);
            ShowAll();
            Stage.Frame(new Vector3(0f, 0.3f, -0.3f), 9.4f, 40f);
        }

        protected override void Tick(float dt)
        {
            pending += dt;
            while (pending >= (float)FramingRun.Step)
            {
                pending -= (float)FramingRun.Step;
                run.Advance();
                React();
            }
            ShowAll();
            Plot("broken messages", run.Broken, 40f);
        }

        protected override void DrawControls()
        {
            Slider("Segment size (bytes)", segmentSize, 3f, 20f, value => run.SegmentSize = segmentSize = Mathf.RoundToInt(value));
            Slider("Server reads every (s)", readEvery, 0.2f, 2f, value => run.ReadEvery = readEvery = value);
            if (Mode == DemoMode.With) Button("Send a hostile length", () => run.Client.SendHostileLength());
        }

        protected override void Showcase()
        {
            for (int i = 0; i < 140; i++)
            {
                run.Advance();
                React();
            }
        }

        private void React()
        {
            if (run.Client.Sent.Count > seenSent)
            {
                seenSent = run.Client.Sent.Count;
                Flash(run.Client);
                Stage.Punch(clientScreen);
            }
            if (run.Reads > seenReads)
            {
                seenReads = run.Reads;
                Flash(nameof(SimulatedStream));
                Flash(run.Server);
                Flash(Mode == DemoMode.With ? nameof(MessageFramer) : nameof(NaiveReader));
                Stage.Punch(tray);
            }
            for (; seenResults < run.Results.Count; seenResults++)
            {
                ReadResult result = run.Results[seenResults];
                if (!result.Good) Log("Broken command: \"" + result.Text + "\"", LogKind.Bad);
                else if (Mode == DemoMode.With) Log("Command: " + result.Text, LogKind.Good);
            }
            if (run.Refused > seenRefused)
            {
                seenRefused = run.Refused;
                Log("Length too big: refused, connection closed", LogKind.Bad);
                Stage.Punch(rack);
            }
        }

        private void ShowAll()
        {
            bytes.Begin();
            ShowStream();
            ShowTray();
            bytes.End();
            ShowResults();
            Metric("commands sent", run.Client.Sent.Count.ToString());
            Metric("read correctly", run.Good.ToString());
            Metric("broken", run.Broken.ToString(), run.Broken > 0);
        }

        /// <summary>Segments on the cable, then in the receive buffer until the server reads.</summary>
        private void ShowStream()
        {
            int at = 0, buffered = 0;
            foreach (SimulatedStream.Segment segment in run.Stream.Waiting)
            {
                float progress = (float)segment.Progress(run.Now);
                float head = Mathf.Lerp(CableStart, CableEnd, progress);
                for (int i = 0; i < segment.Bytes.Length; i++, at++)
                {
                    // In flight: a small block of four rows. Arrived: one long queue in the buffer
                    Vector3 position = progress < 1f
                        ? new Vector3(head - i / 4 * 0.2f, 0.45f + i % 4 * 0.2f, CableZ)
                        : new Vector3(2.15f + buffered % 8 * 0.2f, 0.25f + buffered / 8 * 0.2f, CableZ);
                    if (progress >= 1f) buffered++;
                    ShowByte(position, run.Unread[at]);
                }
            }
        }

        private void ShowTray()
        {
            for (int i = 0; i < run.Tray.Count && i < TrayWidth * 3; i++)
                ShowByte(new Vector3(0.95f + i % TrayWidth * 0.22f, 0.25f, -0.55f - i / TrayWidth * 0.3f), run.Tray[i]);
        }

        private void ShowByte(Vector3 position, ByteTag tag)
        {
            Color color = tag.Message < 0 ? hostileColor : messageColors[tag.Message % messageColors.Length];
            // Header bytes are pale and flat
            Transform cube = bytes.Show(position, tag.Header && tag.Message >= 0 ? Color.Lerp(color, Color.white, 0.75f) : color);
            cube.localScale = new Vector3(ByteSize, tag.Header ? ByteSize * 0.5f : ByteSize, ByteSize);
        }

        private void ShowResults()
        {
            int first = Mathf.Max(0, run.Results.Count - Slabs);
            for (int i = 0; i < Slabs; i++)
            {
                bool used = first + i < run.Results.Count;
                ReadResult result = used ? run.Results[first + i] : default;
                Stage.Tint(slabs[i], !used ? darkColor : result.Good ? goodColor : badColor);
                Stage.SetLabel(slabs[i], !used ? "" : result.Good ? result.Text : "? " + Short(result.Text));
            }
        }

        private static string Short(string text) => text.Length <= 12 ? text : text.Substring(0, 11) + "..";

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(13f, 0.2f, 8.4f), groundColor);

            // Client: desk, screen and keyboard
            Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 0.2f, CableZ), new Vector3(1.8f, 0.5f, 1.4f), deskColor);
            clientScreen = Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 1.15f, CableZ + 0.3f),
                new Vector3(1.4f, 0.95f, 0.12f), darkColor, "client");
            Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 1.15f, CableZ + 0.22f), new Vector3(1.2f, 0.75f, 0.04f), screenColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(ClientX, 0.5f, CableZ - 0.35f), new Vector3(1.1f, 0.08f, 0.45f), metalColor);

            Stage.Line(new Vector3(CableStart - 0.2f, 0.15f, CableZ), new Vector3(CableEnd + 0.4f, 0.15f, CableZ), cableColor, 0.14f);
            Stage.Add(PrimitiveType.Cube, new Vector3(2.85f, 0f, CableZ), new Vector3(1.9f, 0.1f, 0.7f), cableColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(2.85f, 0f, CableZ + 1f), new Vector3(0.3f, 0.1f, 0.3f), cableColor, "receive buffer");

            // Server rack with its lights
            rack = Stage.Add(PrimitiveType.Cube, new Vector3(5.2f, 1.1f, CableZ), new Vector3(1.4f, 2.4f, 1.2f), darkColor, "server");
            for (int i = 0; i < 5; i++)
            {
                float y = 0.35f + i * 0.4f;
                Stage.Add(PrimitiveType.Cube, new Vector3(5.2f, y, CableZ - 0.62f), new Vector3(1.2f, 0.28f, 0.05f), metalColor);
                Stage.Add(PrimitiveType.Sphere, new Vector3(4.8f, y, CableZ - 0.66f), Vector3.one * 0.1f, screenColor);
            }

            tray = Stage.Add(PrimitiveType.Cube, new Vector3(2.38f, 0f, -0.85f), new Vector3(3.3f, 0.1f, 1.1f), deskColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0.2f, 0.05f, -0.8f), new Vector3(0.3f, 0.2f, 0.3f), deskColor,
                Mode == DemoMode.With ? "assembling" : "last read");
            if (Mode == DemoMode.With)
                Stage.Add(PrimitiveType.Cube, new Vector3(-2.6f, 0.05f, -0.6f), new Vector3(ByteSize, ByteSize * 0.5f, ByteSize),
                    Color.white, "flat pale = length header");

            Stage.Add(PrimitiveType.Cube, new Vector3(-5.6f, 0.15f, -2.8f), new Vector3(0.25f, 0.4f, 0.25f), metalColor, "commands");
            for (int i = 0; i < Slabs; i++)
                slabs[i] = Stage.Add(PrimitiveType.Cube, new Vector3(-3.7f + i * 2.1f, 0.05f, -2.8f),
                    new Vector3(1.8f, 0.2f, 0.9f), darkColor);
        }
    }
}
