using System;
using System.Numerics;

namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>The thing all players run for. When somebody takes it, it appears in another place.</summary>
    public sealed class Treasure
    {
        private readonly Random random;
        private readonly int[] score;

        public Treasure(int seed, int players)
        {
            random = new Random(seed);
            score = new int[players];
        }

        public Vector2 Position { get; private set; }

        public int Score(int player) => score[player];

        public bool TryTake(int player, Vector2 from)
        {
            if (Vector2.Distance(from, Position) > Rules.PickupRadius) return false;
            score[player]++;
            float x = (float)random.NextDouble() * 2 - 1, y = (float)random.NextDouble() * 2 - 1;
            Position = new Vector2(x, y) * (Rules.FieldHalf * 0.9f);
            return true;
        }
    }
}
