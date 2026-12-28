namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>Puts the object where the last packet says, even if that packet is older than the one before.</summary>
    public sealed class NaiveView
    {
        public bool HasPosition { get; private set; }
        public float X { get; private set; }
        public float Z { get; private set; }

        /// <summary>Server time of the position on screen.</summary>
        public double ShownTime { get; private set; }

        public void Receive(SnapshotMessage message)
        {
            HasPosition = true;
            ShownTime = message.Time;
            X = message.X;
            Z = message.Z;
        }
    }
}
