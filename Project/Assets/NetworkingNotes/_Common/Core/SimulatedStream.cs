using System;
using System.Collections.Generic;

namespace NetworkingNotes
{
    /// <summary>
    /// One direction of a TCP connection, simplified: bytes arrive complete and in order, but not in the pieces
    /// that were written. A lost segment is sent again after a fixed wait, and everything behind it waits too.
    /// </summary>
    public sealed class SimulatedStream
    {
        public sealed class Segment
        {
            public byte[] Bytes { get; internal set; }
            public double SentAt { get; internal set; }

            /// <summary>When this segment reaches the other computer, repeats included.</summary>
            public double ArrivesAt { get; internal set; }

            /// <summary>When the program can read it: not before the segments in front of it.</summary>
            public double ReadableAt { get; internal set; }

            /// <summary>How many times it was lost before it arrived.</summary>
            public int Losses { get; internal set; }

            public double Progress(double now) =>
                ArrivesAt <= SentAt ? 1 : Math.Min(1, Math.Max(0, (now - SentAt) / (ArrivesAt - SentAt)));
        }

        // Real TCP gives up after many tries; the simulation only needs an end
        private const int MaxLosses = 8;

        private readonly Random random;
        private readonly int segmentSize;
        private readonly List<Segment> waiting = new List<Segment>();
        private double lastReadable;

        public SimulatedStream(double latency, Random random, int segmentSize = 1400)
        {
            if (segmentSize < 1) throw new ArgumentOutOfRangeException(nameof(segmentSize));
            Latency = latency;
            this.random = random;
            this.segmentSize = segmentSize;
        }

        /// <summary>One way, in seconds.</summary>
        public double Latency { get; set; }

        /// <summary>Part of the segments lost on each try, from 0 to 1.</summary>
        public double Loss { get; set; }

        /// <summary>Wait before a lost segment is sent again: twice the round trip.</summary>
        public double ResendAfter => Latency * 4;

        /// <summary>Segments not read yet, in the order they were written.</summary>
        public IReadOnlyList<Segment> Waiting => waiting;

        public int Resent { get; private set; }

        public void Write(ReadOnlySpan<byte> bytes, double now)
        {
            while (bytes.Length > 0)
            {
                int size = Math.Min(segmentSize, bytes.Length);
                int losses = 0;
                while (losses < MaxLosses && random.NextDouble() < Loss) losses++;
                double arrives = now + Latency + losses * ResendAfter;
                lastReadable = Math.Max(lastReadable, arrives);
                waiting.Add(new Segment
                {
                    Bytes = bytes.Slice(0, size).ToArray(), SentAt = now, ArrivesAt = arrives,
                    ReadableAt = lastReadable, Losses = losses
                });
                Resent += losses;
                bytes = bytes.Slice(size);
            }
        }

        /// <summary>Every byte that can be read now, joined: the edges between writes are gone.</summary>
        public byte[] Read(double now)
        {
            int count = 0, size = 0;
            while (count < waiting.Count && waiting[count].ReadableAt <= now) size += waiting[count++].Bytes.Length;
            var result = new byte[size];
            int at = 0;
            for (int i = 0; i < count; i++)
            {
                waiting[i].Bytes.CopyTo(result, at);
                at += waiting[i].Bytes.Length;
            }
            waiting.RemoveRange(0, count);
            return result;
        }
    }
}
