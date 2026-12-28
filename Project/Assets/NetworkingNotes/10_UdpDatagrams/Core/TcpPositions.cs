using NetworkingNotes.D01_MessageFraming;

namespace NetworkingNotes.D10_UdpDatagrams
{
    /// <summary>Positions over TCP: all of them arrive and in order, so a lost one holds back the newer ones.</summary>
    public sealed class TcpPositions
    {
        private readonly SimulatedStream stream;
        private readonly MessageFramer framer = new MessageFramer(64);

        public TcpPositions(SimulatedStream stream) => this.stream = stream;

        public RemoteView View { get; } = new RemoteView();
        public int Received { get; private set; }

        public void Send(PositionUpdate update, double now) => stream.Write(MessageFramer.Frame(update.Encode()), now);

        public void Receive(double now)
        {
            framer.Append(stream.Read(now));
            while (framer.TryRead(out byte[] message))
            {
                Received++;
                View.Apply(PositionUpdate.Decode(message), now);
            }
        }
    }
}
