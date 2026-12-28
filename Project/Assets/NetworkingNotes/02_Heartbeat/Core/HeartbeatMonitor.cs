namespace NetworkingNotes.D02_Heartbeat
{
    public enum HeartbeatAction { None, SendPing, Close }

    /// <summary>Asks a silent connection for a sign of life, and gives up on it after a longer silence.</summary>
    public sealed class HeartbeatMonitor
    {
        private readonly double pingEvery, timeout;
        private double heardAt, pingAt;

        public HeartbeatMonitor(double pingEvery, double timeout, double now)
        {
            this.pingEvery = pingEvery;
            this.timeout = timeout;
            Heard(now);
        }

        public double Silence(double now) => now - heardAt;

        /// <summary>Any message counts, not only the answer to a ping.</summary>
        public void Heard(double now)
        {
            heardAt = now;
            pingAt = now + pingEvery;
        }

        public HeartbeatAction Check(double now)
        {
            if (Silence(now) >= timeout) return HeartbeatAction.Close;
            if (now < pingAt) return HeartbeatAction.None;
            pingAt = now + pingEvery;
            return HeartbeatAction.SendPing;
        }
    }
}
