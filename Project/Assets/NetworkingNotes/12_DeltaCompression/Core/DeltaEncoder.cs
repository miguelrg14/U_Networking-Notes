using System.Collections.Generic;

namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>Server side: writes what changed since the last snapshot that the client confirmed.</summary>
    public sealed class DeltaEncoder
    {
        /// <summary>Ticks a snapshot stays usable as baseline, on both sides.</summary>
        public const int MaxAge = 32;

        private readonly Queue<Snapshot> sent = new Queue<Snapshot>();

        /// <summary>The last snapshot that the client is known to have. Null before the first ack.</summary>
        public Snapshot Baseline { get; private set; }

        public byte[] Encode(Snapshot current)
        {
            sent.Enqueue(current);
            while (sent.Peek().Tick < current.Tick - MaxAge) sent.Dequeue();
            // Too old: the client may have dropped it, so send everything
            bool usable = Baseline != null && current.Tick - Baseline.Tick <= MaxAge;
            return DeltaCodec.Write(current, usable ? Baseline : null);
        }

        public void Acknowledge(int tick)
        {
            if (Baseline != null && tick <= Baseline.Tick) return;
            foreach (Snapshot snapshot in sent)
                if (snapshot.Tick == tick) Baseline = snapshot;
        }
    }
}
