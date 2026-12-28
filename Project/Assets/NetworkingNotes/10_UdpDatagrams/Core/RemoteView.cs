using System;

namespace NetworkingNotes.D10_UdpDatagrams
{
    /// <summary>The position that the other player sees, and how stale it gets.</summary>
    public sealed class RemoteView
    {
        private double appliedAt, worstGap;

        public bool HasPosition { get; private set; }
        public PositionUpdate Latest { get; private set; }

        public void Apply(PositionUpdate update, double now)
        {
            // Several updates read at the same moment are one step on the screen, not several
            if (HasPosition) worstGap = Math.Max(worstGap, now - appliedAt);
            HasPosition = true;
            appliedAt = now;
            Latest = update;
        }

        /// <summary>Seconds since the vehicle was at the position shown.</summary>
        public double Age(double now) => HasPosition ? now - Latest.SentAt : 0;

        /// <summary>Longest time with no new position, the present one included.</summary>
        public double WorstFreeze(double now) => HasPosition ? Math.Max(worstGap, now - appliedAt) : 0;
    }
}
