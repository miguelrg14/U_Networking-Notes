using System;
using System.Collections.Generic;
using System.IO;

namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>A client, a stream and a server, advanced in fixed steps.</summary>
    public sealed class FramingRun
    {
        public const double Step = 0.05, SendEvery = 0.8, SegmentEvery = 0.2, Latency = 1.6;

        private readonly bool framed;
        private readonly HashSet<int> matched = new HashSet<int>();
        private int steps, nextSend, nextSegment, nextRead;

        public FramingRun(bool framed)
        {
            this.framed = framed;
            Client = new CommandClient(framed);
            Connect();
        }

        public CommandClient Client { get; }
        public CommandServer Server { get; private set; }
        public SimulatedStream Stream { get; private set; }

        public int SegmentSize { get; set; } = 6;
        public double ReadEvery { get; set; } = 0.6;
        public double Now => steps * Step;

        /// <summary>Tags of the bytes in Stream.Waiting, in the same order.</summary>
        public List<ByteTag> Unread { get; } = new List<ByteTag>();

        /// <summary>Tags of the bytes the server holds: the last read, or what waits for the rest of a message.</summary>
        public List<ByteTag> Tray { get; } = new List<ByteTag>();

        public List<ReadResult> Results { get; } = new List<ReadResult>();
        public int Good { get; private set; }
        public int Broken { get; private set; }
        public int Refused { get; private set; }
        public int Reads { get; private set; }

        public void Advance()
        {
            steps++;
            // Counted in steps, so that no rounding moves an event to another frame
            if (steps >= nextSend)
            {
                Client.SendNext();
                nextSend = steps + Steps(SendEvery);
            }
            if (steps >= nextSegment)
            {
                Unread.AddRange(Client.Flush(Stream, SegmentSize, Now));
                nextSegment = steps + Steps(SegmentEvery);
            }
            if (steps < nextRead) return;
            nextRead = steps + Steps(ReadEvery);
            Read();
        }

        private static int Steps(double seconds) => Math.Max(1, (int)Math.Round(seconds / Step));

        private void Connect()
        {
            Stream = new SimulatedStream(Latency, new Random(1));
            Server = new CommandServer(framed);
            Unread.Clear();
            Tray.Clear();
        }

        private void Read()
        {
            byte[] received = Stream.Read(Now);
            if (received.Length == 0) return;
            Reads++;
            // Without framing nothing stays for later, so the tray only shows the last read
            if (Server.Pending == 0) Tray.Clear();
            Tray.AddRange(Unread.GetRange(0, received.Length));
            Unread.RemoveRange(0, received.Length);
            try
            {
                List<string> messages = Server.Receive(received);
                foreach (string message in messages) Judge(message);
                if (framed) Tray.RemoveRange(0, Tray.Count - Server.Pending);
            }
            catch (InvalidDataException)
            {
                Refused++;
                // What was in the old connection is lost with it
                Client.Flush(Stream, int.MaxValue, Now);
                Connect();
            }
        }

        private void Judge(string text)
        {
            bool good = false;
            for (int i = 0; i < Client.Sent.Count && !good; i++) good = Client.Sent[i] == text && matched.Add(i);
            if (good) Good++;
            else Broken++;
            Results.Add(new ReadResult(text, good));
        }
    }
}
