using NUnit.Framework;

namespace NetworkingNotes.D05_AsyncIO
{
    public class AsyncIOTests
    {
        private const double Step = 1.0 / 60;

        private static void Run(Server server, ClientLoad load, double seconds)
        {
            for (int i = 0; i * Step < seconds; i++)
            {
                load?.Send(i * Step, server);
                server.Step(Step);
            }
        }

        [Test]
        public void Naive_ThreadIsBlockedDuringTheWait()
        {
            var server = new NaiveThreadPoolServer(2);
            for (int i = 1; i <= 3; i++) server.Add(new Request(i));

            Run(server, null, 0.5);

            Assert.That(server.Blocked, Is.EqualTo(2));
            Assert.That(server.Queued, Is.EqualTo(1));
            Assert.That(server.Away, Is.Empty);
        }

        [Test]
        public void Async_ThreadIsGivenBackDuringTheWait()
        {
            var server = new AsyncServer(2);
            for (int i = 1; i <= 3; i++) server.Add(new Request(i));

            Run(server, null, 0.5);

            Assert.That(server.Blocked, Is.Zero);
            Assert.That(server.Queued, Is.Zero);
            Assert.That(server.Away.Count, Is.EqualTo(3));
            Run(server, null, 3);
            Assert.That(server.Served, Is.EqualTo(3));
        }

        [Test]
        public void Naive_QueueGrowsUnderTheSameLoadThatAsyncHandles()
        {
            var naive = new NaiveThreadPoolServer(4);
            var async = new AsyncServer(4);
            Run(naive, new ClientLoad(16, 5), 40);
            Run(async, new ClientLoad(16, 5), 40);

            Assert.That(naive.Queued, Is.GreaterThan(30));
            Assert.That(async.Queued, Is.LessThan(4));
            Assert.That(async.Served, Is.GreaterThan(naive.Served * 3 / 2));
        }

        [Test]
        public void Async_DoesNotMakeCpuWorkFaster()
        {
            var naive = new NaiveThreadPoolServer(2);
            var async = new AsyncServer(2);
            foreach (Server server in new Server[] { naive, async })
            {
                server.WaitSeconds = 0;
                for (int i = 1; i <= 40; i++) server.Add(new Request(i));
                Run(server, null, 3);
            }

            Assert.That(async.Served, Is.LessThanOrEqualTo(naive.Served + 2));
            Assert.That(async.Served, Is.LessThan(40));
        }

        [Test]
        public void Work_CountsOnlyCpuTime()
        {
            var server = new NaiveThreadPoolServer(1);
            server.Add(new Request(1));

            Run(server, null, 3);

            Assert.That(server.Served, Is.EqualTo(1));
            Assert.That(server.Work, Is.EqualTo(2 * Server.CpuSeconds / 3).Within(0.02));
        }
    }
}
