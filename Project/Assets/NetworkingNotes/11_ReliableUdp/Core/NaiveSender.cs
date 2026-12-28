namespace NetworkingNotes.D11_ReliableUdp
{
    /// <summary>Sends an event once and forgets it.</summary>
    public sealed class NaiveSender
    {
        private readonly SimulatedLink<byte[]> outgoing;

        public NaiveSender(SimulatedLink<byte[]> outgoing) => this.outgoing = outgoing;

        public void Send(byte[] payload, double now) => outgoing.Send(payload, now);
    }
}
