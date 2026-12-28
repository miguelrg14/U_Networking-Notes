namespace NetworkingNotes.D10_UdpDatagrams
{
    /// <summary>Positions over datagrams: lost ones are not repeated and only a newer one is applied.</summary>
    public sealed class UdpPositions
    {
        private readonly SimulatedLink<byte[]> link;

        public UdpPositions(SimulatedLink<byte[]> link) => this.link = link;

        public RemoteView View { get; } = new RemoteView();

        /// <summary>Datagrams that arrived after a newer one and were discarded.</summary>
        public int Late { get; private set; }

        public void Send(PositionUpdate update, double now) => link.Send(update.Encode(), now);

        public void Receive(double now)
        {
            foreach (byte[] datagram in link.Receive(now))
            {
                PositionUpdate update = PositionUpdate.Decode(datagram);
                if (View.HasPosition && update.Sequence <= View.Latest.Sequence) Late++;
                else View.Apply(update, now);
            }
        }
    }
}
