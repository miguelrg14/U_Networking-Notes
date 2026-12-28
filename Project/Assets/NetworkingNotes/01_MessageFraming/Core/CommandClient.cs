using System;
using System.Collections.Generic;
using System.Text;

namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Writes commands into a send buffer. The buffer leaves in segments that ignore where a command ends.</summary>
    public sealed class CommandClient
    {
        private static readonly string[] commands = { "MOVE 3", "FIRE", "JUMP", "SAY hi", "MOVE 7", "DUCK" };

        private readonly Random random = new Random(7);
        private readonly List<byte> buffer = new List<byte>();
        private readonly List<ByteTag> tags = new List<ByteTag>();
        private readonly bool framed;

        public CommandClient(bool framed) => this.framed = framed;

        public List<string> Sent { get; } = new List<string>();

        public void SendNext()
        {
            string command = commands[random.Next(commands.Length)];
            byte[] payload = Encoding.UTF8.GetBytes(command);
            byte[] bytes = framed ? MessageFramer.Frame(payload) : payload;
            int header = bytes.Length - payload.Length;
            for (int i = 0; i < bytes.Length; i++) tags.Add(new ByteTag(Sent.Count, i < header));
            buffer.AddRange(bytes);
            Sent.Add(command);
        }

        /// <summary>A header that announces about 2 GB, as a broken or hostile program could send.</summary>
        public void SendHostileLength()
        {
            buffer.AddRange(new byte[] { 0x7F, 0xFF, 0xFF, 0xFF });
            for (int i = 0; i < MessageFramer.HeaderSize; i++) tags.Add(new ByteTag(-1, true));
        }

        /// <summary>Moves up to one segment of the buffer into the stream. Returns the tags of those bytes.</summary>
        public List<ByteTag> Flush(SimulatedStream stream, int segmentSize, double now)
        {
            int count = Math.Min(segmentSize, buffer.Count);
            List<ByteTag> leaving = tags.GetRange(0, count);
            if (count == 0) return leaving;
            stream.Write(buffer.GetRange(0, count).ToArray(), now);
            buffer.RemoveRange(0, count);
            tags.RemoveRange(0, count);
            return leaving;
        }
    }
}
