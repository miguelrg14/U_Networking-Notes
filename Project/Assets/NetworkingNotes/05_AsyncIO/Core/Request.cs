namespace NetworkingNotes.D05_AsyncIO
{
    public sealed class Request
    {
        public Request(int number) => Number = number;

        public int Number { get; }
        public RequestPhase Phase { get; internal set; }

        /// <summary>Seconds that remain of the current phase.</summary>
        public double Left { get; internal set; } = Server.CpuSeconds;
    }
}
