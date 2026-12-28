namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>A shot as the client tells it: the point it aimed at and the time of what it was seeing.</summary>
    public readonly struct Shot
    {
        public readonly double SeenTime;
        public readonly float AimX, AimZ;

        public Shot(double seenTime, float aimX, float aimZ)
        {
            SeenTime = seenTime;
            AimX = aimX;
            AimZ = aimZ;
        }
    }
}
