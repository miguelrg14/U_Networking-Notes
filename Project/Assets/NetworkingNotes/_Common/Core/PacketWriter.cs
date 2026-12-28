using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;

namespace NetworkingNotes
{
    /// <summary>Writes a message as bytes, big endian on every computer.</summary>
    public sealed class PacketWriter
    {
        private readonly List<byte> bytes = new List<byte>();

        public int Length => bytes.Count;

        public PacketWriter Byte(byte value)
        {
            bytes.Add(value);
            return this;
        }

        public PacketWriter Short(short value) => Byte((byte)(value >> 8)).Byte((byte)value);

        public PacketWriter Int(int value) => Short((short)(value >> 16)).Short((short)value);

        public PacketWriter Float(float value) => Int(BitConverter.SingleToInt32Bits(value));

        /// <summary>UTF-8 with its length in one byte, so at most 255 bytes.</summary>
        public PacketWriter Text(string value)
        {
            byte[] text = Encoding.UTF8.GetBytes(value);
            if (text.Length > byte.MaxValue) throw new ArgumentException("Text longer than 255 bytes", nameof(value));
            Byte((byte)text.Length);
            bytes.AddRange(text);
            return this;
        }

        public byte[] ToArray() => bytes.ToArray();
    }

    /// <summary>Reads what PacketWriter wrote. Bytes from the network can be wrong: that is an InvalidDataException.</summary>
    public sealed class PacketReader
    {
        private readonly byte[] bytes;
        private int at;

        public PacketReader(byte[] bytes) => this.bytes = bytes;

        public int Remaining => bytes.Length - at;

        public byte Byte() => Take(1)[0];

        public short Short() => BinaryPrimitives.ReadInt16BigEndian(Take(2));

        public int Int() => BinaryPrimitives.ReadInt32BigEndian(Take(4));

        public float Float() => BitConverter.Int32BitsToSingle(Int());

        public string Text() => Encoding.UTF8.GetString(Take(Byte()));

        private ReadOnlySpan<byte> Take(int count)
        {
            if (Remaining < count) throw new System.IO.InvalidDataException("The message ends too early");
            var part = new ReadOnlySpan<byte>(bytes, at, count);
            at += count;
            return part;
        }
    }
}
