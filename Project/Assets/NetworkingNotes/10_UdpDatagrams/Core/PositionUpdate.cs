namespace NetworkingNotes.D10_UdpDatagrams
{
    /// <summary>Where the vehicle was at one moment. A newer one replaces it completely.</summary>
    public readonly struct PositionUpdate
    {
        public readonly int Sequence;
        public readonly float SentAt, X, Z;

        public PositionUpdate(int sequence, float sentAt, float x, float z)
        {
            Sequence = sequence;
            SentAt = sentAt;
            X = x;
            Z = z;
        }

        public byte[] Encode() => new PacketWriter().Int(Sequence).Float(SentAt).Float(X).Float(Z).ToArray();

        public static PositionUpdate Decode(byte[] bytes)
        {
            var reader = new PacketReader(bytes);
            return new PositionUpdate(reader.Int(), reader.Float(), reader.Float(), reader.Float());
        }
    }
}
