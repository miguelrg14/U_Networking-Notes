using System;

namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>The shot is a straight line from the gun through the aim point, and arrives at once.</summary>
    public static class HitTest
    {
        public const float GunX = 0f, GunZ = -3f;

        public static ShotResult Check(Shot shot, float targetX, double rewind)
        {
            float dx = shot.AimX - GunX, dz = shot.AimZ - GunZ;
            float tx = targetX - GunX, tz = CrossingTarget.Z - GunZ;
            float distance = Math.Abs(dx * tz - dz * tx) / (float)Math.Sqrt(dx * dx + dz * dz);
            return new ShotResult(targetX, distance, rewind);
        }
    }
}
