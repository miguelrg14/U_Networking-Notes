using UnityEngine;
using Numeric = System.Numerics.Vector2;

namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>A race for a treasure with one cheater, with a server that believes or that decides.</summary>
    public sealed partial class ServerAuthorityDemo : DemoBase
    {
        private const int Players = 4, Cheater = 0, CorrectEvery = 50, SpeedTicks = 50;
        private const double Latency = 0.2;
        private const float RackZ = 4f;

        private static readonly Color[] colors =
        {
            DemoUI.Hex(0xF0605A), DemoUI.Hex(0x5FB4F0), DemoUI.Hex(0x6ECDA5), DemoUI.Hex(0xB48AE8)
        };
        private static readonly Numeric[] starts =
        {
            new Numeric(-4.5f, -2.3f), new Numeric(4.5f, -2.3f), new Numeric(-4.5f, 2.3f), new Numeric(4.5f, 2.3f)
        };
        // Each runner reaches the treasure from its own side, so they do not stand inside each other
        private static readonly Numeric[] sides =
        {
            new Numeric(-0.5f, -0.2f), new Numeric(0.5f, -0.2f), new Numeric(-0.35f, 0.4f), new Numeric(0.35f, 0.4f)
        };
        private static readonly Color groundColor = DemoUI.Hex(0x2F3B30);
        private static readonly Color fieldColor = DemoUI.Hex(0x45533C);
        private static readonly Color lineColor = DemoUI.Hex(0x8C9A7A);
        private static readonly Color darkColor = DemoUI.Hex(0x1C202A);
        private static readonly Color lampColor = DemoUI.Hex(0x9FD8F0);
        private static readonly Color goldColor = DemoUI.Hex(0xFFD24A);
        private static readonly Color ghostColor = DemoUI.Hex(0xF7C6C3);

        private readonly RunnerClient[] clients = new RunnerClient[Players];
        private readonly Transform[] bodies = new Transform[Players], heads = new Transform[Players];
        private readonly Numeric[,] moved = new Numeric[Players, SpeedTicks];
        private readonly Numeric[] last = new Numeric[Players];
        private Treasure treasure;
        private NaiveServer naive;
        private AuthoritativeServer server;
        private SimulatedLink<(int Player, Numeric Value, Vector3 From)> link;
        private PacketView packets;
        private Transform chest, ghost, ghostHead, tether;
        private CheatKind cheat = CheatKind.Speed;
        private float accumulator, speed, topCheater, topHonest;
        private int tick, taken;

        protected override void Build(DemoMode mode)
        {
            treasure = new Treasure(5, Players);
            naive = mode == DemoMode.With ? null : new NaiveServer(treasure, starts);
            server = mode == DemoMode.With ? new AuthoritativeServer(treasure, starts) : null;
            link = new SimulatedLink<(int Player, Numeric Value, Vector3 From)>(Latency, new System.Random(1));
            for (int i = 0; i < Players; i++)
            {
                clients[i] = new RunnerClient(starts[i]);
                last[i] = starts[i];
            }
            clients[Cheater].Cheat = cheat;
            System.Array.Clear(moved, 0, moved.Length);
            accumulator = speed = topCheater = topHonest = 0f;
            tick = taken = 0;

            BuildScene(mode == DemoMode.With);
            packets = new PacketView(Stage, PrimitiveType.Cube, Vector3.one * 0.16f);
            Draw();
            Stage.Frame(new Vector3(0f, 0.3f, 0.4f), 9f, 42f);
        }

        protected override void Tick(float dt)
        {
            for (accumulator += Mathf.Min(dt, 0.25f); accumulator >= Rules.TickSeconds; accumulator -= Rules.TickSeconds)
                Step();
            Draw();
        }

        protected override void DrawControls()
        {
            Choice("Cheat of the red player", (int)cheat,
                new[] { "none", "speed hack", "teleport", "too many inputs" }, value =>
                {
                    cheat = (CheatKind)value;
                    clients[Cheater].Cheat = cheat;
                    topCheater = 0f;
                    Log("Red player cheat: " + cheat, cheat == CheatKind.None ? LogKind.Info : LogKind.Bad);
                });
        }

        protected override void Showcase()
        {
            cheat = CheatKind.Teleport;
            Rebuild();
        }

        private double Now => tick * (double)Rules.TickSeconds;

        private void Step()
        {
            tick++;
            server?.Tick();
            for (int i = 0; i < Players; i++)
            {
                RunnerClient client = clients[i];
                // The hacked program ignores the server until the server's state overwrites its own
                if (i == Cheater && server != null && tick % CorrectEvery == 0) client.Position = server.Position(i);
                int inputs = client.Play(treasure.Position + sides[i], tick, out Numeric direction);
                Flash(client);
                Vector3 from = World(client.Position, 0.5f);
                if (naive != null) link.Send((i, client.Position, from), Now);
                else
                    for (int n = 0; n < inputs; n++) link.Send((i, direction, from), Now);
            }

            int refused = server?.Refused ?? 0;
            foreach ((int player, Numeric value, Vector3 _) in link.Receive(Now))
            {
                if (naive != null)
                {
                    naive.Report(player, value);
                    Flash(naive);
                }
                else
                {
                    server.Input(player, value);
                    Flash(server);
                    Flash(nameof(Rules));
                }
            }
            if (refused == 0 && server != null && server.Refused > 0) Log("Illegal input refused", LogKind.Good);

            int total = 0;
            for (int i = 0; i < Players; i++) total += treasure.Score(i);
            if (total != taken)
            {
                taken = total;
                Flash(treasure);
                Stage.Punch(chest);
            }
            Measure();
        }

        private Numeric Real(int player) => naive != null ? naive.Position(player) : server.Position(player);

        /// <summary>Speed of each player as the server sees it, over the last second.</summary>
        private void Measure()
        {
            float honest = 0f;
            for (int i = 0; i < Players; i++)
            {
                Numeric position = Real(i);
                moved[i, tick % SpeedTicks] = new Numeric(Numeric.Distance(position, last[i]), 0f);
                last[i] = position;
                float sum = 0f;
                for (int n = 0; n < SpeedTicks; n++) sum += moved[i, n].X;
                float perSecond = sum / (SpeedTicks * Rules.TickSeconds);
                if (i == Cheater) speed = perSecond;
                else honest = Mathf.Max(honest, perSecond);
            }
            topCheater = Mathf.Max(topCheater, speed);
            topHonest = Mathf.Max(topHonest, honest);
        }

        private static Vector3 World(Numeric point, float height) => new Vector3(point.X, height, point.Y);

        private void Draw()
        {
            for (int i = 0; i < Players; i++)
            {
                Vector3 position = World(Real(i), 0.36f);
                bodies[i].position = position;
                heads[i].position = position + Vector3.up * 0.45f;
                Stage.SetLabel(heads[i], (i == Cheater ? "red " : "") + treasure.Score(i));
            }
            Numeric claim = clients[Cheater].Position;
            bool apart = server != null && Numeric.Distance(claim, server.Position(Cheater)) > 0.4f;
            ghost.position = World(claim, 0.36f);
            ghostHead.position = World(claim, 0.81f);
            ghost.gameObject.SetActive(apart);
            ghostHead.gameObject.SetActive(apart);
            Stage.SetLabel(ghostHead, apart ? "claims" : "");
            tether.gameObject.SetActive(apart);
            if (apart) Stage.Stretch(tether, World(claim, 0.1f), World(server.Position(Cheater), 0.1f), 0.07f);
            chest.position = World(treasure.Position, 0.2f);

            packets.Begin();
            foreach (var flight in link.InFlight)
            {
                // Every fifth tick is enough to see them
                if (Mathf.RoundToInt((float)(flight.SentAt / Rules.TickSeconds)) % 5 != 0) continue;
                float t = (float)flight.Progress(Now);
                packets.Show(Vector3.Lerp(flight.Message.From, new Vector3(0f, 1f, RackZ), t) + Vector3.up * Mathf.Sin(Mathf.PI * t),
                    colors[flight.Message.Player]);
            }
            packets.End();

            int refused = server?.Refused ?? 0;
            Metric("red top speed (limit 3)", topCheater.ToString("0.0") + " m/s", topCheater > Rules.Speed * 1.15f);
            Metric("others top speed", topHonest.ToString("0.0") + " m/s");
            Metric("treasures of red", treasure.Score(Cheater).ToString());
            Metric("treasures, best other",
                Mathf.Max(treasure.Score(1), treasure.Score(2), treasure.Score(3)).ToString());
            Metric("illegal inputs refused", refused.ToString());
            Plot("Speed of the red player (m/s)", speed, 10f);
        }

        private void BuildScene(bool authoritative)
        {
            Vector2 half = new Vector2(Rules.FieldHalf.X + 0.6f, Rules.FieldHalf.Y + 0.6f);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.25f, 0.7f), new Vector3(12.6f, 0.2f, 8.8f), groundColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.11f, 0f), new Vector3(half.x * 2f, 0.1f, half.y * 2f), fieldColor);
            foreach (float z in new[] { -half.y, half.y })
                Stage.Line(new Vector3(-half.x, 0f, z), new Vector3(half.x, 0f, z), lineColor, 0.08f);
            foreach (float x in new[] { -half.x, half.x })
            {
                Stage.Line(new Vector3(x, 0f, -half.y), new Vector3(x, 0f, half.y), lineColor, 0.08f);
                foreach (float z in new[] { -half.y, half.y })
                {
                    Stage.Add(PrimitiveType.Cylinder, new Vector3(x, 0.3f, z), new Vector3(0.1f, 0.4f, 0.1f), lineColor);
                    Stage.Add(PrimitiveType.Sphere, new Vector3(x, 0.75f, z), Vector3.one * 0.22f, goldColor);
                }
            }

            Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.6f, RackZ), new Vector3(1.4f, 1.3f, 0.6f), darkColor,
                authoritative ? "server: moves the players" : "server: believes x, z");
            for (int lamp = 0; lamp < 4; lamp++)
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.15f + lamp * 0.3f, RackZ - 0.32f),
                    new Vector3(1.1f, 0.07f, 0.03f), lampColor);

            chest = Stage.Add(PrimitiveType.Cube, Vector3.zero, new Vector3(0.45f, 0.35f, 0.45f), goldColor, "treasure");
            for (int i = 0; i < Players; i++)
            {
                bodies[i] = Stage.Add(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.4f, 0.36f, 0.4f), colors[i]);
                heads[i] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.34f, colors[i]);
            }
            ghost = Stage.Add(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.26f, 0.36f, 0.26f), ghostColor);
            ghostHead = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.24f, ghostColor);
            tether = Stage.Line(Vector3.zero, Vector3.right, ghostColor, 0.07f);
        }
    }
}
