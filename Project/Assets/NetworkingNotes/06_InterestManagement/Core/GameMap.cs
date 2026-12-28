using System;
using System.Collections.Generic;

namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>A square map where players walk in straight lines and bounce on the edges.</summary>
    public sealed class GameMap
    {
        public const float Size = 10f;

        private readonly List<Player> players = new List<Player>();

        public GameMap(int count, int seed)
        {
            var random = new Random(seed);
            for (int i = 0; i < count; i++)
            {
                float x = (float)random.NextDouble() * Size, z = (float)random.NextDouble() * Size;
                double angle = random.NextDouble() * Math.PI * 2;
                float speed = 0.3f + (float)random.NextDouble() * 0.6f;
                players.Add(new Player(x, z, (float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed));
            }
        }

        public IReadOnlyList<Player> Players => players;

        public void Step(float dt)
        {
            foreach (Player player in players)
            {
                player.X += player.SpeedX * dt;
                player.Z += player.SpeedZ * dt;
                if (player.X < 0f || player.X > Size) player.SpeedX = -player.SpeedX;
                if (player.Z < 0f || player.Z > Size) player.SpeedZ = -player.SpeedZ;
                player.X = Math.Min(Size, Math.Max(0f, player.X));
                player.Z = Math.Min(Size, Math.Max(0f, player.Z));
            }
        }
    }
}
