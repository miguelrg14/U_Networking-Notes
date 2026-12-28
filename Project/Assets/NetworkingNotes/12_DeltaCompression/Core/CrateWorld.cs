using System;

namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>The world of the server: crates on a grid, some of them circling around their place.</summary>
    public sealed class CrateWorld
    {
        public const int Columns = 6, Rows = 10, Count = Columns * Rows;
        public const float Spacing = 0.75f;
        private const float Radius = 0.22f, Speed = 0.3f;

        private readonly int[] order = new int[Count];
        private readonly float[] phase = new float[Count];
        private int tick;

        public CrateWorld(Random random)
        {
            for (int i = 0; i < Count; i++)
            {
                int other = random.Next(i + 1);
                order[i] = order[other];
                order[other] = i;
            }
        }

        /// <summary>How many crates move.</summary>
        public int Moving { get; set; }

        public Snapshot Step()
        {
            for (int i = 0; i < Moving && i < Count; i++) phase[order[i]] += Speed;
            var snapshot = new Snapshot(tick++, Count);
            for (int i = 0; i < Count; i++)
            {
                float x = (i % Columns - (Columns - 1) * 0.5f) * Spacing;
                float z = (i / Columns - (Rows - 1) * 0.5f) * Spacing;
                snapshot.X[i] = Snapshot.Quantise(x + Radius * (float)Math.Cos(phase[i]));
                snapshot.Z[i] = Snapshot.Quantise(z + Radius * (float)Math.Sin(phase[i]));
            }
            return snapshot;
        }
    }
}
