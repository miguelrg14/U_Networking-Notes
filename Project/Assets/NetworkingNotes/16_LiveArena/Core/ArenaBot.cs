using System;

namespace NetworkingNotes.D16_LiveArena
{
    /// <summary>Walks to an orb. It plays through a client, with the same rights as a person.</summary>
    public static class ArenaBot
    {
        public static (sbyte X, sbyte Z) Decide(ArenaClient client)
        {
            if (!client.IsPlaying || client.State.Orbs.Count == 0) return (0, 0);
            // Each player has its own orb: if all went to the nearest one, they would end up in one group
            (float x, float z) = client.State.Orbs[client.Id % client.State.Orbs.Count];
            return (Direction(x - client.X), Direction(z - client.Z));
        }

        // Closer than one step counts as aligned, or it would shake from side to side
        private static sbyte Direction(float distance) =>
            Math.Abs(distance) < ArenaRules.Speed * ArenaRules.TickSeconds ? (sbyte)0 : (sbyte)Math.Sign(distance);
    }
}
