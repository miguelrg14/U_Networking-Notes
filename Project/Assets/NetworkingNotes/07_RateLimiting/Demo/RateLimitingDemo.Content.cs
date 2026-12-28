namespace NetworkingNotes.D07_RateLimiting
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class RateLimitingDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Rate Limiting",
                Scenario = "Five players send requests to a server that can do 10 each second. One of them " +
                    "floods it. The rates are simulated.",
                Problem = "The server takes requests in the order they arrive. A client that sends 30 each " +
                    "second fills the inbox, so the others wait for seconds or lose their requests. One bad " +
                    "script or one broken client is enough to spoil the game for all.",
                Solution = "Give each client a token bucket. A request costs one token and tokens come back at " +
                    "a fixed rate, up to a limit. A short burst uses the saved tokens and passes. A flood " +
                    "empties its own bucket and is refused before it takes any room.",
                WhenNot = "A limit per connection does not stop a distributed attack: thousands of clients can " +
                    "each stay under it, and the packets still use your bandwidth. It is not backpressure, " +
                    "which protects you from a slow reader. A limit set too low refuses honest players.",
                Without = new ModeInfo
                {
                    Summary = "First come, first served: whoever sends most gets most.",
                    Code =
@"// NaiveServer
public Arrival Receive(int client,
    double now)
    => inbox.TryAdd(client, now)
        ? Arrival.Queued
        : Arrival.Dropped;",
                    Diagram = new Diagram()
                        .Box(nameof(Traffic), "five players", 1, 0)
                        .Box(nameof(NaiveServer), "takes all", 1, 1)
                        .Box(nameof(Inbox), "shared room", 1, 2)
                        .Link(nameof(Traffic), nameof(NaiveServer), LinkKind.Uses, "send")
                        .Link(nameof(NaiveServer), nameof(Inbox), LinkKind.Uses, "TryAdd")
                },
                With = new ModeInfo
                {
                    Summary = "One bucket of tokens per client, checked at the door.",
                    Code =
@"// RateLimitedServer
if (!buckets[client].TryTake(now))
    return Arrival.Refused;

// TokenBucket.TryTake
tokens = Tokens(now); // refill
filledAt = now;
if (tokens < 1) return false;
tokens--;
return true;",
                    Diagram = new Diagram()
                        .Box(nameof(Traffic), "five players", 1, 0)
                        .Box(nameof(RateLimitedServer), "the door", 1, 1)
                        .Box(nameof(TokenBucket), "one per client", 0, 1)
                        .Box(nameof(Inbox), "shared room", 1, 2)
                        .Link(nameof(Traffic), nameof(RateLimitedServer), LinkKind.Uses, "send")
                        .Link(nameof(RateLimitedServer), nameof(TokenBucket), LinkKind.Holds)
                        .Link(nameof(RateLimitedServer), nameof(Inbox), LinkKind.Uses, "TryAdd")
                }
            };
        }
    }
}
