using System;
using NUnit.Framework;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    public class ExponentialBackoffTests
    {
        private static (ReconnectStorm storm, int peak) Run(bool backoff, double downtime, bool jitter = true)
        {
            var storm = new ReconnectStorm(backoff, jitter);
            storm.Restart(downtime);
            int peak = 0;
            // The first try of everybody is close together in any case, so the peak is counted after it
            while (storm.RecoveredAfter == null && storm.Now < 600)
            {
                storm.Advance();
                if (storm.Now > storm.Server.UpAt + 1) peak = Math.Max(peak, storm.TriesPerSecond);
            }
            TestContext.WriteLine($"backoff {backoff} jitter {jitter} down {downtime}: after {storm.RecoveredAfter} tries {storm.Tries} refused {storm.Refused} peak {peak}");
            return (storm, peak);
        }

        [Test]
        public void Delays_DoubleUpToTheLongest_WithinTheirRandomHalf_AndReset()
        {
            var backoff = new ReconnectBackoff(1, 8, new Random(1));
            foreach (double limit in new[] { 1.0, 2, 4, 8, 8 })
                Assert.That(backoff.NextDelay(), Is.InRange(limit / 2, limit));
            backoff.Reset();
            Assert.That(backoff.NextDelay(), Is.InRange(0.5, 1));
            Assert.That(new ReconnectBackoff(1, 8, new NoJitter()).NextDelay(), Is.EqualTo(1));
        }

        [Test]
        public void Door_LosesPlaces_WhenTooManyTryAtOnce()
        {
            var server = new RestartingServer();
            Assert.That(server.Accepts(3, 0), Is.EqualTo(3));
            Assert.That(server.Accepts(12, 0), Is.EqualTo(5));
            Assert.That(server.Accepts(60, 0), Is.EqualTo(1));
            server.Restart(2, 0);
            Assert.That(server.Accepts(3, 1), Is.Zero);
        }

        [Test]
        public void NaiveClients_ArriveAllAtOnce_InWaves()
        {
            var storm = new ReconnectStorm(false);
            storm.Restart(4);
            int waves = 0, last = 0;
            for (int i = 0; i < 200; i++)
            {
                storm.Advance();
                if (storm.TriesPerSecond == ReconnectStorm.ClientCount && last == 0) waves++;
                last = storm.TriesPerSecond;
            }
            Assert.That(waves, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Backoff_BringsEveryoneBackSooner_WithFarFewerTries()
        {
            foreach (double downtime in new[] { 1.0, 4, 10 })
            {
                (ReconnectStorm naive, int naivePeak) = Run(false, downtime);
                (ReconnectStorm backoff, int peak) = Run(true, downtime);
                Assert.That(backoff.RecoveredAfter, Is.LessThan(naive.RecoveredAfter), "downtime " + downtime);
                Assert.That(backoff.Tries * 2, Is.LessThan(naive.Tries), "downtime " + downtime);
                Assert.That(peak, Is.LessThan(naivePeak));
            }
        }

        [Test]
        public void WithoutJitter_TheWavesStayTogether()
        {
            (ReconnectStorm together, int togetherPeak) = Run(true, 4, false);
            (ReconnectStorm spread, int spreadPeak) = Run(true, 4);
            Assert.That(togetherPeak, Is.GreaterThan(spreadPeak));
            Assert.That(spread.RecoveredAfter, Is.LessThan(together.RecoveredAfter));
        }
    }
}
