namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>The whole world in every packet.</summary>
    public static class NaiveSnapshots
    {
        public static byte[] Write(Snapshot snapshot)
        {
            PacketWriter writer = new PacketWriter().Int(snapshot.Tick);
            for (int i = 0; i < snapshot.Count; i++) writer.Short(snapshot.X[i]).Short(snapshot.Z[i]);
            return writer.ToArray();
        }

        public static Snapshot Read(byte[] bytes)
        {
            var reader = new PacketReader(bytes);
            int tick = reader.Int();
            var snapshot = new Snapshot(tick, reader.Remaining / 4);
            for (int i = 0; i < snapshot.Count; i++)
            {
                snapshot.X[i] = reader.Short();
                snapshot.Z[i] = reader.Short();
            }
            return snapshot;
        }
    }
}
