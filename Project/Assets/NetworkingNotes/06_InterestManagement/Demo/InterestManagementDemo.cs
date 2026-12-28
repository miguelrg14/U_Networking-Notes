using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>A map full of players, and what the server sends to the marked one.</summary>
    public sealed partial class InterestManagementDemo : DemoBase
    {
        private const float StepSeconds = 1f / ServerTick.PerSecond;
        private const float Half = GameMap.Size * 0.5f;
        private const int Seed = 6;

        private static readonly int[] counts = { 20, 40, 80 };
        private static readonly string[] countNames = { "20", "40", "80" };
        private static readonly int[] sides = { 8, 5, 4 };
        private static readonly string[] sideNames = { "small", "medium", "large" };
        private static readonly Color grassColor = DemoUI.Hex(0x1F2E2A);
        private static readonly Color cellColor = DemoUI.Hex(0x3C5A50);
        private static readonly Color blockColor = DemoUI.Hex(0x2F5F6A);
        private static readonly Color sentColor = DemoUI.Hex(0xF5E663);
        private static readonly Color hiddenColor = DemoUI.Hex(0x56617F);
        private static readonly Color lineColor = DemoUI.Hex(0xC9785A);
        private static readonly Color markedColor = DemoUI.Hex(0xFF5D8F);
        private static readonly Color wallColor = DemoUI.Hex(0x6B6358);
        private static readonly Color treeColor = DemoUI.Hex(0x35603F);

        private readonly List<Matrix4x4> sent = new List<Matrix4x4>();
        private readonly List<Matrix4x4> hidden = new List<Matrix4x4>();
        private readonly List<Matrix4x4> heads = new List<Matrix4x4>();
        private readonly List<Matrix4x4> lines = new List<Matrix4x4>();
        private readonly List<Matrix4x4> packets = new List<Matrix4x4>();
        private readonly List<int> received = new List<int>();
        private readonly Transform[] block = new Transform[9];
        private GameMap map;
        private IRecipients recipients;
        private InterestGrid grid;
        private ServerTick server;
        private Transform marked;
        private int countChoice = 1, sideChoice = 1, watched, ticks;
        private float pending, travel;

        protected override void Build(DemoMode mode)
        {
            map = new GameMap(counts[countChoice], Seed);
            grid = mode == DemoMode.With ? new InterestGrid(GameMap.Size, sides[sideChoice]) : null;
            recipients = grid != null ? grid : (IRecipients)new NaiveBroadcast();
            server = new ServerTick(recipients);
            watched = 0;
            ticks = 0;
            pending = 0f;
            travel = 0f;

            BuildScene();
            Stage.Crowd(PrimitiveType.Cube, lineColor, lines);
            Stage.Crowd(PrimitiveType.Cube, DemoUI.Text, packets);
            Stage.Crowd(PrimitiveType.Capsule, sentColor, sent);
            Stage.Crowd(PrimitiveType.Capsule, hiddenColor, hidden);
            Stage.Crowd(PrimitiveType.Sphere, DemoUI.Text, heads);
            marked = Stage.Add(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.28f, 0.3f, 0.28f), markedColor);
            Stage.Frame(Vector3.zero, 8.8f, 45f);
            Send();
            Draw();
        }

        protected override void Tick(float dt)
        {
            float frame = Mathf.Min(dt, 0.25f);
            travel = Mathf.Repeat(travel + frame * 1.5f, 1f);
            pending += frame;
            while (pending >= StepSeconds)
            {
                pending -= StepSeconds;
                map.Step(StepSeconds);
                Send();
            }
            Draw();
        }

        protected override void DrawControls()
        {
            Choice("Players", countChoice, countNames, value =>
            {
                countChoice = value;
                Rebuild();
            });
            if (Mode == DemoMode.With)
                Choice("View radius (cell size)", sideChoice, sideNames, value =>
                {
                    sideChoice = value;
                    Rebuild();
                });
        }

        protected override void OnGroundClick(Vector3 point)
        {
            float best = float.MaxValue;
            for (int i = 0; i < map.Players.Count; i++)
            {
                float distance = (Place(map.Players[i], 0f) - point).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                watched = i;
            }
            Draw();
        }

        protected override void Showcase()
        {
            countChoice = 1;
            sideChoice = 1;
            Rebuild();
        }

        private void Send()
        {
            server.Send(map.Players);
            if (ticks++ % ServerTick.PerSecond != 0) return;
            Flash(nameof(GameMap));
            Flash(nameof(Player));
            Flash(server);
            Flash(recipients);
            recipients.Collect(watched, received);
            Log("The marked player gets " + received.Count + " of " + (map.Players.Count - 1) + " positions",
                grid == null ? LogKind.Bad : LogKind.Good);
        }

        private static Vector3 Place(Player player, float height) => new Vector3(player.X - Half, height, player.Z - Half);

        private void Draw()
        {
            sent.Clear();
            hidden.Clear();
            heads.Clear();
            lines.Clear();
            packets.Clear();
            recipients.Collect(watched, received);
            Vector3 to = Place(map.Players[watched], 0.06f);
            for (int i = 0; i < map.Players.Count; i++)
            {
                if (i == watched) continue;
                bool gets = received.Contains(i);
                (gets ? sent : hidden).Add(Matrix4x4.TRS(Place(map.Players[i], 0.18f), Quaternion.identity,
                    new Vector3(0.18f, 0.18f, 0.18f)));
                heads.Add(Matrix4x4.TRS(Place(map.Players[i], 0.44f), Quaternion.identity, Vector3.one * 0.13f));
                if (!gets) continue;
                Vector3 from = Place(map.Players[i], 0.06f);
                if (from == to) continue;
                lines.Add(Matrix4x4.TRS((from + to) * 0.5f, Quaternion.LookRotation(to - from),
                    new Vector3(0.015f, 0.015f, (to - from).magnitude)));
                packets.Add(Matrix4x4.TRS(Vector3.Lerp(from, to, travel), Quaternion.identity, Vector3.one * 0.07f));
            }
            marked.position = Place(map.Players[watched], 0.3f);
            Stage.SetLabel(marked, "knows " + received.Count);
            if (grid != null) TintBlock(map.Players[watched]);

            int total = server.Messages;
            float mine = ServerTick.KilobytesPerSecond(received.Count);
            Metric("players", map.Players.Count.ToString());
            Metric("messages per tick", total.ToString("N0"), grid == null);
            Metric("KB/s to the marked", mine.ToString("0.0"), grid == null);
            Metric("KB/s total", ServerTick.KilobytesPerSecond(total).ToString("N0"), grid == null);
            Metric("positions it could leak", received.Count.ToString(), grid == null);
            Plot("messages per tick", total, map.Players.Count * (map.Players.Count - 1));
        }

        private void TintBlock(Player player)
        {
            int column = grid.CellOf(player.X), row = grid.CellOf(player.Z);
            float size = grid.CellSize;
            for (int i = 0; i < block.Length; i++)
            {
                int x = column + i % 3 - 1, z = row + i / 3 - 1;
                bool inside = x >= 0 && z >= 0 && x < grid.Side && z < grid.Side;
                block[i].localScale = inside ? new Vector3(size * 0.95f, 0.01f, size * 0.95f) : Vector3.zero;
                block[i].position = new Vector3((x + 0.5f) * size - Half, 0.005f, (z + 0.5f) * size - Half);
            }
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(10.7f, 0.4f, 10.7f), grassColor);
            if (grid != null)
            {
                for (int i = 0; i <= grid.Side; i++)
                {
                    float at = i * grid.CellSize - Half;
                    Stage.Line(new Vector3(at, 0.01f, -Half), new Vector3(at, 0.01f, Half), cellColor, 0.02f);
                    Stage.Line(new Vector3(-Half, 0.01f, at), new Vector3(Half, 0.01f, at), cellColor, 0.02f);
                }
                for (int i = 0; i < block.Length; i++)
                    block[i] = Stage.Add(PrimitiveType.Cube, Vector3.zero, Vector3.zero, blockColor);
            }

            const float edge = Half + 0.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Stage.Line(new Vector3(side * edge, 0.1f, -edge), new Vector3(side * edge, 0.1f, edge), wallColor, 0.14f);
                Stage.Line(new Vector3(-edge, 0.1f, side * edge), new Vector3(edge, 0.1f, side * edge), wallColor, 0.14f);
                for (int i = -1; i <= 1; i++)
                {
                    Stage.Add(PrimitiveType.Sphere, new Vector3(side * 5.85f, 0.35f, i * 3.2f), new Vector3(0.6f, 0.8f, 0.6f), treeColor);
                    Stage.Add(PrimitiveType.Cylinder, new Vector3(side * 5.85f, -0.05f, i * 3.2f), new Vector3(0.14f, 0.2f, 0.14f), wallColor);
                }
            }
        }
    }
}
