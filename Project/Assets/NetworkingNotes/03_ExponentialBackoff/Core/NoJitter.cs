using System;

namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>Luck that is always the largest number: ReconnectBackoff then waits the full limit.</summary>
    public sealed class NoJitter : Random
    {
        public override double NextDouble() => 1;
    }
}
