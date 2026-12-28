using System.Collections.Generic;

namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>Keeps the last positions of one object and gives the one between two of them.</summary>
    public sealed class SnapshotBuffer
    {
        private readonly struct Snapshot
        {
            public readonly double Time;
            public readonly float X, Z;

            public Snapshot(double time, float x, float z)
            {
                Time = time;
                X = x;
                Z = z;
            }
        }

        private readonly List<Snapshot> snapshots = new List<Snapshot>();

        public int Count => snapshots.Count;

        /// <summary>Time is the one of the server. A snapshot that arrives late goes to its place.</summary>
        public void Add(double time, float x, float z)
        {
            int at = snapshots.Count;
            while (at > 0 && snapshots[at - 1].Time > time) at--;
            if (at > 0 && snapshots[at - 1].Time == time) return;
            snapshots.Insert(at, new Snapshot(time, x, z));
        }

        /// <summary>
        /// Position at that time, usually a little in the past. Past the last snapshot it stays there: no guesses.
        /// Snapshots older than the pair in use are forgotten, so time must not go back.
        /// </summary>
        public bool Sample(double time, out float x, out float z)
        {
            x = z = 0f;
            if (snapshots.Count == 0) return false;
            while (snapshots.Count > 1 && snapshots[1].Time <= time) snapshots.RemoveAt(0);
            Snapshot a = snapshots[0];
            x = a.X;
            z = a.Z;
            if (snapshots.Count == 1 || time <= a.Time) return true;
            Snapshot b = snapshots[1];
            float part = (float)((time - a.Time) / (b.Time - a.Time));
            x += (b.X - a.X) * part;
            z += (b.Z - a.Z) * part;
            return true;
        }
    }
}
