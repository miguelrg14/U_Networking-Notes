# 14 · Client Prediction

You move your own player and the server decides where it is. The network is simulated: it only adds delay, and an autopilot presses the keys.

**Problem.** The client sends the key and waits for the server to answer with the new position. Every press is felt only after a full round trip: with 100 ms each way, a fifth of a second of nothing.

**Solution.** Apply the input at once and keep it as pending. The server says which input it applied last: go back to its position and apply the pending ones again. Client and server share the movement code, which must give the same result.

**When not to use it.** Predict only what your own input decides. What others do cannot be guessed: draw them with Snapshot Interpolation. Physics that runs differently on each side will keep correcting. Netcode for Entities has prediction built in.

Scene: `14_ClientPrediction.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Client Prediction

The player moves when the answer of the server arrives.

![Without Client Prediction](../../../../docs/screenshots/14_ClientPrediction_without.jpg)

```csharp
// NaiveClient
public InputMessage Press(MoveInput input)
    => new InputMessage(++sent, input);

public void Receive(StateMessage message)
    => State = message.State;
```

```mermaid
classDiagram
    class NaiveClient {
        <<only listens>>
    }
    class SimulatedLink {
        <<delay>>
    }
    class AuthorityServer {
        <<decides>>
    }
    class Movement {
        <<movement rule>>
    }
    NaiveClient ..> SimulatedLink : uses
    SimulatedLink ..> AuthorityServer : uses
    AuthorityServer ..> Movement : uses
```

## With Client Prediction

The player moves at once. Each answer of the server is corrected for the inputs still on the way.

![With Client Prediction](../../../../docs/screenshots/14_ClientPrediction_with.jpg)

```csharp
// PredictedClient.Receive
pending.Confirm(message.LastInput);
State = Confirmed = message.State;
foreach (MoveInput input in pending)
    State = Movement.Apply(State, input);

// PredictedClient.Press
State = Movement.Apply(State, input);
return new InputMessage(
    pending.Add(input), input);
```

```mermaid
classDiagram
    class PredictedClient {
        <<guesses ahead>>
    }
    class SimulatedLink {
        <<delay>>
    }
    class AuthorityServer {
        <<decides>>
    }
    class PendingInputs {
        <<not confirmed>>
    }
    class Movement {
        <<shared rule>>
    }
    PredictedClient ..> SimulatedLink : uses
    SimulatedLink ..> AuthorityServer : uses
    PredictedClient --> PendingInputs : holds
    PredictedClient ..> Movement : uses
    AuthorityServer ..> Movement : uses
```
