using System.Collections.Generic;

namespace NetworkingNotes.D09_GracefulShutdown
{
    /// <summary>
    /// Stops in order: no new orders, tell the clients, finish the work, flush the queues, close.
    /// A deadline closes it anyway, so that one stuck client cannot keep it open for ever.
    /// </summary>
    public sealed class GracefulServer
    {
        private readonly OrderDesk desk;
        private readonly double deadline;
        private double stoppingSince;

        public GracefulServer(OrderDesk desk, double deadline)
        {
            this.desk = desk;
            this.deadline = deadline;
        }

        public ShutdownPhase Phase { get; private set; }
        public int LostOrders { get; private set; }
        public int UnsentReplies { get; private set; }
        public double ClosedAfter { get; private set; }
        public bool DeadlinePassed { get; private set; }

        public double TimeLeft(double now) => deadline - (now - stoppingSince);

        public bool Accept(int client, double now, double work)
        {
            if (Phase != ShutdownPhase.Running) return false;
            desk.Accept(client, now, work);
            return true;
        }

        /// <summary>Stops accepting and adds to warn every client that must be told.</summary>
        public void BeginShutdown(double now, List<int> warn)
        {
            if (Phase != ShutdownPhase.Running) return;
            Phase = ShutdownPhase.Finishing;
            stoppingSince = now;
            for (int i = 0; i < desk.Clients; i++) warn.Add(i);
        }

        public void Update(double now, List<int> sentTo)
        {
            if (Phase == ShutdownPhase.Closed) return;
            desk.Update(now, sentTo);
            if (Phase == ShutdownPhase.Running) return;
            if (Phase == ShutdownPhase.Finishing && desk.Working.Count == 0) Phase = ShutdownPhase.Flushing;
            bool done = Phase == ShutdownPhase.Flushing && desk.Unsent() == 0;
            if (!done && TimeLeft(now) > 0) return;
            DeadlinePassed = !done;
            LostOrders = desk.Working.Count;
            UnsentReplies = desk.Unsent();
            ClosedAfter = now - stoppingSince;
            Phase = ShutdownPhase.Closed;
        }
    }
}
