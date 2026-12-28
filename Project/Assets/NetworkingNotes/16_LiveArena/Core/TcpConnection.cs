using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using NetworkingNotes.D01_MessageFraming;
using NetworkingNotes.D04_Backpressure;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>
    /// A real TCP socket. Two asynchronous loops read and write in the background; the game only touches
    /// the queues, so a slow network never stops it. The server and the Unity client use this same class.
    /// </summary>
    public sealed class TcpConnection : IMessageConnection
    {
        private const int MaxUnread = 256;
        private const int MaxUnsent = 128;
        private const int GoodbyeMilliseconds = 1000;
        private const int SendBufferBytes = 32 * 1024;

        private readonly Socket socket;
        private readonly NetworkStream stream;
        private readonly ConcurrentQueue<byte[]> inbox = new ConcurrentQueue<byte[]>();
        private readonly SendQueue<byte[]> outbox = new SendQueue<byte[]>(MaxUnsent);
        private readonly Task reading;
        private volatile bool closing, ended;
        private bool writing;

        public TcpConnection(Socket socket)
        {
            this.socket = socket;
            // Small messages leave at once instead of waiting to be joined with the next one (Nagle)
            socket.NoDelay = true;
            // Linux lets this buffer grow to megabytes, which would hide a slow client from the queue for minutes
            socket.SendBufferSize = SendBufferBytes;
            stream = new NetworkStream(socket, ownsSocket: true);
            reading = ReadLoop();
        }

        public static async Task<TcpConnection> ConnectAsync(string host, int port)
        {
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(host, port).ConfigureAwait(false);
                return new TcpConnection(socket);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        public bool IsOpen => !ended || !inbox.IsEmpty;

        /// <summary>True when the socket is closed: every message has left, or the connection broke.</summary>
        public bool IsFinished => ended;

        public bool Send(byte[] message)
        {
            lock (outbox)
            {
                if (closing || ended || !outbox.TryEnqueue(MessageFramer.Frame(message))) return false;
                if (writing) return true;
                writing = true;
            }
            // In the thread pool, so that Send returns at once and does not wait for the next frame of Unity
            _ = Task.Run(WriteLoop);
            return true;
        }

        public bool TryReceive(out byte[] message) => inbox.TryDequeue(out message);

        public void Close()
        {
            lock (outbox)
            {
                if (closing || ended) return;
                closing = true;
                // The write loop ends the connection after the last message
                if (writing) return;
                writing = true;
            }
            _ = Task.Run(WriteLoop);
        }

        /// <summary>Closes without waiting for the messages that have not left.</summary>
        public void Abort() => End();

        private async Task ReadLoop()
        {
            var buffer = new byte[4096];
            var framer = new MessageFramer(ArenaProtocol.MaxMessage);
            try
            {
                while (true)
                {
                    int count = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                    if (count == 0) break;
                    framer.Append(new ReadOnlySpan<byte>(buffer, 0, count));
                    while (framer.TryRead(out byte[] message))
                        if (!closing) inbox.Enqueue(message);
                    // Not reading fills the buffers of TCP, and then the other side has to wait
                    while (inbox.Count > MaxUnread && !closing && !ended) await Task.Delay(10).ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (IsBroken(exception))
            {
            }
            End();
        }

        private async Task WriteLoop()
        {
            try
            {
                while (true)
                {
                    byte[] frame;
                    lock (outbox)
                    {
                        if (!outbox.TryDequeue(out frame))
                        {
                            writing = false;
                            if (!closing) return;
                            break;
                        }
                    }
                    await stream.WriteAsync(frame, 0, frame.Length).ConfigureAwait(false);
                }
                // Tells the other side that nothing else comes, after the last byte
                socket.Shutdown(SocketShutdown.Send);
                // Closing a socket with unread bytes resets the connection, and the last message could be lost.
                // The read loop empties it until the other side closes too
                await Task.WhenAny(reading, Task.Delay(GoodbyeMilliseconds)).ConfigureAwait(false);
            }
            catch (Exception exception) when (IsBroken(exception))
            {
            }
            End();
        }

        // A bad length also ends the connection: after it, nobody knows where the next message starts
        private static bool IsBroken(Exception exception) =>
            exception is IOException || exception is SocketException || exception is ObjectDisposedException ||
            exception is InvalidDataException;

        private void End()
        {
            ended = true;
            stream.Dispose();
        }
    }
}
