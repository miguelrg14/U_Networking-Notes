namespace NetworkingNotes.D05_AsyncIO
{
    /// <summary>Like await: the thread is free while the request waits, and any thread continues it.</summary>
    public sealed class AsyncServer : Server
    {
        public AsyncServer(int threads) : base(threads) { }

        protected override bool LeavesThread(Request request) => true;
    }
}
