using System.Collections.Generic;

namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>Client side: keeps recent snapshots, because the next delta may start from any of them.</summary>
    public sealed class DeltaDecoder
    {
        private readonly int count;
        private readonly Dictionary<int, Snapshot> received = new Dictionary<int, Snapshot>();
        private readonly List<int> changed = new List<int>();

        public DeltaDecoder(int count) => this.count = count;

        public Snapshot Latest { get; private set; }

        /// <summary>The crates that travelled in the last packet applied.</summary>
        public IReadOnlyList<int> Changed => changed;

        /// <summary>False for a late packet or one whose baseline is missing: do not acknowledge it.</summary>
        public bool Decode(byte[] packet)
        {
            DeltaCodec.ReadHeader(packet, out int tick, out int baselineTick);
            if (Latest != null && tick <= Latest.Tick) return false;
            Snapshot baseline;
            if (baselineTick == DeltaCodec.NoBaseline) baseline = new Snapshot(tick, count);
            else if (!received.TryGetValue(baselineTick, out baseline)) return false;

            Latest = DeltaCodec.Read(packet, baseline, changed);
            received[tick] = Latest;
            for (int old = tick - DeltaEncoder.MaxAge - 1; old >= 0 && received.Count > DeltaEncoder.MaxAge + 1; old--)
                received.Remove(old);
            return true;
        }
    }
}
