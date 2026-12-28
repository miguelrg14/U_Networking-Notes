using System;
using NUnit.Framework;

namespace NetworkingNotes.D10_UdpDatagrams
{
    public class UdpDatagramsTests
    {
        private const int Step = 5, Steps = 4000;

        private static PositionUpdate Update(int i) => new PositionUpdate(i, i * 0.01f, i, -i);

        [Test]
        public void Update_SurvivesEncoding()
        {
            PositionUpdate read = PositionUpdate.Decode(new PositionUpdate(7, 1.5f, 2.25f, -3f).Encode());

            Assert.That(read.Sequence, Is.EqualTo(7));
            Assert.That(read.SentAt, Is.EqualTo(1.5f));
            Assert.That(read.X, Is.EqualTo(2.25f));
            Assert.That(read.Z, Is.EqualTo(-3f));
        }

        [Test]
        public void LateDatagram_IsDiscarded()
        {
            var link = new SimulatedLink<byte[]>(0.3, new Random(1));
            var udp = new UdpPositions(link);
            udp.Send(Update(0), 0);
            link.Latency = 0.1;
            udp.Send(Update(5), 0);

            udp.Receive(0.2);
            udp.Receive(0.4);

            Assert.That(udp.View.Latest.Sequence, Is.EqualTo(5));
            Assert.That(udp.Late, Is.EqualTo(1));
        }

        [Test]
        public void Tcp_DeliversEverything_ButFreezesFarLongerThanUdp()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var stream = new SimulatedStream(0.1, new Random(seed)) { Loss = 0.1 };
                var link = new SimulatedLink<byte[]>(0.1, new Random(seed)) { Loss = 0.1, Jitter = 0.06 };
                var tcp = new TcpPositions(stream);
                var udp = new UdpPositions(link);
                for (int i = 0; i < Steps; i++)
                {
                    double now = i * 0.01;
                    if (i % Step == 0)
                    {
                        tcp.Send(Update(i), now);
                        udp.Send(Update(i), now);
                    }
                    tcp.Receive(now);
                    udp.Receive(now);
                }

                Assert.That(tcp.View.WorstFreeze(40), Is.GreaterThanOrEqualTo(0.39), "seed " + seed);
                Assert.That(udp.View.WorstFreeze(40), Is.LessThan(tcp.View.WorstFreeze(40)), "seed " + seed);
                tcp.Receive(1000);
                Assert.That(tcp.Received, Is.EqualTo(Steps / Step), "seed " + seed);
                Assert.That(link.LostCount, Is.GreaterThan(0));
            }
        }

        [Test]
        public void Tcp_LostSegment_HoldsBackNewerOnes()
        {
            var stream = new SimulatedStream(0.1, new Random(1)) { Loss = 1 };
            var tcp = new TcpPositions(stream);
            tcp.Send(Update(0), 0);
            stream.Loss = 0;
            tcp.Send(Update(5), 0.05);

            tcp.Receive(1);

            Assert.That(tcp.View.HasPosition, Is.False);
        }

        [Test]
        public void View_MeasuresAgeAndFreeze()
        {
            var view = new RemoteView();
            view.Apply(Update(0), 0.1);
            view.Apply(Update(10), 0.6);

            Assert.That(view.Age(0.7), Is.EqualTo(0.6).Within(1e-6));
            Assert.That(view.WorstFreeze(0.7), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(view.WorstFreeze(2), Is.EqualTo(1.4).Within(1e-9));
        }
    }
}
