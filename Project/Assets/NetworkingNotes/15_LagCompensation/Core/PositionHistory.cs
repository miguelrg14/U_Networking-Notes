using System.Collections.Generic;

namespace NetworkingNotes.D15_LagCompensation
{
    /// <summary>Where the target was during the last moments. Reading does not forget anything.</summary>
    public sealed class PositionHistory
    {
        private readonly Queue<(double Time, float X)> samples = new Queue<(double, float)>();
        private readonly double keepSeconds;

        public PositionHistory(double keepSeconds) => this.keepSeconds = keepSeconds;

        public int Count => samples.Count;

        /// <summary>Times must grow.</summary>
        public void Add(double time, float x)
        {
            samples.Enqueue((time, x));
            while (samples.Peek().Time < time - keepSeconds) samples.Dequeue();
        }

        /// <summary>Position at that time, between two samples. Outside the history, the nearest end.</summary>
        public float Sample(double time)
        {
            (double Time, float X) before = default;
            bool first = true;
            foreach ((double Time, float X) sample in samples)
            {
                if (sample.Time >= time)
                {
                    if (first) return sample.X;
                    float part = (float)((time - before.Time) / (sample.Time - before.Time));
                    return before.X + (sample.X - before.X) * part;
                }
                before = sample;
                first = false;
            }
            return before.X;
        }
    }
}
