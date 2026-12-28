namespace NetworkingNotes.D01_MessageFraming
{
    /// <summary>Texts, snippets and diagrams of the demo.</summary>
    public sealed partial class MessageFramingDemo
    {
        public override DemoContent Describe()
        {
            return new DemoContent
            {
                Title = "Message Framing",
                Scenario = "A client sends game commands over a simulated TCP stream. Each colour is one command. " +
                    "The network sends a segment every 0.2 s.",
                Problem = "TCP carries a stream of bytes, not messages. One read can bring half a command or two " +
                    "glued together. On one computer it often works by luck, then breaks over a real network " +
                    "and the server gets commands nobody sent.",
                Solution = "Write the length of each message before it, here in 4 bytes. The reader keeps what " +
                    "arrives until the whole message is there, then takes it. It also checks the length against " +
                    "a limit, because the other side can send any number.",
                WhenNot = "UDP already keeps messages apart, and WebSocket and HTTP frame them for you. For text, " +
                    "a delimiter such as a new line also works, but the text must not contain it and the reader " +
                    "still needs a size limit. Framing is not serialisation: it says where, not what.",
                Without = new ModeInfo
                {
                    Summary = "Every read is treated as one command.",
                    Code =
@"// NaiveReader
public byte[] Read(byte[] received)
    => received;

// CommandServer
messages.Add(Encoding.UTF8.GetString(
    naive.Read(received)));",
                    Diagram = new Diagram()
                        .Box(nameof(CommandClient), "sends commands", 1, 0)
                        .Box(nameof(SimulatedStream), "bytes only", 1, 1)
                        .Box(nameof(CommandServer), "reads", 1, 2)
                        .Box(nameof(NaiveReader), "1 read = 1 msg", 1, 3)
                        .Link(nameof(CommandClient), nameof(SimulatedStream), LinkKind.Uses, "Write")
                        .Link(nameof(CommandServer), nameof(SimulatedStream), LinkKind.Uses, "Read")
                        .Link(nameof(CommandServer), nameof(NaiveReader), LinkKind.Holds)
                },
                With = new ModeInfo
                {
                    Summary = "Each command travels after its length. The framer waits for all of it.",
                    Code =
@"// MessageFramer.TryRead
if (pending.Count < HeaderSize)
    return false;
int length = pending[0] << 24
    | pending[1] << 16
    | pending[2] << 8 | pending[3];
if (length < 0 || length > maxLength)
    throw new InvalidDataException(/*..*/);
if (pending.Count < HeaderSize + length)
    return false;",
                    Diagram = new Diagram()
                        .Box(nameof(CommandClient), "adds header", 1, 0)
                        .Box(nameof(SimulatedStream), "bytes only", 1, 1)
                        .Box(nameof(CommandServer), "reads", 1, 2)
                        .Box(nameof(MessageFramer), "rebuilds", 1, 3)
                        .Link(nameof(CommandClient), nameof(SimulatedStream), LinkKind.Uses, "Write")
                        .Link(nameof(CommandServer), nameof(SimulatedStream), LinkKind.Uses, "Read")
                        .Link(nameof(CommandServer), nameof(MessageFramer), LinkKind.Holds)
                }
            };
        }
    }
}
