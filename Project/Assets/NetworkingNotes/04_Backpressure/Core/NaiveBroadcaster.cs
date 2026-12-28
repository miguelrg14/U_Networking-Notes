using System.Collections.Generic;

namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>Queues without a limit: a slow client makes its queue grow for ever.</summary>
    public sealed class NaiveBroadcaster : IBroadcaster
    {
        private readonly Queue<StateUpdate>[] queues;

        public NaiveBroadcaster(int clients)
        {
            queues = new Queue<StateUpdate>[clients];
            for (int i = 0; i < clients; i++) queues[i] = new Queue<StateUpdate>();
        }

        public void Broadcast(StateUpdate update)
        {
            foreach (Queue<StateUpdate> queue in queues) queue.Enqueue(update);
        }

        public bool TryRead(int client, out StateUpdate update) => queues[client].TryDequeue(out update);

        public int Waiting(int client) => queues[client].Count;
    }
}
