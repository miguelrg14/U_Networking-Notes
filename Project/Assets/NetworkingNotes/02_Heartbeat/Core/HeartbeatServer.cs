namespace NetworkingNotes.D02_Heartbeat
{
    public sealed class HeartbeatServer : RoomServer
    {
        private double pingEvery, timeout;

        public HeartbeatServer(double pingEvery, double timeout)
        {
            this.pingEvery = pingEvery;
            this.timeout = timeout;
        }

        public void Configure(double newPingEvery, double newTimeout, double now)
        {
            pingEvery = newPingEvery;
            timeout = newTimeout;
            foreach (HeartbeatSession session in sessions) session.Configure(pingEvery, timeout, now);
        }

        protected override Session Open(GameClient client, double now) =>
            new HeartbeatSession(client, pingEvery, timeout, now);
    }
}
