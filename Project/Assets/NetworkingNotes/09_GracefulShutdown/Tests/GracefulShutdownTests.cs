using System.Collections.Generic;
using NUnit.Framework;

namespace NetworkingNotes.D09_GracefulShutdown
{
    public class GracefulShutdownTests
    {
        private static readonly List<int> sent = new List<int>();

        private static OrderDesk Desk() => new OrderDesk(3);

        private static void Run(GracefulServer server, double from, double to)
        {
            for (int step = (int)(from * 50) + 1; step <= (int)(to * 50); step++) server.Update(step * 0.02, sent);
        }

        [Test]
        public void Naive_KillLosesPaidOrdersAndUnsentReplies()
        {
            OrderDesk desk = Desk();
            var server = new NaiveServer(desk);
            server.Accept(0, 0, 1);
            server.Accept(0, 0, 1);
            server.Accept(1, 0, 5);
            server.Update(1, sent);

            server.Kill();
            server.Update(10, sent);

            Assert.That(server.LostOrders, Is.EqualTo(1));
            Assert.That(server.UnsentReplies, Is.EqualTo(1));
            Assert.That(desk.Saved, Is.EqualTo(2));
            Assert.That(server.Accept(2, 10, 1), Is.False);
        }

        [Test]
        public void Graceful_SavesAndSendsEverythingThenCloses()
        {
            OrderDesk desk = Desk();
            var server = new GracefulServer(desk, 6);
            server.Accept(0, 0, 2);
            server.Accept(0, 0, 2);
            server.Accept(1, 0, 3);
            var warn = new List<int>();

            server.BeginShutdown(0.5, warn);
            Run(server, 0.5, 8);

            Assert.That(warn, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(server.Phase, Is.EqualTo(ShutdownPhase.Closed));
            Assert.That(desk.Saved, Is.EqualTo(3));
            Assert.That(server.LostOrders + server.UnsentReplies, Is.Zero);
            Assert.That(server.ClosedAfter, Is.LessThan(3));
            Assert.That(server.DeadlinePassed, Is.False);
        }

        [Test]
        public void Graceful_RefusesNewOrdersOnceItStops()
        {
            var server = new GracefulServer(Desk(), 6);

            server.BeginShutdown(0, new List<int>());

            Assert.That(server.Accept(0, 0, 1), Is.False);
        }

        [Test]
        public void StuckClient_TheDeadlineClosesTheServer()
        {
            OrderDesk desk = Desk();
            desk.StuckClient = 2;
            var server = new GracefulServer(desk, 6);
            server.Accept(2, 0, 1);
            server.BeginShutdown(0, new List<int>());

            Run(server, 0, 5.9);
            Assert.That(server.Phase, Is.EqualTo(ShutdownPhase.Flushing));
            Run(server, 5.9, 6.1);

            Assert.That(server.Phase, Is.EqualTo(ShutdownPhase.Closed));
            Assert.That(server.DeadlinePassed, Is.True);
            Assert.That(server.UnsentReplies, Is.EqualTo(1));
            Assert.That(desk.Saved, Is.EqualTo(1));
        }

        [Test]
        public void WorkLongerThanTheDeadline_IsLostAndCounted()
        {
            var server = new GracefulServer(Desk(), 6);
            server.Accept(0, 0, 8);
            server.BeginShutdown(0, new List<int>());

            Run(server, 0, 7);

            Assert.That(server.LostOrders, Is.EqualTo(1));
            Assert.That(server.DeadlinePassed, Is.True);
        }

        [Test]
        public void Desk_SendsOneMessageAtATimeToEachClient()
        {
            OrderDesk desk = Desk();
            desk.Accept(0, 0, 0);
            desk.Accept(0, 0, 0);
            var to = new List<int>();

            desk.Update(1, to);
            desk.Update(1.1, to);

            Assert.That(to.Count, Is.EqualTo(1));
            Assert.That(desk.Unsent(0), Is.EqualTo(1));
        }
    }
}
