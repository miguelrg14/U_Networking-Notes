namespace NetworkingNotes.D04_Backpressure
{
    /// <summary>The server side: one queue of messages for each client.</summary>
    public interface IBroadcaster
    {
        void Broadcast(StateUpdate update);

        /// <summary>The next message that the connection of this client can take.</summary>
        bool TryRead(int client, out StateUpdate update);

        int Waiting(int client);
    }
}
