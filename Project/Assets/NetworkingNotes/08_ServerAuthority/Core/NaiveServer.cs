using System.Numerics;

namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>Each client says where it is, and the server believes it.</summary>
    public sealed class NaiveServer
    {
        private readonly Treasure treasure;
        private readonly Vector2[] positions;

        public NaiveServer(Treasure treasure, Vector2[] start)
        {
            this.treasure = treasure;
            positions = (Vector2[])start.Clone();
        }

        public Vector2 Position(int player) => positions[player];

        public void Report(int player, Vector2 claimed)
        {
            positions[player] = claimed;
            treasure.TryTake(player, claimed);
        }
    }
}
