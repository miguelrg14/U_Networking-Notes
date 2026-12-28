using System;

namespace NetworkingNotes.D13_SnapshotInterpolation
{
    /// <summary>Draws the object a little in the past, between two snapshots that already arrived.</summary>
    public sealed class InterpolatedView
    {
        private readonly SnapshotBuffer buffer = new SnapshotBuffer();
        private double renderTime = double.MinValue, newest = double.MinValue;

        public bool HasPosition { get; private set; }
        public float X { get; private set; }
        public float Z { get; private set; }

        /// <summary>The time to draw is past the last snapshot: the object has to wait.</summary>
        public bool Starved => renderTime > newest;

        /// <summary>Server time of the position on screen.</summary>
        public double ShownTime => Math.Min(renderTime, newest);

        public void Receive(SnapshotMessage message)
        {
            buffer.Add(message.Time, message.X, message.Z);
            newest = Math.Max(newest, message.Time);
        }

        public void Update(double time)
        {
            // The buffer forgets the past, so a longer delay makes the object wait instead of going back
            renderTime = Math.Max(renderTime, time);
            if (!buffer.Sample(renderTime, out float x, out float z)) return;
            HasPosition = true;
            X = x;
            Z = z;
        }
    }
}
