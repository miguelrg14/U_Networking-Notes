using System;
using System.Numerics;

namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>
    /// Clients send only the direction they want. The server moves them with its own speed and clock.
    /// Each tick gives a player the right to one input; a few can be saved, because the network delivers unevenly.
    /// </summary>
    public sealed class AuthoritativeServer
    {
        public const int MaxSavedInputs = 3;

        private readonly Treasure treasure;
        private readonly Vector2[] positions;
        private readonly int[] allowed;

        public AuthoritativeServer(Treasure treasure, Vector2[] start)
        {
            this.treasure = treasure;
            positions = (Vector2[])start.Clone();
            allowed = new int[start.Length];
        }

        /// <summary>Inputs that were cut down or thrown away.</summary>
        public int Refused { get; private set; }

        public Vector2 Position(int player) => positions[player];

        public void Tick()
        {
            for (int i = 0; i < allowed.Length; i++) allowed[i] = Math.Min(MaxSavedInputs, allowed[i] + 1);
        }

        public void Input(int player, Vector2 direction)
        {
            float length = direction.Length();
            // Not a number would poison the position for ever
            if (allowed[player] == 0 || float.IsNaN(length) || float.IsInfinity(length))
            {
                Refused++;
                return;
            }
            allowed[player]--;
            if (length > 1.001f)
            {
                Refused++;
                direction /= length;
            }
            positions[player] = Vector2.Clamp(positions[player] + direction * Rules.Step, -Rules.FieldHalf, Rules.FieldHalf);
            treasure.TryTake(player, positions[player]);
        }
    }
}
