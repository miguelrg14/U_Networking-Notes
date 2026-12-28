namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>One message as the server understood it.</summary>
    public readonly struct ReadResult
    {
        public readonly string Text;
        public readonly bool Good;

        public ReadResult(string text, bool good)
        {
            Text = text;
            Good = good;
        }
    }
}
