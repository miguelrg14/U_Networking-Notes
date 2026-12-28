using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Puts messages back together from a stream: each one travels after its length, in 4 bytes.</summary>
    public sealed class MessageFramer
    {
        public const int HeaderSize = 4;

        private readonly int maxLength;
        private readonly List<byte> pending = new List<byte>();

        public MessageFramer(int maxLength) => this.maxLength = maxLength;

        /// <summary>Bytes of a message that is not complete yet.</summary>
        public int Pending => pending.Count;

        public static byte[] Frame(ReadOnlySpan<byte> message)
        {
            var frame = new byte[HeaderSize + message.Length];
            BinaryPrimitives.WriteInt32BigEndian(frame, message.Length);
            message.CopyTo(frame.AsSpan(HeaderSize));
            return frame;
        }

        public void Append(ReadOnlySpan<byte> received)
        {
            foreach (byte value in received) pending.Add(value);
        }

        /// <summary>Call until it returns false: one read can bring several messages.</summary>
        public bool TryRead(out byte[] message)
        {
            message = null;
            if (pending.Count < HeaderSize) return false;
            int length = pending[0] << 24 | pending[1] << 16 | pending[2] << 8 | pending[3];
            // The length comes from the other side: without a limit it could ask for all the memory
            if (length < 0 || length > maxLength) throw new InvalidDataException("Bad message length: " + length);
            if (pending.Count < HeaderSize + length) return false;
            message = pending.GetRange(HeaderSize, length).ToArray();
            pending.RemoveRange(0, HeaderSize + length);
            return true;
        }
    }
}
