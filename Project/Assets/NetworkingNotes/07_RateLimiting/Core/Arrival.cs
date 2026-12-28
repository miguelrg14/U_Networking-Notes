namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>What the server did with a request: kept it, refused it by the limit, or had no room.</summary>
    public enum Arrival { Queued, Refused, Dropped }
}
