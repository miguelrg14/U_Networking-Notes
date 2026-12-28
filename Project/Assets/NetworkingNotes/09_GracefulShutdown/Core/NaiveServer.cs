using System.Collections.Generic;

namespace NetworkingNotes.D09_GracefulShutdown
{
    /// <summary>To update, the process is killed: what was only in memory is gone, and nobody is told.</summary>
    public sealed class NaiveServer
    {
        private readonly OrderDesk desk;

        public NaiveServer(OrderDesk desk) => this.desk = desk;

        public bool Running { get; private set; } = true;
        public int LostOrders { get; private set; }
        public int UnsentReplies { get; private set; }

        public bool Accept(int client, double now, double work)
        {
            if (!Running) return false;
            desk.Accept(client, now, work);
            return true;
        }

        public void Update(double now, List<int> sentTo)
        {
            if (Running) desk.Update(now, sentTo);
        }

        public void Kill()
        {
            if (!Running) return;
            Running = false;
            LostOrders = desk.Working.Count;
            UnsentReplies = desk.Unsent();
        }
    }
}
