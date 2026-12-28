using System.Collections.Generic;
using NetworkingNotes.D04_Backpressure;

namespace NetworkingNotes.D09_GracefulShutdown
{
    /// <summary>
    /// The work a server holds in memory: orders in progress, and confirmations that wait to be sent.
    /// The cost of the work and of saving it is simulated as a time.
    /// </summary>
    public sealed class OrderDesk
    {
        private const double SendEvery = 0.4;

        private readonly List<Order> working = new List<Order>();
        private readonly SendQueue<Order>[] outbox;
        private readonly double[] sendAt;

        public OrderDesk(int clients)
        {
            outbox = new SendQueue<Order>[clients];
            sendAt = new double[clients];
            for (int i = 0; i < clients; i++) outbox[i] = new SendQueue<Order>(32);
        }

        public int Clients => outbox.Length;

        /// <summary>A client that reads nothing, or -1.</summary>
        public int StuckClient { get; set; } = -1;

        public IReadOnlyList<Order> Working => working;
        public int Saved { get; private set; }

        public int Unsent(int client) => outbox[client].Count;

        public int Unsent()
        {
            int total = 0;
            foreach (SendQueue<Order> queue in outbox) total += queue.Count;
            return total;
        }

        public void Accept(int client, double now, double work) => working.Add(new Order(client, now, now + work));

        /// <summary>Saves the finished orders and sends what each client can take. Adds to sentTo one entry per message.</summary>
        public void Update(double now, List<int> sentTo)
        {
            for (int i = 0; i < working.Count; i++)
            {
                Order order = working[i];
                if (order.DoneAt > now) continue;
                working.RemoveAt(i--);
                Saved++;
                // Full queue: the order is saved anyway, so the client can ask for it later
                outbox[order.Client].TryEnqueue(order);
            }
            for (int i = 0; i < outbox.Length; i++)
            {
                if (i == StuckClient || now < sendAt[i] || !outbox[i].TryDequeue(out _)) continue;
                sendAt[i] = now + SendEvery;
                sentTo.Add(i);
            }
        }
    }
}
