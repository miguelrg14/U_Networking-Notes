using System.IO;

namespace NetworkingNotes.D11_ReliableUdp
{
    /// <summary>What travels: a numbered message, or the acknowledgement of one number.</summary>
    public readonly struct ReliablePacket
    {
        private const byte DataKind = 0, AckKind = 1;

        public readonly bool IsAck;
        public readonly int Sequence;
        public readonly byte[] Payload;

        private ReliablePacket(bool isAck, int sequence, byte[] payload)
        {
            IsAck = isAck;
            Sequence = sequence;
            Payload = payload;
        }

        public static byte[] Data(int sequence, byte[] payload)
        {
            PacketWriter writer = new PacketWriter().Byte(DataKind).Int(sequence);
            foreach (byte value in payload) writer.Byte(value);
            return writer.ToArray();
        }

        public static byte[] Ack(int sequence) => new PacketWriter().Byte(AckKind).Int(sequence).ToArray();

        public static ReliablePacket Decode(byte[] bytes)
        {
            var reader = new PacketReader(bytes);
            byte kind = reader.Byte();
            if (kind != DataKind && kind != AckKind) throw new InvalidDataException("Unknown packet kind: " + kind);
            int sequence = reader.Int();
            var payload = new byte[reader.Remaining];
            for (int i = 0; i < payload.Length; i++) payload[i] = reader.Byte();
            return new ReliablePacket(kind == AckKind, sequence, payload);
        }
    }
}
