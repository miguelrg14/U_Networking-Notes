using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace NetworkingNotes.D01_MessageFraming
{
    public class MessageFramingTests
    {
        private static FramingRun Run(bool framed, int segment, double readEvery, int steps = 1000)
        {
            var run = new FramingRun(framed) { SegmentSize = segment, ReadEvery = readEvery };
            for (int i = 0; i < steps; i++) run.Advance();
            return run;
        }

        [Test]
        public void NaiveReader_BreaksMessages_WithSmallSegments()
        {
            FramingRun run = Run(false, 3, 0.2);
            Assert.That(run.Broken, Is.GreaterThan(run.Good));
        }

        [Test]
        public void NaiveReader_GluesMessages_WhenTheServerReadsRarely()
        {
            FramingRun run = Run(false, 20, 2.0);
            Assert.That(run.Results.Any(r => !r.Good && r.Text.Length > 6), Is.True);
        }

        [Test]
        public void Framer_ReadsEveryMessage_InOrder()
        {
            foreach ((int segment, double readEvery) in new[] { (3, 0.2), (6, 0.6), (20, 2.0) })
            {
                FramingRun run = Run(true, segment, readEvery);
                Assert.That(run.Broken, Is.Zero);
                Assert.That(run.Good, Is.GreaterThan(50));
                Assert.That(run.Results.Select(r => r.Text), Is.EqualTo(run.Client.Sent.Take(run.Good)));
            }
        }

        [Test]
        public void Framer_JoinsOneByteAtATime_AndReadsTwoFromOneRead()
        {
            var framer = new MessageFramer(64);
            byte[] one = MessageFramer.Frame(Encoding.UTF8.GetBytes("FIRE"));
            for (int i = 0; i < one.Length - 1; i++)
            {
                framer.Append(new[] { one[i] });
                Assert.That(framer.TryRead(out _), Is.False);
            }
            framer.Append(new[] { one[one.Length - 1] });
            framer.Append(one);
            Assert.That(framer.TryRead(out byte[] first), Is.True);
            Assert.That(framer.TryRead(out byte[] second), Is.True);
            Assert.That(second, Is.EqualTo(first));
            Assert.That(framer.Pending, Is.Zero);
        }

        [Test]
        public void Framer_RefusesAnImpossibleLength()
        {
            var headers = new[] { new byte[] { 0x7F, 0xFF, 0xFF, 0xFF }, new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }, new byte[] { 0, 0, 0, 65 } };
            foreach (byte[] header in headers)
            {
                var framer = new MessageFramer(64);
                framer.Append(header);
                Assert.Throws<InvalidDataException>(() => framer.TryRead(out _));
            }
        }

        [Test]
        public void HostileLength_ClosesTheConnection_AndTheNextOneWorks()
        {
            FramingRun run = Run(true, 6, 0.6, 100);
            run.Client.SendHostileLength();
            for (int i = 0; i < 100; i++) run.Advance();
            int good = run.Good;
            for (int i = 0; i < 200; i++) run.Advance();
            Assert.That(run.Refused, Is.EqualTo(1));
            Assert.That(run.Good, Is.GreaterThan(good));
            Assert.That(run.Broken, Is.Zero);
        }
    }
}
