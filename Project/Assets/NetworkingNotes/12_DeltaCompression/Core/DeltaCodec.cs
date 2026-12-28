using System.Collections.Generic;
using System.IO;

namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>
    /// Bytes of a delta: tick, baseline tick, number of crates, then index and position of each one.
    /// Without a baseline (tick -1) every crate is written.
    /// </summary>
    public static class DeltaCodec
    {
        public const int NoBaseline = -1;

        public static byte[] Write(Snapshot current, Snapshot baseline)
        {
            var changed = new List<int>();
            for (int i = 0; i < current.Count; i++)
                if (baseline == null || !current.Same(baseline, i)) changed.Add(i);

            PacketWriter writer = new PacketWriter().Int(current.Tick).Int(baseline?.Tick ?? NoBaseline)
                .Byte(checked((byte)changed.Count));
            foreach (int i in changed) writer.Byte((byte)i).Short(current.X[i]).Short(current.Z[i]);
            return writer.ToArray();
        }

        public static void ReadHeader(byte[] bytes, out int tick, out int baselineTick)
        {
            var reader = new PacketReader(bytes);
            tick = reader.Int();
            baselineTick = reader.Int();
        }

        /// <summary>A copy of the baseline with the changes applied. changed gets the crates in the packet.</summary>
        public static Snapshot Read(byte[] bytes, Snapshot baseline, List<int> changed = null)
        {
            var reader = new PacketReader(bytes);
            int tick = reader.Int();
            reader.Int();
            Snapshot result = baseline.Copy(tick);
            changed?.Clear();
            for (int left = reader.Byte(); left > 0; left--)
            {
                int i = reader.Byte();
                if (i >= result.Count) throw new InvalidDataException("No crate " + i);
                result.X[i] = reader.Short();
                result.Z[i] = reader.Short();
                changed?.Add(i);
            }
            return result;
        }
    }
}
