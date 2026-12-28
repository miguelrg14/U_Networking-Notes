namespace NetworkingNotes.D02_Heartbeat
{
    public sealed class NaiveServer : RoomServer
    {
        protected override Session Open(GameClient client, double now) => new NaiveSession(client, now);
    }
}
