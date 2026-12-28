using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NetworkingNotes.D12_DeltaCompression
{
    public class DeltaCompressionTests
    {
        private static int Wrong(Snapshot a, Snapshot b)
        {
            int wrong = 0;
            for (int i = 0; i < a.Count; i++)
                if (!a.Same(b, i)) wrong++;
            return wrong;
        }

        [Test]
        public void Quantise_KeepsOneCentimetre()
        {
            for (float metres = -5f; metres < 5f; metres += 0.0137f)
                Assert.That(Snapshot.Metres(Snapshot.Quantise(metres)), Is.EqualTo(metres).Within(0.0051f));
        }

        [TestCase(0.1)]
        [TestCase(0.5)]
        [TestCase(0.95)]
        public void Client_MatchesTheServerAtItsTick_WithLossBothWays(double loss)
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var world = new CrateWorld(new Random(seed)) { Moving = 8 };
                var down = new SimulatedLink<byte[]>(0.1, new Random(seed)) { Jitter = 0.08, Loss = loss };
                var up = new SimulatedLink<int>(0.1, new Random(seed + 100)) { Jitter = 0.08, Loss = loss };
                var encoder = new DeltaEncoder();
                var decoder = new DeltaDecoder(CrateWorld.Count);
                var history = new List<Snapshot>();
                int applied = 0;
                for (int tick = 0; tick < 600; tick++)
                {
                    double now = tick * 0.05;
                    if (tick == 300) world.Moving = 0;
                    Snapshot current = world.Step();
                    history.Add(current);
                    foreach (int ack in up.Receive(now)) encoder.Acknowledge(ack);
                    down.Send(encoder.Encode(current), now);
                    foreach (byte[] packet in down.Receive(now))
                    {
                        if (!decoder.Decode(packet)) continue;
                        applied++;
                        up.Send(decoder.Latest.Tick, now);
                        Assert.That(Wrong(decoder.Latest, history[decoder.Latest.Tick]), Is.Zero, "seed " + seed);
                    }
                }
                Assert.That(applied, Is.GreaterThan(0));
            }
        }

        [Test]
        public void DeltaAgainstTheLastSent_BreaksAfterOneLoss()
        {
            var world = new CrateWorld(new Random(1)) { Moving = 5 };
            Snapshot first = world.Step();
            Snapshot client = first.Copy(0);
            world.Step();
            Snapshot lost = world.Step();
            world.Moving = 0;
            Snapshot current = world.Step();

            // The server assumes that "lost" arrived, so nothing seems to have changed
            client = DeltaCodec.Read(DeltaCodec.Write(current, lost), client);

            Assert.That(Wrong(client, current), Is.EqualTo(5));
        }

        [Test]
        public void Delta_IsSmall_AndTheNaiveSizeNeverShrinks()
        {
            var world = new CrateWorld(new Random(1)) { Moving = 6 };
            var encoder = new DeltaEncoder();
            Snapshot first = world.Step();
            Assert.That(encoder.Encode(first).Length, Is.EqualTo(9 + 60 * 5));
            encoder.Acknowledge(0);

            Snapshot second = world.Step();

            Assert.That(encoder.Encode(second).Length, Is.EqualTo(9 + 6 * 5));
            Assert.That(NaiveSnapshots.Write(second).Length, Is.EqualTo(4 + 60 * 4));
            Assert.That(Wrong(NaiveSnapshots.Read(NaiveSnapshots.Write(second)), second), Is.Zero);
        }

        [Test]
        public void OldBaseline_MakesTheServerSendEverything()
        {
            var world = new CrateWorld(new Random(1));
            var encoder = new DeltaEncoder();
            encoder.Encode(world.Step());
            encoder.Acknowledge(0);
            byte[] packet = null;
            for (int i = 0; i <= DeltaEncoder.MaxAge; i++) packet = encoder.Encode(world.Step());

            DeltaCodec.ReadHeader(packet, out _, out int baseline);

            Assert.That(baseline, Is.EqualTo(DeltaCodec.NoBaseline));
        }
    }
}
