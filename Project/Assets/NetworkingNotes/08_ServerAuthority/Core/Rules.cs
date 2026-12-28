using System.Numerics;

namespace NetworkingNotes.D08_ServerAuthority
{
    /// <summary>The rules of the game, the same for the server and for an honest client.</summary>
    public static class Rules
    {
        public const float Speed = 3f, TickSeconds = 0.02f, PickupRadius = 0.65f;

        /// <summary>How far a player may move in one tick.</summary>
        public const float Step = Speed * TickSeconds;

        public static readonly Vector2 FieldHalf = new Vector2(5f, 2.8f);
    }
}
