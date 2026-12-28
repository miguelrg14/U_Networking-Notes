namespace NetworkingNotes.D15_LagCompensation
{
    public readonly struct ShotResult
    {
        /// <summary>Where the target was taken to be.</summary>
        public readonly float TargetX;

        /// <summary>From the centre of the target to the line of the shot, in metres.</summary>
        public readonly float Distance;

        /// <summary>How far into the past the server looked, in seconds.</summary>
        public readonly double Rewind;

        public ShotResult(float targetX, float distance, double rewind)
        {
            TargetX = targetX;
            Distance = distance;
            Rewind = rewind;
        }

        public bool Hit => Distance <= CrossingTarget.Radius;
    }
}
