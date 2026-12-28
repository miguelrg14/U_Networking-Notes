using System.Collections.Generic;
using System.IO;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>First byte of every message.</summary>
    public enum ArenaMessage : byte
    {
        // From the client
        Hello = 1, Input = 2, Pong = 3,
        // From the server
        Welcome = 10, Roster = 11, State = 12, Ping = 13, Goodbye = 14
    }

    public readonly struct PlayerState
    {
        public readonly byte Id;
        public readonly float X, Z;
        public readonly short Score;

        public PlayerState(byte id, float x, float z, short score)
        {
            Id = id;
            X = x;
            Z = z;
            Score = score;
        }
    }

    /// <summary>The world after one tick, as one client receives it.</summary>
    public sealed class ArenaState
    {
        public int Tick;

        /// <summary>Number of the last input of this client that the positions include.</summary>
        public int ConfirmedInput;

        public readonly List<PlayerState> Players = new List<PlayerState>();
        public readonly List<(float X, float Z)> Orbs = new List<(float, float)>();
    }

    /// <summary>How each message is written as bytes. The first byte says which one it is.</summary>
    public static class ArenaProtocol
    {
        /// <summary>A client with another version is refused instead of being misunderstood.</summary>
        public const byte Version = 1;

        public const int MaxMessage = 16 * 1024;
        public const int MaxName = 16;

        public static byte[] Hello(string name) => Start(ArenaMessage.Hello).Byte(Version).Text(name).ToArray();

        public static byte[] Input(int number, sbyte directionX, sbyte directionZ) =>
            Start(ArenaMessage.Input).Int(number).Byte((byte)directionX).Byte((byte)directionZ).ToArray();

        public static byte[] Ping() => Start(ArenaMessage.Ping).ToArray();

        public static byte[] Pong() => Start(ArenaMessage.Pong).ToArray();

        public static byte[] Welcome(byte id) => Start(ArenaMessage.Welcome).Byte(id).ToArray();

        public static byte[] Goodbye(string reason) => Start(ArenaMessage.Goodbye).Text(reason).ToArray();

        public static byte[] Roster(IReadOnlyCollection<KeyValuePair<byte, string>> names)
        {
            PacketWriter writer = Start(ArenaMessage.Roster).Byte((byte)names.Count);
            foreach (KeyValuePair<byte, string> player in names) writer.Byte(player.Key).Text(player.Value);
            return writer.ToArray();
        }

        public static Dictionary<byte, string> ReadRoster(PacketReader reader)
        {
            var names = new Dictionary<byte, string>();
            for (int i = reader.Byte(); i > 0; i--)
            {
                byte id = reader.Byte();
                names[id] = reader.Text();
            }
            return names;
        }

        public static byte[] State(ArenaState state)
        {
            PacketWriter writer = Start(ArenaMessage.State).Int(state.Tick).Int(state.ConfirmedInput);
            writer.Byte((byte)state.Players.Count);
            foreach (PlayerState player in state.Players)
                writer.Byte(player.Id).Float(player.X).Float(player.Z).Short(player.Score);
            writer.Byte((byte)state.Orbs.Count);
            foreach ((float x, float z) in state.Orbs) writer.Float(x).Float(z);
            return writer.ToArray();
        }

        public static ArenaState ReadState(PacketReader reader)
        {
            var state = new ArenaState { Tick = reader.Int(), ConfirmedInput = reader.Int() };
            for (int i = reader.Byte(); i > 0; i--)
                state.Players.Add(new PlayerState(reader.Byte(), reader.Float(), reader.Float(), reader.Short()));
            for (int i = reader.Byte(); i > 0; i--)
                state.Orbs.Add((reader.Float(), reader.Float()));
            return state;
        }

        /// <summary>Letters, digits, - and _: a name is shown to other people and written to logs.</summary>
        public static bool IsValidName(string name)
        {
            if (name.Length == 0 || name.Length > MaxName) return false;
            foreach (char c in name)
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_') return false;
            return true;
        }

        public static PacketReader Open(byte[] message, out ArenaMessage kind)
        {
            if (message.Length == 0) throw new InvalidDataException("Empty message");
            var reader = new PacketReader(message);
            kind = (ArenaMessage)reader.Byte();
            return reader;
        }

        private static PacketWriter Start(ArenaMessage kind) => new PacketWriter().Byte((byte)kind);
    }
}
