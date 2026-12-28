using System;

namespace NetworkingNotes.D12_DeltaCompression
{
    /// <summary>
    /// The positions of all crates at one tick, in centimetres: a short per axis, so the precision is 1 cm
    /// and the range about 327 m on each side.
    /// </summary>
    public sealed class Snapshot
    {
        public const float UnitsPerMetre = 100f;

        public Snapshot(int tick, int count)
        {
            Tick = tick;
            X = new short[count];
            Z = new short[count];
        }

        public int Tick { get; }
        public short[] X { get; }
        public short[] Z { get; }
        public int Count => X.Length;

        public static short Quantise(float metres) =>
            (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(metres * UnitsPerMetre)));

        public static float Metres(short value) => value / UnitsPerMetre;

        public bool Same(Snapshot other, int crate) => X[crate] == other.X[crate] && Z[crate] == other.Z[crate];

        public Snapshot Copy(int tick)
        {
            var copy = new Snapshot(tick, Count);
            X.CopyTo(copy.X, 0);
            Z.CopyTo(copy.Z, 0);
            return copy;
        }
    }
}
