using System;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>Rules that the server and the client must share, or the prediction would be wrong all the time.</summary>
    public static class ArenaRules
    {
        public const int TicksPerSecond = 20;
        public const float TickSeconds = 1f / TicksPerSecond;
        public const float HalfWidth = 8f, HalfDepth = 5f;
        public const float Speed = 5f;
        public const float PickUpDistance = 0.8f;
        public const int Orbs = 6;

        /// <summary>One tick of movement. The direction is -1, 0 or 1 in each axis; anything else is brought back to that.</summary>
        public static void Move(ref float x, ref float z, sbyte directionX, sbyte directionZ)
        {
            int dx = Math.Sign(directionX), dz = Math.Sign(directionZ);
            float step = Speed * TickSeconds;
            // Going in diagonal is not faster
            if (dx != 0 && dz != 0) step *= 0.70710678f;
            x = Math.Max(-HalfWidth, Math.Min(HalfWidth, x + dx * step));
            z = Math.Max(-HalfDepth, Math.Min(HalfDepth, z + dz * step));
        }

        public static bool Touches(float x1, float z1, float x2, float z2)
        {
            float x = x1 - x2, z = z1 - z2;
            return x * x + z * z <= PickUpDistance * PickUpDistance;
        }
    }
}
