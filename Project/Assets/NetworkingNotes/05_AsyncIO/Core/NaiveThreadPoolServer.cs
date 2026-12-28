namespace NetworkingNotes.D05_AsyncIO
{
    /// <summary>Blocking calls: the thread stays with its request during the whole wait.</summary>
    public sealed class NaiveThreadPoolServer : Server
    {
        public NaiveThreadPoolServer(int threads) : base(threads) { }

        protected override bool LeavesThread(Request request) => false;
    }
}
