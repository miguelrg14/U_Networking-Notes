namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Which message a byte belongs to. Only the simulation knows it, to colour the byte.</summary>
    public readonly struct ByteTag
    {
        public readonly int Message;
        public readonly bool Header;

        public ByteTag(int message, bool header)
        {
            Message = message;
            Header = header;
        }
    }
}
