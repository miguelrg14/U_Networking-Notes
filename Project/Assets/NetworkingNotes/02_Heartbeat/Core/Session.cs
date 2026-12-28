namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>What the server keeps for one connected player: it holds a place in the room.</summary>
    public abstract class Session
    {
        private double heardAt;

        protected Session(GameClient client, double now)
        {
            Client = client;
            Connection = new Connection(client.Id);
            heardAt = now;
        }

        public GameClient Client { get; }
        public Connection Connection { get; }

        public double Silence(double now) => now - heardAt;

        public virtual void Heard(double now) => heardAt = now;

        public virtual HeartbeatAction Check(double now) => HeartbeatAction.None;
    }
}
