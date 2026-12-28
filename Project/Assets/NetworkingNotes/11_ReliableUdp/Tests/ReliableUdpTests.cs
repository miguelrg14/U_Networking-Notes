using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace NetworkingNotes.D11_ReliableUdp
{
    public class ReliableUdpTests
    {
        private static SimulatedLink<byte[]> Link(int seed, double loss) =>
            new SimulatedLink<byte[]>(0.05, new Random(seed)) { Jitter = 0.1, Loss = loss };

        [TestCase(0.0)]
        [TestCase(0.3)]
        [TestCase(0.6)]
        public void EveryMessage_ArrivesExactlyOnce_InOrder(double loss)
        {
            for (int seed = 0; seed < 100; seed++)
            {
                SimulatedLink<byte[]> there = Link(seed, loss), back = Link(seed + 1000, loss);
                var sender = new ReliableChannel(there, 0.3);
                var receiver = new ReliableChannel(back, 0.3);
                var got = new List<byte>();
                for (int i = 0; i < 6000; i++)
                {
                    double now = i * 0.01;
                    if (i < 400 && i % 4 == 0) sender.Send(new[] { (byte)(i / 4) }, now);
                    foreach (byte[] datagram in there.Receive(now))
                        foreach (byte[] message in receiver.Receive(datagram, now)) got.Add(message[0]);
                    foreach (byte[] datagram in back.Receive(now)) sender.Receive(datagram, now);
                    sender.Update(now);
                }

                Assert.That(got, Is.EqualTo(Enumerable.Range(0, 100).Select(n => (byte)n)), "seed " + seed);
                Assert.That(sender.Unacked, Is.Empty, "seed " + seed);
            }
        }

        [Test]
        public void LostAck_CausesResend_AndTheRepeatIsDiscarded()
        {
            SimulatedLink<byte[]> there = Link(1, 0), back = Link(2, 1);
            var sender = new ReliableChannel(there, 0.3);
            var receiver = new ReliableChannel(back, 0.3);
            sender.Send(new byte[] { 9 }, 0);
            int delivered = there.Receive(0.2).Sum(d => receiver.Receive(d, 0.2).Count);
            back.Receive(1);
            back.Loss = 0;

            sender.Update(1);
            delivered += there.Receive(1.2).Sum(d => receiver.Receive(d, 1.2).Count);
            foreach (byte[] datagram in back.Receive(1.4)) sender.Receive(datagram, 1.4);

            Assert.That(delivered, Is.EqualTo(1));
            Assert.That(sender.Resends, Is.EqualTo(1));
            Assert.That(receiver.Duplicates, Is.EqualTo(1));
            Assert.That(sender.Unacked, Is.Empty);
        }

        [Test]
        public void EarlyMessage_WaitsForTheMissingOne()
        {
            var receiver = new ReliableChannel(Link(1, 0), 1);

            Assert.That(receiver.Receive(ReliablePacket.Data(1, new byte[] { 2 }), 0), Is.Empty);
            List<byte[]> ready = receiver.Receive(ReliablePacket.Data(0, new byte[] { 1 }), 0);

            Assert.That(ready.Select(m => m[0]), Is.EqualTo(new byte[] { 1, 2 }));
        }

        [Test]
        public void BadOrFarAheadDatagrams_AreRefused()
        {
            SimulatedLink<byte[]> back = Link(1, 0);
            var receiver = new ReliableChannel(back, 1);

            Assert.Throws<InvalidDataException>(() => receiver.Receive(new byte[] { 7, 0, 0, 0, 0 }, 0));
            Assert.Throws<InvalidDataException>(() => receiver.Receive(new byte[] { 0, 0 }, 0));
            receiver.Receive(ReliablePacket.Data(100000, new byte[] { 1 }), 0);
            Assert.That(back.Sent, Is.Zero);
        }

        [Test]
        public void Naive_LosesEventsForGood()
        {
            SimulatedLink<byte[]> link = Link(3, 0.25);
            var sender = new NaiveSender(link);
            for (int i = 0; i < 200; i++) sender.Send(new[] { (byte)i }, 0);

            int arrived = link.Receive(100).Count;

            Assert.That(arrived, Is.LessThan(200));
            Assert.That(arrived + link.LostCount, Is.EqualTo(200));
        }
    }
}
