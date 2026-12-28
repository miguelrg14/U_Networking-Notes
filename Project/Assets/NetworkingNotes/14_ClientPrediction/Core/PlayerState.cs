namespace NetworkingNotes.D14_ClientPrediction
{
    public readonly struct PlayerState
    {
        public readonly float X, Z;

        public PlayerState(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float DistanceTo(PlayerState other)
        {
            float dx = other.X - X, dz = other.Z - Z;
            return (float)System.Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
