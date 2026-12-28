namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>Tries again after the same wait, for ever. Clients that fell together stay together.</summary>
    public sealed class NaiveReconnect
    {
        public const double Wait = 1;

        public double NextDelay() => Wait;
    }
}
