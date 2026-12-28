using NUnit.Framework;

namespace NetworkingNotes.D15_LagCompensation
{
    public sealed class LagCompensationTests
    {
        private const double Step = 1.0 / 60;

        private static PositionHistory Crossing(float speed, int steps)
        {
            var target = new CrossingTarget();
            var history = new PositionHistory(1.0);
            for (int i = 1; i <= steps; i++)
            {
                target.Step(speed, Step);
                history.Add(i * Step, target.X);
            }
            return history;
        }

        private static Shot AimAt(PositionHistory history, double seenTime) =>
            new Shot(seenTime, history.Sample(seenTime), CrossingTarget.Z);

        [Test]
        public void Naive_PerfectAimMissesAMovingTarget()
        {
            PositionHistory history = Crossing(3.5f, 60);
            ShotResult result = new NaiveServer(history).Judge(AimAt(history, 0.78), 1.0);
            Assert.That(result.Hit, Is.False);
        }

        [Test]
        public void Compensated_PerfectAimHits()
        {
            PositionHistory history = Crossing(3.5f, 60);
            ShotResult result = new LagCompensatedServer(history).Judge(AimAt(history, 0.78), 1.0);
            Assert.That(result.Hit, Is.True);
            Assert.That(result.Distance, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(result.Rewind, Is.EqualTo(0.22).Within(1e-9));
        }

        [Test]
        public void Compensated_DoesNotRewindPastTheLimit()
        {
            PositionHistory history = Crossing(3.5f, 60);
            ShotResult result = new LagCompensatedServer(history).Judge(AimAt(history, 0.5), 1.0);
            Assert.That(result.Rewind, Is.EqualTo(LagCompensatedServer.MaxRewind));
            Assert.That(result.Hit, Is.False);
        }

        [Test]
        public void Compensated_IgnoresATimeInTheFuture()
        {
            PositionHistory history = Crossing(3.5f, 60);
            ShotResult result = new LagCompensatedServer(history).Judge(AimAt(history, 5.0), 1.0);
            Assert.That(result.Rewind, Is.Zero);
        }

        [Test]
        public void History_InterpolatesAndForgetsOldSamples()
        {
            var history = new PositionHistory(1.0);
            history.Add(0.0, 0f);
            history.Add(1.0, 10f);
            Assert.That(history.Sample(0.25), Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(history.Sample(9), Is.EqualTo(10f));
            history.Add(1.5, 15f);
            Assert.That(history.Count, Is.EqualTo(2));
            Assert.That(history.Sample(0), Is.EqualTo(10f));
        }

        [Test]
        public void Target_TurnsAtTheEdges()
        {
            var target = new CrossingTarget();
            for (int i = 0; i < 600; i++)
            {
                target.Step(6f, Step);
                Assert.That(target.X, Is.InRange(-CrossingTarget.Edge, CrossingTarget.Edge));
            }
        }
    }
}
