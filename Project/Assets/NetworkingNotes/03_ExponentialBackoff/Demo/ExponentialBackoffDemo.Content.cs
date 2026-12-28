namespace NetworkingNotes.D03_ExponentialBackoff
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class ExponentialBackoffDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Exponential Backoff",
                Scenario = "A server restarts and 60 clients lose it at once. Its door is simulated: up to 10 " +
                    "a second get in, fewer when many try at the same moment.",
                Problem = "Every client tries again after the same fixed wait, so all sixty arrive together. " +
                    "Refusing them costs the server work, few get in, and the rest return in the next wave. " +
                    "The crowd keeps the server overloaded.",
                Solution = "After each failed try, wait up to twice as long, to a limit, and make part of the wait " +
                    "random. That part is the jitter: it spreads clients that fell together. Switch it off " +
                    "to see the waves stay. Reset after a success.",
                WhenNot = "A single client with a person waiting may prefer a quick retry and a button. Do not " +
                    "retry what cannot succeed, such as a wrong password. Backoff is not rate limiting: the " +
                    "server still has to protect itself from clients that do not wait.",
                Without = new ModeInfo
                {
                    Summary = "Every client tries again 1 s after each refusal.",
                    Code =
@"// NaiveReconnect
public const double Wait = 1;

public double NextDelay() => Wait;

// ReconnectStorm
clients[i] = new ReconnectClient(
    new NaiveReconnect().NextDelay);",
                    Diagram = new Diagram()
                        .Box(nameof(ReconnectStorm), "60 clients", 1, 0)
                        .Box(nameof(ReconnectClient), "tries, hears", 1, 1)
                        .Box(nameof(NaiveReconnect), "always 1 s", 0, 2)
                        .Box(nameof(RestartingServer), "simple door", 2, 2)
                        .Link(nameof(ReconnectStorm), nameof(ReconnectClient), LinkKind.Holds)
                        .Link(nameof(ReconnectClient), nameof(NaiveReconnect), LinkKind.Uses)
                        .Link(nameof(ReconnectStorm), nameof(RestartingServer), LinkKind.Uses)
                },
                With = new ModeInfo
                {
                    Summary = "The wait doubles after each refusal, and half of it is random.",
                    Code =
@"// ReconnectBackoff
public double NextDelay()
// ...
double limit = Math.Min(longest,
    first * Math.Pow(2, Tries++));
return limit
    * (0.5 + 0.5 * random.NextDouble());",
                    Diagram = new Diagram()
                        .Box(nameof(ReconnectStorm), "60 clients", 1, 0)
                        .Box(nameof(ReconnectClient), "tries, hears", 1, 1)
                        .Box(nameof(ReconnectBackoff), "longer, random", 0, 2)
                        .Box(nameof(RestartingServer), "simple door", 2, 2)
                        .Link(nameof(ReconnectStorm), nameof(ReconnectClient), LinkKind.Holds)
                        .Link(nameof(ReconnectClient), nameof(ReconnectBackoff), LinkKind.Uses)
                        .Link(nameof(ReconnectStorm), nameof(RestartingServer), LinkKind.Uses)
                }
            };
        }
    }
}
