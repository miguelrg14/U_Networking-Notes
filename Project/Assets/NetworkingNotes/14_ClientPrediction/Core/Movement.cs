using System;

namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>The one movement rule. Client and server call it, so the same input gives the same result.</summary>
    public static class Movement
    {
        public const double StepSeconds = 1.0 / 30;
        public const float Speed = 3f, Width = 4.4f, Depth = 2.4f;

        public static PlayerState Apply(PlayerState state, MoveInput input)
        {
            const float step = Speed * (float)StepSeconds;
            return new PlayerState(
                Math.Max(-Width, Math.Min(Width, state.X + input.X * step)),
                Math.Max(-Depth, Math.Min(Depth, state.Z + input.Z * step)));
        }
    }
}
