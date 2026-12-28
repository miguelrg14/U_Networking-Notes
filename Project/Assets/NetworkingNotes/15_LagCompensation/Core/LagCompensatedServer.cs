using System;

namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>Puts the target back where the shooter saw it, but never further than the limit.</summary>
    public sealed class LagCompensatedServer
    {
        public const double MaxRewind = 0.25;

        private readonly PositionHistory history;

        public LagCompensatedServer(PositionHistory history) => this.history = history;

        public ShotResult Judge(Shot shot, double now)
        {
            // The time comes from the client: not older than the limit, and never in the future
            double rewind = Math.Max(0, Math.Min(MaxRewind, now - shot.SeenTime));
            return HitTest.Check(shot, history.Sample(now - rewind), rewind);
        }
    }
}
