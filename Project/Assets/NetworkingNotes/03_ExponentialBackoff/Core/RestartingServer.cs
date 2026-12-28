using System;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>
    /// A deliberately simple model of a server's door. It answers in windows of half a second. It can accept
    /// 5 per window, but refusing also costs work: each 8 tries above 5 take one of those places away.
    /// </summary>
    public sealed class RestartingServer
    {
        public const double Window = 0.5;
        public const int Capacity = 5, ExcessPerLostPlace = 8;

        private double upAt;

        public bool IsUp(double now) => now >= upAt;

        public double UpAt => upAt;

        public void Restart(double downtime, double now) => upAt = now + downtime;

        /// <summary>How many of the tries of one window get in.</summary>
        public int Accepts(int tries, double now)
        {
            if (!IsUp(now)) return 0;
            int places = Math.Max(1, Capacity - Math.Max(0, tries - Capacity) / ExcessPerLostPlace);
            return Math.Min(tries, places);
        }
    }
}
