using System.Collections.Generic;
using UnityEngine;

namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>A shooting gallery seen through a slow network.</summary>
    public sealed partial class LagCompensationDemo : DemoBase
    {
        private const double StepSeconds = 1.0 / 60, Interpolation = 0.1, FireEvery = 1.3;
        private const float BeyondAim = 1.3f, Height = 0.75f;
        private const int Scores = 10;

        private static readonly Color groundColor = DemoUI.Hex(0x312F3A);
        private static readonly Color woodColor = DemoUI.Hex(0x6B4F3A);
        private static readonly Color backColor = DemoUI.Hex(0x27303F);
        private static readonly Color stripeColor = DemoUI.Hex(0x8E3B46);
        private static readonly Color creamColor = DemoUI.Hex(0xE8D8B0);
        private static readonly Color darkColor = DemoUI.Hex(0x1C1F2B);
        private static readonly Color duckColor = DemoUI.Hex(0xF2C14E);
        private static readonly Color beakColor = DemoUI.Hex(0xF08A3C);
        private static readonly Color ghostColor = DemoUI.Hex(0xAFC3D6);
        private static readonly Color shooterColor = DemoUI.Hex(0x4F8FBF);
        private static readonly Color shotColor = DemoUI.Hex(0xF4F1E8);
        private static readonly Color hitColor = DemoUI.Hex(0x5CC27A);
        private static readonly Color missColor = DemoUI.Hex(0xE0533D);
        private static readonly Color offColor = DemoUI.Hex(0x4A4F63);

        private static readonly Vector3 gun = new Vector3(HitTest.GunX, Height, HitTest.GunZ);
        private static readonly Vector3 serverBox = new Vector3(5.3f, Height, -1.2f);

        private readonly Transform[] duck = new Transform[3];
        private readonly Transform[] ghost = new Transform[3];
        private readonly Transform[] lights = new Transform[Scores];
        private readonly Queue<bool> results = new Queue<bool>();
        private CrossingTarget target;
        private PositionHistory history;
        private SimulatedLink<Shot> link;
        private NaiveServer naive;
        private LagCompensatedServer compensated;
        private PacketView packets;
        private Transform shotLine, checkedMark;
        private double now, nextFire;
        private float accumulator, latency = 60f, speed = 3.5f;
        private float lastDistance, lastRewind;
        private int shots, hits;

        protected override void Build(DemoMode mode)
        {
            target = new CrossingTarget();
            history = new PositionHistory(1.0);
            link = new SimulatedLink<Shot>(latency / 1000.0, new System.Random(15));
            naive = mode == DemoMode.With ? null : new NaiveServer(history);
            compensated = mode == DemoMode.With ? new LagCompensatedServer(history) : null;
            now = 0;
            nextFire = 0.8;
            accumulator = 0f;
            lastDistance = 0f;
            lastRewind = 0f;
            shots = 0;
            hits = 0;
            results.Clear();

            BuildScene();
            packets = new PacketView(Stage, PrimitiveType.Sphere, Vector3.one * 0.25f);
            Stage.Frame(new Vector3(0.2f, 0.5f, -0.3f), 9.2f, 42f);
            ShowMetrics();
        }

        protected override void Tick(float dt)
        {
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
            Slider("Latency, one way (ms)", latency, 20f, 200f, value => latency = Mathf.Round(value / 5f) * 5f);
            Slider("Duck speed (m/s)", speed, 1f, 6f, value => speed = Mathf.Round(value * 2f) / 2f);
        }

        protected override void Showcase() => nextFire = now + 2.6;

        // The shooter's screen: the server's past, by the trip down and the interpolation
        private double SeenTime => now - latency / 1000.0 - Interpolation;

        private void Step()
        {
            now += StepSeconds;
            link.Latency = latency / 1000.0;
            target.Step(speed, StepSeconds);
            history.Add(now, target.X);
            Flash(target);
            Flash(history);

            if (now >= nextFire)
            {
                nextFire = now + FireEvery;
                var shot = new Shot(SeenTime, history.Sample(SeenTime), CrossingTarget.Z);
                link.Send(shot, now);
                var aim = new Vector3(shot.AimX, Height, shot.AimZ);
                Stage.Stretch(shotLine, gun, Vector3.LerpUnclamped(gun, aim, BeyondAim), 0.06f);
                Stage.Tint(shotLine, shotColor);
                shotLine.gameObject.SetActive(true);
                checkedMark.gameObject.SetActive(false);
            }

            foreach (Shot shot in link.Receive(now)) Judge(shot);
        }

        private void Judge(Shot shot)
        {
            Flash(link);
            ShotResult result = compensated != null ? compensated.Judge(shot, now) : naive.Judge(shot, now);
            Flash(compensated != null ? (object)compensated : naive);
            Flash(nameof(HitTest));

            shots++;
            if (result.Hit) hits++;
            lastDistance = result.Distance;
            lastRewind = (float)result.Rewind;
            results.Enqueue(result.Hit);
            if (results.Count > Scores) results.Dequeue();
            int i = 0;
            foreach (bool hit in results) Stage.Tint(lights[i++], hit ? hitColor : missColor);

            Color colour = result.Hit ? hitColor : missColor;
            Stage.Tint(shotLine, colour);
            Stage.Tint(checkedMark, colour);
            checkedMark.position = new Vector3(result.TargetX, 0.02f, CrossingTarget.Z);
            checkedMark.gameObject.SetActive(true);
            Stage.SetLabel(checkedMark, result.Hit ? "HIT here" : "MISS: checked here");
            if (result.Hit) Stage.Punch(duck[0]);
            Log(result.Hit ? "Hit" : "Miss by " + (result.Distance - CrossingTarget.Radius).ToString("0.00") + " m",
                result.Hit ? LogKind.Good : LogKind.Bad);
        }

        private void Show()
        {
            Place(duck, target.X);
            Place(ghost, history.Sample(SeenTime));

            packets.Begin();
            foreach (SimulatedLink<Shot>.Flight flight in link.InFlight)
                packets.Show(Vector3.Lerp(gun, serverBox, (float)flight.Progress(now)), shotColor, "shot");
            packets.End();

            Plot("distance at the check (m)", lastDistance, 2f);
            ShowMetrics();
        }

        private void ShowMetrics()
        {
            Metric("hits / shots", hits + " / " + shots, hits < shots);
            Metric("last shot, from centre", shots > 0 ? lastDistance.ToString("0.00") + " m" : "-",
                lastDistance > CrossingTarget.Radius);
            Metric("rewind", shots > 0 ? (lastRewind * 1000f).ToString("0") + " ms" : "-");
        }

        private static void Place(Transform[] figure, float x)
        {
            // The beak looks where the duck goes
            float before = figure[0].position.x;
            float side = x > before ? 1f : x < before ? -1f : figure[1].position.x < before ? -1f : 1f;
            figure[0].position = new Vector3(x, Height, CrossingTarget.Z);
            figure[1].position = new Vector3(x + side * 0.25f, Height + 0.45f, CrossingTarget.Z);
            figure[2].position = new Vector3(x + side * 0.5f, Height + 0.42f, CrossingTarget.Z);
        }

        // Body, head and beak; the body is as wide as the circle the server checks
        private void Duck(Transform[] figure, Color body, Color beak, float scale, string label)
        {
            float wide = CrossingTarget.Radius * 2f * scale;
            figure[0] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, new Vector3(wide, wide * 0.75f, wide), body);
            figure[1] = Stage.Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * wide * 0.6f, body, label);
            figure[2] = Stage.Add(PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.1f, 0.18f) * scale, beak);
        }

        private void BuildScene()
        {
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.3f, -0.4f), new Vector3(12.4f, 0.2f, 8f), groundColor);
            // The stand: back wall with stripes, counter and the rail of the ducks
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, 0.7f, 3.2f), new Vector3(10f, 1.8f, 0.2f), backColor);
            for (int i = 0; i < 17; i++)
                Stage.Add(PrimitiveType.Cube, new Vector3(-4.8f + i * 0.6f, 1.75f, 3.1f), new Vector3(0.6f, 0.35f, 0.3f),
                    i % 2 == 0 ? stripeColor : creamColor);
            for (int side = -1; side <= 1; side += 2)
                Stage.Add(PrimitiveType.Cube, new Vector3(side * 5f, 0.7f, 2.2f), new Vector3(0.25f, 1.9f, 2.1f), woodColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(0f, -0.1f, CrossingTarget.Z), new Vector3(9.4f, 0.2f, 0.7f), woodColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(-2.6f, 0f, -2f), new Vector3(3.6f, 0.45f, 0.5f), woodColor);
            Stage.Add(PrimitiveType.Cube, new Vector3(2.6f, 0f, -2f), new Vector3(3.6f, 0.45f, 0.5f), woodColor);

            for (int i = 0; i < Scores; i++)
                lights[i] = Stage.Add(PrimitiveType.Sphere, new Vector3(-2.25f + i * 0.5f, 1.05f, 3.05f),
                    Vector3.one * 0.3f, offColor);

            Stage.Add(PrimitiveType.Capsule, new Vector3(0f, 0.35f, -3.6f), new Vector3(0.7f, 0.55f, 0.7f), shooterColor);
            Stage.Add(PrimitiveType.Sphere, new Vector3(0f, 1.15f, -3.6f), Vector3.one * 0.55f, creamColor, "shooter");
            Stage.Line(new Vector3(0f, Height, -3.5f), gun, darkColor, 0.18f);

            Stage.Add(PrimitiveType.Cube, new Vector3(5.5f, 0.45f, -1.2f), new Vector3(0.8f, 1.4f, 0.8f), darkColor, "server");
            for (int i = 0; i < 4; i++)
                Stage.Add(PrimitiveType.Cube, new Vector3(5.5f, 0.1f + 0.28f * i, -1.62f), new Vector3(0.6f, 0.07f, 0.05f), hitColor);

            shotLine = Stage.Line(gun, gun + Vector3.forward, shotColor, 0.06f);
            shotLine.gameObject.SetActive(false);
            checkedMark = Stage.Add(PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(CrossingTarget.Radius * 2f, 0.03f, CrossingTarget.Radius * 2f), hitColor);
            checkedMark.gameObject.SetActive(false);

            Duck(duck, duckColor, beakColor, 1f, "on server");
            Duck(ghost, ghostColor, ghostColor, 0.75f, "");
            Stage.SetLabel(ghost[0], "seen");
            Place(duck, 0f);
            Place(ghost, 0f);
        }
    }
}
