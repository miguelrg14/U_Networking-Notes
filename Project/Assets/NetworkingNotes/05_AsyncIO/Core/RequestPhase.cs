namespace NetworkingNotes.D05_AsyncIO
{
    public enum RequestPhase
    {
        /// <summary>CPU work before the slow call.</summary>
        Starting,
        /// <summary>The database or the network has not answered yet.</summary>
        Waiting,
        /// <summary>CPU work with the answer.</summary>
        Finishing
    }
}
