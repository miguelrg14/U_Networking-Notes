namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class ClientPredictionDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Client Prediction",
                Scenario = "You move your own player and the server decides where it is. The network is simulated: " +
                    "it only adds delay, and an autopilot presses the keys.",
                Problem = "The client sends the key and waits for the server to answer with the new position. " +
                    "Every press is felt only after a full round trip: with 100 ms each way, a fifth of " +
                    "a second of nothing.",
                Solution = "Apply the input at once and keep it as pending. The server says which input it applied " +
                    "last: go back to its position and apply the pending ones again. Client and server share " +
                    "the movement code, which must give the same result.",
                WhenNot = "Predict only what your own input decides. What others do cannot be guessed: draw them " +
                    "with Snapshot Interpolation. Physics that runs differently on each side will keep " +
                    "correcting. Netcode for Entities has prediction built in.",
                Without = new ModeInfo
                {
                    Summary = "The player moves when the answer of the server arrives.",
                    Code =
@"// NaiveClient
public InputMessage Press(MoveInput input)
    => new InputMessage(++sent, input);

public void Receive(StateMessage message)
    => State = message.State;",
                    Diagram = new Diagram()
                        .Box(nameof(NaiveClient), "only listens", 0, 0)
                        .Box(nameof(SimulatedLink<InputMessage>), "delay", 1, 0)
                        .Box(nameof(AuthorityServer), "decides", 2, 0)
                        .Box(nameof(Movement), "movement rule", 2, 1)
                        .Link(nameof(NaiveClient), nameof(SimulatedLink<InputMessage>), LinkKind.Uses)
                        .Link(nameof(SimulatedLink<InputMessage>), nameof(AuthorityServer), LinkKind.Uses)
                        .Link(nameof(AuthorityServer), nameof(Movement), LinkKind.Uses)
                },
                With = new ModeInfo
                {
                    Summary = "The player moves at once. Each answer of the server is corrected for the inputs " +
                        "still on the way.",
                    Code =
@"// PredictedClient.Receive
pending.Confirm(message.LastInput);
State = Confirmed = message.State;
foreach (MoveInput input in pending)
    State = Movement.Apply(State, input);

// PredictedClient.Press
State = Movement.Apply(State, input);
return new InputMessage(
    pending.Add(input), input);",
                    Diagram = new Diagram()
                        .Box(nameof(PredictedClient), "guesses ahead", 0, 0)
                        .Box(nameof(SimulatedLink<InputMessage>), "delay", 1, 0)
                        .Box(nameof(AuthorityServer), "decides", 2, 0)
                        .Box(nameof(PendingInputs<MoveInput>), "not confirmed", 0, 1)
                        .Box(nameof(Movement), "shared rule", 1, 1)
                        .Link(nameof(PredictedClient), nameof(SimulatedLink<InputMessage>), LinkKind.Uses)
                        .Link(nameof(SimulatedLink<InputMessage>), nameof(AuthorityServer), LinkKind.Uses)
                        .Link(nameof(PredictedClient), nameof(PendingInputs<MoveInput>), LinkKind.Holds)
                        .Link(nameof(PredictedClient), nameof(Movement), LinkKind.Uses)
                        .Link(nameof(AuthorityServer), nameof(Movement), LinkKind.Uses)
                }
            };
        }
    }
}
