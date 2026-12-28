using System;

namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>Measures what is seen on screen. Call it once per fixed step.</summary>
    public sealed class MotionMeter
    {
        // Speed over a few steps, so that a chart sampled now and then does not miss a jump
        private const int Window = 3;

        private readonly float[] steps = new float[Window];
        private readonly double stepSeconds;
        private int count;
        private float lastX, lastZ;
        private double lastTime;

        public MotionMeter(double stepSeconds) => this.stepSeconds = stepSeconds;

        public float Speed { get; private set; }
        public float BiggestJump { get; private set; }
        public int StepsBack { get; private set; }

        public void Add(float x, float z, double shownTime)
        {
            if (count > 0)
            {
                float dx = x - lastX, dz = z - lastZ;
                float step = (float)Math.Sqrt(dx * dx + dz * dz);
                steps[count % Window] = step;
                BiggestJump = Math.Max(BiggestJump, step);
                if (shownTime < lastTime) StepsBack++;
                float sum = 0f;
                foreach (float s in steps) sum += s;
                Speed = (float)(sum / (Window * stepSeconds));
            }
            count++;
            lastX = x;
            lastZ = z;
            lastTime = shownTime;
        }
    }
}
