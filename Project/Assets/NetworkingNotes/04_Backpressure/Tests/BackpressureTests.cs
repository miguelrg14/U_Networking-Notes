using NUnit.Framework;

namespace NetworkingNotes.D04_Backpressure
{
    public class BackpressureTests
    {
        private static BroadcastSimulation Run(IBroadcaster broadcaster, int seconds)
        {
            var simulation = new BroadcastSimulation(broadcaster);
            for (int i = 0; i < seconds * BroadcastSimulation.StepsPerSecond; i++) simulation.Step();
            return simulation;
        }

        [Test]
        public void SendQueue_RefusesWhenFull_AndKeepsTheOrder()
        {
            var queue = new SendQueue<int>(2);
            Assert.That(queue.TryEnqueue(1), Is.True);
            Assert.That(queue.TryEnqueue(2), Is.True);
            Assert.That(queue.TryEnqueue(3), Is.False);
            Assert.That(queue.Count, Is.EqualTo(2));

            Assert.That(queue.TryDequeue(out int first), Is.True);
            Assert.That(first, Is.EqualTo(1));
            Assert.That(queue.TryEnqueue(3), Is.True);
            queue.TryDequeue(out int second);
            queue.TryDequeue(out int third);
            Assert.That(new[] { second, third }, Is.EqualTo(new[] { 2, 3 }));
            Assert.That(queue.TryDequeue(out _), Is.False);
        }

        [Test]
        public void Naive_SlowClientQueueAndAgeGrowWithoutEnd()
        {
            BroadcastSimulation early = Run(new NaiveBroadcaster(4), 10);
            BroadcastSimulation late = Run(new NaiveBroadcaster(4), 30);

            Assert.That(early.Waiting(0), Is.GreaterThan(100));
            Assert.That(late.Waiting(0), Is.GreaterThan(early.Waiting(0) * 2));
            Assert.That(late.Age(0), Is.GreaterThan(early.Age(0) * 2));
        }

        [Test]
        public void Dropping_QueueStaysWithinTheLimit_AndTheDataStaysFresh()
        {
            var broadcaster = new DroppingBroadcaster(4, 6);
            BroadcastSimulation simulation = Run(broadcaster, 30);

            Assert.That(simulation.Waiting(0), Is.LessThanOrEqualTo(6));
            Assert.That(simulation.Age(0), Is.LessThan(1.5));
            Assert.That(broadcaster.Dropped, Is.GreaterThan(300));
        }

        [Test]
        public void Dropping_KeepsTheNewestUpdates()
        {
            var broadcaster = new DroppingBroadcaster(1, 3);
            for (int i = 1; i <= 10; i++) broadcaster.Broadcast(new StateUpdate(i, 0));

            for (int expected = 8; expected <= 10; expected++)
            {
                Assert.That(broadcaster.TryRead(0, out StateUpdate update), Is.True);
                Assert.That(update.Number, Is.EqualTo(expected));
            }
            Assert.That(broadcaster.Dropped, Is.EqualTo(7));
        }

        [Test]
        public void FastClients_AreNotHurtInEitherMode()
        {
            var dropping = new DroppingBroadcaster(4, 6);
            foreach (IBroadcaster broadcaster in new IBroadcaster[] { new NaiveBroadcaster(4), dropping })
            {
                BroadcastSimulation simulation = Run(broadcaster, 10);
                for (int i = 1; i < BroadcastSimulation.Clients; i++)
                {
                    Assert.That(simulation.Waiting(i), Is.Zero);
                    Assert.That(simulation.Age(i), Is.LessThan(0.1));
                }
            }
        }
    }
}
