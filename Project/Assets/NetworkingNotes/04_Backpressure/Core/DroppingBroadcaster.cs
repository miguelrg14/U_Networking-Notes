namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>Bounded queues: when one is full, the oldest state makes room for the newest.</summary>
    public sealed class DroppingBroadcaster : IBroadcaster
    {
        private readonly SendQueue<StateUpdate>[] queues;

        public DroppingBroadcaster(int clients, int limit)
        {
            queues = new SendQueue<StateUpdate>[clients];
            for (int i = 0; i < clients; i++) queues[i] = new SendQueue<StateUpdate>(limit);
        }

        public int Dropped { get; private set; }

        public void Broadcast(StateUpdate update)
        {
            foreach (SendQueue<StateUpdate> queue in queues)
            {
                if (queue.TryEnqueue(update)) continue;
                // Full: the oldest state is useless once a newer one exists
                queue.TryDequeue(out _);
                Dropped++;
                queue.TryEnqueue(update);
            }
        }

        public bool TryRead(int client, out StateUpdate update) => queues[client].TryDequeue(out update);

        public int Waiting(int client) => queues[client].Count;
    }
}
