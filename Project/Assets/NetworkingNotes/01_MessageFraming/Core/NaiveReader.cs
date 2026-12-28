namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Believes that one read is one message. TCP does not promise that.</summary>
    public sealed class NaiveReader
    {
        public byte[] Read(byte[] received) => received;
    }
}
