using System.Collections.Generic;
using System.Text;

namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Turns what each read brings into commands, with or without framing.</summary>
    public sealed class CommandServer
    {
        public const int MaxLength = 64;

        private readonly MessageFramer framer;
        private readonly NaiveReader naive;

        public CommandServer(bool framed)
        {
            if (framed) framer = new MessageFramer(MaxLength);
            else naive = new NaiveReader();
        }

        /// <summary>Bytes kept for a message that is not complete yet.</summary>
        public int Pending => framer?.Pending ?? 0;

        /// <summary>Throws InvalidDataException on an impossible length: the connection must be closed.</summary>
        public List<string> Receive(byte[] received)
        {
            var messages = new List<string>();
            if (framer == null)
            {
                messages.Add(Encoding.UTF8.GetString(naive.Read(received)));
                return messages;
            }
            framer.Append(received);
            while (framer.TryRead(out byte[] message)) messages.Add(Encoding.UTF8.GetString(message));
            return messages;
        }
    }
}
