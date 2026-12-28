namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>A player's computer: it answers pings and now and then says something.</summary>
    public sealed class GameClient
    {
        public GameClient(int id) => Id = id;

        public int Id { get; }
        public bool Plugged { get; internal set; } = true;

        /// <summary>Null while it waits for a place in the room.</summary>
        public Session Session { get; internal set; }

        internal double ChatAt, JoinAt;
    }
}
