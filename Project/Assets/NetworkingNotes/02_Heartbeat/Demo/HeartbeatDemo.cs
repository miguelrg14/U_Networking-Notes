using UnityEngine;

namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>A room for six, a pulled cable, and a seventh player who wants to get in.</summary>
    public sealed partial class HeartbeatDemo : DemoBase
    {
        private const float SeatZ = 0.7f, ComputerZ = -2.6f, ServerZ = 2.6f, FirstPullAt = 4f;
        private const int Players = RoomServer.Places + 1;

        private static readonly Color[] playerColors =
        {
            DemoUI.Hex(0xF08A3C), DemoUI.Hex(0x7FD6E8), DemoUI.Hex(0xD778D0), DemoUI.Hex(0xE8D35C),
            DemoUI.Hex(0x7BD88F), DemoUI.Hex(0x8FA2FF), DemoUI.Hex(0xFF7A85)
        };
        private static readonly Color groundColor = DemoUI.Hex(0x2E3440);
        private static readonly Color rugColor = DemoUI.Hex(0x3D3A52);
        private static readonly Color seatColor = DemoUI.Hex(0x4A4638);
        private static readonly Color metalColor = DemoUI.Hex(0x8A93A8);
        private static readonly Color darkColor = DemoUI.Hex(0x1A1F2B);
        private static readonly Color cableColor = DemoUI.Hex(0x4A5270);
        private static readonly Color ghostColor = DemoUI.Hex(0xC9CEDA);
        private static readonly Color lightColor = DemoUI.Hex(0x6ECDA5);
        private static readonly Color badColor = DemoUI.Hex(0xE0533D);

        private readonly Transform[] screens = new Transform[Players];
        private readonly Transform[] cables = new Transform[Players];
        private readonly Transform[] plugs = new Transform[Players];
        private readonly Transform[] bodies = new Transform[Players];
        private readonly Transform[] heads = new Transform[Players];
        private readonly Transform[] seats = new Transform[RoomServer.Places];
        private readonly GameClient[] seated = new GameClient[RoomServer.Places];
        private Lobby lobby;
        private HeartbeatServer heartbeat;
        private PacketView packets;
        private Transform rack;
        private float pingEvery = 1.5f, timeout = 5f, pending;
        private int refusedSeen;
        private bool pulledOnce;

        protected override void Build(DemoMode mode)
        {
            heartbeat = mode == DemoMode.With ? new HeartbeatServer(pingEvery, timeout) : null;
            lobby = new Lobby((RoomServer)heartbeat ?? new NaiveServer());
            pending = 0f;
            refusedSeen = 0;
            pulledOnce = false;
            System.Array.Clear(seated, 0, seated.Length);
            BuildScene();
            packets = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.24f);
            ShowAll();
            Stage.Frame(new Vector3(0f, 0.4f, -0.2f), 9.4f, 40f);
        }

        protected override void Tick(float dt)
        {
            pending += dt;
            while (pending >= (float)Lobby.Step)
            {
                pending -= (float)Lobby.Step;
                Advance();
            }
            ShowAll();
            GameClient pulled = lobby.Pulled;
            float silence = pulled?.Session == null || pulled.Plugged ? 0f : (float)pulled.Session.Silence(lobby.Now);
            Plot("silence of the unplugged player (s)", silence, 20f);
        }

        protected override void DrawControls()
        {
            Button("Pull a cable", Pull);
            Button("Plug back", PlugBack);
            if (Mode == DemoMode.Without) return;
            Button("Lag spike (4 s)", Spike);
            Slider("Ping after silence (s)", pingEvery, 0.5f, 3f, value => { pingEvery = value; Configure(); });
            Slider("Timeout (s)", timeout, 2f, 12f, value => { timeout = value; Configure(); });
        }

        protected override void Showcase()
        {
            Pull();
            // So that the screenshot, 3 s later, is well past the timeout
            for (int i = 0; i < 80; i++) Advance();
        }

        private void Configure() => heartbeat.Configure(pingEvery, timeout, lobby.Now);

        private void Pull()
        {
            GameClient client = lobby.Pull();
            if (client == null) return;
            pulledOnce = true;
            Flash(client);
            Flash(client.Session);
            Log("P" + (client.Id + 1) + ": cable pulled. No FIN is sent", LogKind.Bad);
        }

        private void PlugBack()
        {
            lobby.PlugAll();
            Log("Cables plugged back");
        }

        private void Spike()
        {
            GameClient client = lobby.LagSpike();
            if (client != null) Log("P" + (client.Id + 1) + ": replies now take 4 s");
        }

        private void Advance()
        {
            // One cable is pulled without a click, so the scene tells its story alone
            if (!pulledOnce && lobby.Now >= FirstPullAt) Pull();
            foreach (Session session in lobby.Advance())
            {
                GameClient client = session.Client;
                Flash(session);
                Flash(nameof(HeartbeatMonitor));
                Log("P" + (client.Id + 1) + (client.Plugged ? ": dropped, but it was only slow" : ": timed out, place free"),
                    client.Plugged ? LogKind.Bad : LogKind.Good);
                Stage.Punch(rack);
            }
            if (lobby.RefusedJoins == refusedSeen) return;
            if (refusedSeen == 0) Log("Newcomer refused: the room is full", LogKind.Bad);
            refusedSeen = lobby.RefusedJoins;
            Flash(lobby.Server);
            Stage.Punch(rack);
        }

        private static float X(int player) => -5.4f + player * 1.75f;

        private static Vector3 Port(int player) => new Vector3((player - 3) * 0.2f, 0.2f, ServerZ - 0.7f);

        private static Vector3 Socket(int player) => new Vector3(X(player), 0.2f, ComputerZ + 0.45f);

        private void ShowAll()
        {
            UpdateSeats();
            packets.Begin();
            foreach (GameClient client in lobby.Clients) ShowClient(client);
            packets.End();

            int ghosts = lobby.Ghosts;
            Metric("places taken", lobby.Server.Sessions.Count + " / " + RoomServer.Places);
            Metric("places held by ghosts", ghosts.ToString(), ghosts > 0);
            Metric("joins refused", lobby.RefusedJoins.ToString(), lobby.RefusedJoins > 2);
            Metric("live players dropped", lobby.FalseDrops.ToString(), lobby.FalseDrops > 0);
        }

        /// <summary>A player keeps the same chair for as long as the session lasts.</summary>
        private void UpdateSeats()
        {
            for (int i = 0; i < seated.Length; i++)
                if (seated[i]?.Session == null) seated[i] = null;
            foreach (Session session in lobby.Server.Sessions)
                if (System.Array.IndexOf(seated, session.Client) < 0)
                    seated[System.Array.IndexOf(seated, null)] = session.Client;
        }

        private void ShowClient(GameClient client)
        {
            int i = client.Id;
            Session session = client.Session;
            bool plugged = client.Plugged;

            Stage.Stretch(cables[i], Port(i), plugged ? Socket(i) : Vector3.Lerp(Port(i), Socket(i), 0.6f), 0.07f);
            plugs[i].gameObject.SetActive(!plugged);
            Stage.SetLabel(plugs[i], plugged ? "" : "cable out");
            Stage.Tint(screens[i], !plugged ? darkColor : session != null ? playerColors[i] : metalColor);

            int seat = System.Array.IndexOf(seated, client);
            Vector3 place = seat >= 0 ? new Vector3(-3f + seat * 1.2f, 0.55f, SeatZ) : new Vector3(X(i) + 0.45f, 0.45f, ComputerZ + 0.2f);
            bodies[i].position = Vector3.MoveTowards(bodies[i].position, place, Time.deltaTime * 8f);
            heads[i].position = bodies[i].position + Vector3.up * 0.55f;
            bool ghost = seat >= 0 && !plugged;
            Stage.Tint(bodies[i], ghost ? ghostColor : playerColors[i]);
            Stage.Tint(heads[i], ghost ? Color.white : playerColors[i]);
            string name = "P" + (i + 1);
            Stage.SetLabel(heads[i], ghost ? name + " ghost " + (int)session.Silence(lobby.Now) + " s"
                : seat >= 0 ? name : name + " waiting");

            if (session == null) return;
            foreach (SimulatedStream.Segment segment in session.Connection.ToServer.Waiting)
                ShowPacket(Socket(i), Port(i), segment, plugged);
            foreach (SimulatedStream.Segment segment in session.Connection.ToClient.Waiting)
                ShowPacket(Port(i), Socket(i), segment, plugged);
        }

        private void ShowPacket(Vector3 from, Vector3 to, SimulatedStream.Segment segment, bool plugged)
        {
            if (!plugged) return;
            var signal = (Signal)segment.Bytes[0];
            Color color = signal == Signal.Ping ? Color.white : signal == Signal.Pong ? lightColor : DemoUI.Hex(0xE8D35C);
            packets.Show(Vector3.Lerp(from, to, (float)segment.Progress(lobby.Now)) + Vector3.up * 0.1f, color);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(13.4f, 0.2f, 8.2f), groundColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.08f, SeatZ), new Vector3(7.6f, 0.05f, 1.4f), rugColor);
            for (int i = 0; i < seats.Length; i++)
                seats[i] = Stage.Add(PrimitiveType.Cylinder, new Vector3(-3f + i * 1.2f, 0f, SeatZ), new Vector3(0.75f, 0.07f, 0.75f), seatColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(4.6f, 0.05f, SeatZ), new Vector3(0.2f, 0.2f, 0.2f), seatColor, "room: 6 places");

            rack = Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.9f, ServerZ), new Vector3(2f, 1.9f, 1.1f), darkColor, "game server");
            for (int i = 0; i < 4; i++)
            {
                float y = 0.3f + i * 0.4f;
                Stage.Add(PrimitiveType.Cube, new Vector3(0f, y, ServerZ - 0.57f), new Vector3(1.7f, 0.28f, 0.05f), metalColor);
                Stage.Add(PrimitiveType.Sphere, new Vector3(-0.65f, y, ServerZ - 0.62f), Vector3.one * 0.11f, lightColor);
            }

            for (int i = 0; i < Players; i++)
            {
                cables[i] = Stage.Line(Port(i), Socket(i), cableColor, 0.07f);
                plugs[i] = Stage.Add(PrimitiveType.Cube, Vector3.Lerp(Port(i), Socket(i), 0.65f), new Vector3(0.22f, 0.18f, 0.35f), badColor);
                Stage.Add(PrimitiveType.Cube, new Vector3(X(i), 0.05f, ComputerZ), new Vector3(1.1f, 0.25f, 0.8f), seatColor);
                screens[i] = Stage.Add(PrimitiveType.Cube, new Vector3(X(i), 0.62f, ComputerZ + 0.2f), new Vector3(0.8f, 0.6f, 0.1f), playerColors[i]);
                Stage.Add(PrimitiveType.Cube, new Vector3(X(i), 0.24f, ComputerZ - 0.2f), new Vector3(0.7f, 0.07f, 0.3f), metalColor);
                Vector3 start = i < RoomServer.Places ? new Vector3(-3f + i * 1.2f, 0.55f, SeatZ) : new Vector3(X(i) + 0.45f, 0.45f, ComputerZ + 0.2f);
                bodies[i] = Stage.Add(PrimitiveType.Capsule, start, new Vector3(0.45f, 0.4f, 0.45f), playerColors[i]);
                heads[i] = Stage.Add(PrimitiveType.Sphere, start + Vector3.up * 0.55f, Vector3.one * 0.36f, playerColors[i]);
            }
        }
    }
}
