namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>A session that pings when it is silent and closes after too much silence.</summary>
    public sealed class HeartbeatSession : Session
    {
        private HeartbeatMonitor monitor;

        public HeartbeatSession(GameClient client, double pingEvery, double timeout, double now) : base(client, now) =>
            monitor = new HeartbeatMonitor(pingEvery, timeout, now);

        /// <summary>New settings, without forgetting how long it has been silent.</summary>
        public void Configure(double pingEvery, double timeout, double now) =>
            monitor = new HeartbeatMonitor(pingEvery, timeout, now - Silence(now));

        public override void Heard(double now)
        {
            base.Heard(now);
            monitor.Heard(now);
        }

        public override HeartbeatAction Check(double now) => monitor.Check(now);
    }
}
