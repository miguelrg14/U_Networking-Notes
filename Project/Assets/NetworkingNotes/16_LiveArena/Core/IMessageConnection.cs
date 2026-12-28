namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>
    /// Whole messages in both directions, in order. The game on top does not know if they travel through
    /// a real TCP socket or a simulated one, so the same server and client run in both.
    /// </summary>
    public interface IMessageConnection
    {
        /// <summary>False when it is closed and everything received has been read.</summary>
        bool IsOpen { get; }

        /// <summary>Never waits. False when the message was not accepted: closed, or too many are waiting.</summary>
        bool Send(byte[] message);

        bool TryReceive(out byte[] message);

        /// <summary>Messages already sent still leave.</summary>
        void Close();
    }
}
