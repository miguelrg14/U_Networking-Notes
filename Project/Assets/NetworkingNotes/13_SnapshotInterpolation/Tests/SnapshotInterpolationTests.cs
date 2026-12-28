using System;
using NUnit.Framework;

namespace NetworkingNotes.D13_SnapshotInterpolation
{
    public sealed class SnapshotInterpolationTests
    {
        private const double Step = 1.0 / 60, Latency = 0.06;

        private static (MotionMeter meter, int starved) Run(bool interpolate, double jitter, double loss, double delay)
        {
            var link = new SimulatedLink<SnapshotMessage>(Latency, new Random(13)) { Jitter = jitter, Loss = loss };
            var naive = new NaiveView();
            var view = new InterpolatedView();
            var meter = new MotionMeter(Step);
            int starved = 0;
            for (int i = 1; i <= 1200; i++)
            {
                double now = i * Step;
                if (i % 6 == 0) link.Send(SkaterPath.At(now), now);
                foreach (SnapshotMessage message in link.Receive(now))
                {
                    naive.Receive(message);
                    view.Receive(message);
                }
                view.Update(now - Latency - delay);
                // The first second only fills the buffer
                if (i <= 60) continue;
                if (view.Starved) starved++;
                if (interpolate) meter.Add(view.X, view.Z, view.ShownTime);
                else meter.Add(naive.X, naive.Z, naive.ShownTime);
            }
            return (meter, starved);
        }

        [Test]
        public void Naive_JumpsAndGoesBackWhenPacketsAreReordered()
        {
            MotionMeter meter = Run(false, 0.15, 0.05, 0).meter;
            Assert.That(meter.StepsBack, Is.GreaterThan(0));
            Assert.That(meter.BiggestJump, Is.GreaterThan(0.25f));
        }

        [Test]
        public void Interpolated_IsSmoothAndNeverGoesBack()
        {
            MotionMeter meter = Run(true, 0.12, 0.05, 0.35).meter;
            Assert.That(meter.StepsBack, Is.Zero);
            // The skater never moves faster than 4 m/s, so about 0.07 m per step
            Assert.That(meter.BiggestJump, Is.LessThan(0.1f));
        }

        [Test]
        public void Interpolated_StarvesWithTooLittleDelay()
        {
            Assert.That(Run(true, 0.05, 0, 0.0).starved, Is.GreaterThan(500));
            Assert.That(Run(true, 0.05, 0, 0.2).starved, Is.Zero);
        }

        [Test]
        public void Buffer_PutsALateSnapshotInItsPlace()
        {
            var buffer = new SnapshotBuffer();
            buffer.Add(0.0, 0f, 0f);
            buffer.Add(0.2, 2f, 0f);
            buffer.Add(0.1, 1f, 4f);
            buffer.Add(0.1, 9f, 9f);
            Assert.That(buffer.Count, Is.EqualTo(3));
            Assert.That(buffer.Sample(0.05, out float x, out float z), Is.True);
            Assert.That(x, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(z, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void Buffer_DoesNotGuessPastTheLastSnapshot()
        {
            var buffer = new SnapshotBuffer();
            Assert.That(buffer.Sample(0, out _, out _), Is.False);
            buffer.Add(1, 3f, 4f);
            buffer.Add(2, 5f, 6f);
            buffer.Sample(10, out float x, out float z);
            Assert.That((x, z), Is.EqualTo((5f, 6f)));
            Assert.That(buffer.Count, Is.EqualTo(1));
        }

        [Test]
        public void View_DoesNotGoBackWhenTheDelayGrows()
        {
            var view = new InterpolatedView();
            view.Receive(new SnapshotMessage(0, 0f, 0f));
            view.Receive(new SnapshotMessage(1, 10f, 0f));
            view.Update(0.8);
            view.Update(0.3);
            Assert.That(view.X, Is.EqualTo(8f).Within(1e-4f));
        }
    }
}
