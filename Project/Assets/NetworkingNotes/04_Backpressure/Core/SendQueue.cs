using System.Collections.Generic;

namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>Messages that wait for a slow client. It has a limit, and says no when it is full.</summary>
    public sealed class SendQueue<T>
    {
        private readonly Queue<T> waiting = new Queue<T>();

        public SendQueue(int capacity) => Capacity = capacity;

        public int Capacity { get; }
        public int Count => waiting.Count;

        /// <summary>False when full: the caller must decide, to drop the message or the client.</summary>
        public bool TryEnqueue(T message)
        {
            if (waiting.Count >= Capacity) return false;
            waiting.Enqueue(message);
            return true;
        }

        public bool TryDequeue(out T message) => waiting.TryDequeue(out message);
    }
}
