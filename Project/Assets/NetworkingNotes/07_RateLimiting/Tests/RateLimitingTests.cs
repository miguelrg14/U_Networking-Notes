using System.Collections.Generic;
using NUnit.Framework;

namespace NetworkingNotes.D07_RateLimiting
{
    public class RateLimitingTests
    {
        private const double Step = 0.02;

        private int goodSent, goodServed, floodRefused;
        private double worstGoodWait;

        private void Run(bool limited, double seconds)
        {
            var traffic = new Traffic(7);
            var inbox = new Inbox(30, 10);
            var naive = new NaiveServer(inbox);
            var server = new RateLimitedServer(inbox, Traffic.Clients, 5, 2, 0);
            var sent = new List<(int Client, bool Burst)>();
            var served = new List<Request>();
            goodSent = goodServed = floodRefused = 0;
            worstGoodWait = 0;
            for (int step = 1; step * Step <= seconds; step++)
            {
                double now = step * Step;
                sent.Clear();
                traffic.Step(Step, sent);
                foreach ((int client, bool _) in sent)
                {
                    Arrival arrival = limited ? server.Receive(client, now) : naive.Receive(client, now);
                    if (client != Traffic.Flooder) goodSent++;
                    else if (arrival == Arrival.Refused) floodRefused++;
                }
                served.Clear();
                inbox.Serve(Step, served);
                foreach (Request request in served)
                {
                    if (request.Client == Traffic.Flooder) continue;
                    goodServed++;
                    worstGoodWait = System.Math.Max(worstGoodWait, now - request.ArrivedAt);
                }
            }
        }

        [Test]
        public void Naive_FloodMakesGoodPlayersWaitAndLoseRequests()
        {
            Run(false, 10);

            Assert.That(worstGoodWait, Is.GreaterThan(2));
            Assert.That(goodServed, Is.LessThan(goodSent / 2));
        }

        [Test]
        public void Limited_GoodPlayersAreServedSoonAndFloodIsRefused()
        {
            Run(true, 10);

            Assert.That(worstGoodWait, Is.LessThan(0.6));
            Assert.That(goodServed, Is.GreaterThanOrEqualTo(goodSent - 3));
            // 300 sent; at most 5 saved tokens and 2 more each second get in
            Assert.That(floodRefused, Is.InRange(270, 280));
        }

        [Test]
        public void ShortBurstPasses_LongOneDoesNot()
        {
            var server = new RateLimitedServer(new Inbox(30, 10), 1, 5, 2, 0);

            for (int i = 0; i < 5; i++) Assert.That(server.Receive(0, 1), Is.EqualTo(Arrival.Queued));
            Assert.That(server.Receive(0, 1), Is.EqualTo(Arrival.Refused));
            Assert.That(server.Receive(0, 1.5), Is.EqualTo(Arrival.Queued));
        }

        [Test]
        public void QuietTime_DoesNotSaveMoreThanTheCapacity()
        {
            var bucket = new TokenBucket(5, 2, 0);

            Assert.That(bucket.Tokens(100), Is.EqualTo(5));
        }

        [Test]
        public void SetRate_GivesNoFreeTokens()
        {
            var server = new RateLimitedServer(new Inbox(30, 10), 1, 5, 2, 0);
            for (int i = 0; i < 5; i++) server.Receive(0, 0);

            server.SetRate(4, 0);

            Assert.That(server.Tokens(0, 0), Is.LessThan(1));
            Assert.That(server.Tokens(0, 0.5), Is.EqualTo(2).Within(0.001));
        }

        [Test]
        public void Inbox_ServesOldestFirstAtItsRate_AndDropsWhenFull()
        {
            var inbox = new Inbox(2, 10);
            var server = new NaiveServer(inbox);
            server.Receive(3, 0);
            server.Receive(4, 0);
            Assert.That(server.Receive(1, 0), Is.EqualTo(Arrival.Dropped));
            var served = new List<Request>();

            inbox.Serve(0.1, served);

            Assert.That(served.Count, Is.EqualTo(1));
            Assert.That(served[0].Client, Is.EqualTo(3));
        }
    }
}
