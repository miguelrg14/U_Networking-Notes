using System;

namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>The true movement of the other player, as the server knows it: a figure of eight.</summary>
    public static class SkaterPath
    {
        public const float Width = 3.8f, Depth = 2.1f;
        private const double Turn = 0.7;

        public static SnapshotMessage At(double time) => new SnapshotMessage(
            time, Width * (float)Math.Sin(Turn * time), Depth * (float)Math.Sin(2 * Turn * time));
    }
}
