# 01 · Message Framing

A client sends game commands over a simulated TCP stream. Each colour is one command. The network sends a segment every 0.2 s.

**Problem.** TCP carries a stream of bytes, not messages. One read can bring half a command or two glued together. On one computer it often works by luck, then breaks over a real network and the server gets commands nobody sent.

**Solution.** Write the length of each message before it, here in 4 bytes. The reader keeps what arrives until the whole message is there, then takes it. It also checks the length against a limit, because the other side can send any number.

**When not to use it.** UDP already keeps messages apart, and WebSocket and HTTP frame them for you. For text, a delimiter such as a new line also works, but the text must not contain it and the reader still needs a size limit. Framing is not serialisation: it says where, not what.

Scene: `01_MessageFraming.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Message Framing

Every read is treated as one command.

![Without Message Framing](../../../../docs/screenshots/01_MessageFraming_without.jpg)

```csharp
// NaiveReader
public byte[] Read(byte[] received)
    => received;

// CommandServer
messages.Add(Encoding.UTF8.GetString(
    naive.Read(received)));
```

```mermaid
classDiagram
    class CommandClient {
        <<sends commands>>
    }
    class SimulatedStream {
        <<bytes only>>
    }
    class CommandServer {
        <<reads>>
    }
    class NaiveReader {
        <<1 read = 1 msg>>
    }
    CommandClient ..> SimulatedStream : Write
    CommandServer ..> SimulatedStream : Read
    CommandServer --> NaiveReader : holds
```

## With Message Framing

Each command travels after its length. The framer waits for all of it.

![With Message Framing](../../../../docs/screenshots/01_MessageFraming_with.jpg)

```csharp
// MessageFramer.TryRead
if (pending.Count < HeaderSize)
    return false;
int length = pending[0] << 24
    | pending[1] << 16
    | pending[2] << 8 | pending[3];
if (length < 0 || length > maxLength)
    throw new InvalidDataException(/*..*/);
if (pending.Count < HeaderSize + length)
    return false;
```

```mermaid
classDiagram
    class CommandClient {
        <<adds header>>
    }
    class SimulatedStream {
        <<bytes only>>
    }
    class CommandServer {
        <<reads>>
    }
    class MessageFramer {
        <<rebuilds>>
    }
    CommandClient ..> SimulatedStream : Write
    CommandServer ..> SimulatedStream : Read
    CommandServer --> MessageFramer : holds
```
