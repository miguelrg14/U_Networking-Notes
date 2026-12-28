namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>The keys held during one fixed step, from -1 to 1 on each axis.</summary>
    public readonly struct MoveInput
    {
        public readonly float X, Z;

        public MoveInput(float x, float z)
        {
            X = x;
            Z = z;
        }

        public bool Idle => X == 0f && Z == 0f;
    }
}
