namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>Where the object was at one moment of the server.</summary>
    public readonly struct SnapshotMessage
    {
        public readonly double Time;
        public readonly float X, Z;

        public SnapshotMessage(double time, float x, float z)
        {
            Time = time;
            X = x;
            Z = z;
        }
    }
}
