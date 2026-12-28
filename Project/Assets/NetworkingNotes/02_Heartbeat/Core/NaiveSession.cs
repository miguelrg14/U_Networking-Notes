namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>Waits for data or a FIN. A pulled cable brings neither, so it waits for ever.</summary>
    public sealed class NaiveSession : Session
    {
        public NaiveSession(GameClient client, double now) : base(client, now) { }
    }
}
