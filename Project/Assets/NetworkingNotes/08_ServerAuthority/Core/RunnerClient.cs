using System.Numerics;

namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>A player's program: it runs to the treasure, honestly or with a cheat.</summary>
    public sealed class RunnerClient
    {
        public const int TeleportEvery = 40;

        public RunnerClient(Vector2 start) => Position = start;

        public CheatKind Cheat { get; set; }

        /// <summary>Where the client believes, or claims, to be.</summary>
        public Vector2 Position { get; set; }

        /// <summary>
        /// One tick of play: moves the client's own position and returns how many inputs it sends,
        /// all with the same direction. An honest direction is never longer than 1.
        /// </summary>
        public int Play(Vector2 target, int tick, out Vector2 direction)
        {
            direction = (target - Position) / Rules.Step;
            float length = direction.Length();
            bool jump = Cheat == CheatKind.Teleport && tick % TeleportEvery == 0;
            float longest = Cheat == CheatKind.Speed ? 2.5f : 1f;
            if (!jump && length > longest) direction *= longest / length;
            int inputs = Cheat == CheatKind.ExtraInputs ? 3 : 1;
            for (int i = 0; i < inputs; i++)
            {
                Vector2 left = target - Position;
                // Extra moves must not run past the target
                if (i > 0 && left.Length() < Rules.Step) break;
                Position += direction * Rules.Step;
            }
            return inputs;
        }
    }
}
