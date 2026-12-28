namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>Checks the shot against where the target is when the message arrives.</summary>
    public sealed class NaiveServer
    {
        private readonly PositionHistory history;

        public NaiveServer(PositionHistory history) => this.history = history;

        public ShotResult Judge(Shot shot, double now) => HitTest.Check(shot, history.Sample(now), 0);
    }
}
