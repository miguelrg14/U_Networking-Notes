namespace NetworkingNotes.D06_InterestManagement
{
    public sealed class Player
    {
        public float X { get; internal set; }
        public float Z { get; internal set; }
        internal float SpeedX, SpeedZ;

        public Player(float x, float z, float speedX = 0f, float speedZ = 0f)
        {
            X = x;
            Z = z;
            SpeedX = speedX;
            SpeedZ = speedZ;
        }
    }
}
