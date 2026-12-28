namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>A duck that crosses the stand from side to side, on the line z = Z.</summary>
    public sealed class CrossingTarget
    {
        public const float Edge = 4f, Z = 1.5f, Radius = 0.35f;

        private float direction = 1f;

        public float X { get; private set; }

        public void Step(float speed, double seconds)
        {
            X += direction * speed * (float)seconds;
            if (X > -Edge && X < Edge) return;
            direction = -direction;
            X = X > 0 ? 2 * Edge - X : -2 * Edge - X;
        }
    }
}
