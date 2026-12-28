using System;
using System.Collections.Generic;

namespace NetworkingNotes
{
    /// <summary>
    /// One direction of a network that carries separate messages, as UDP does: each one arrives late,
    /// in another order or never. Time is a number given by the caller, so a run can be repeated exactly.
    /// </summary>
    public sealed class SimulatedLink<T>
    {
        public sealed class Flight
        {
            public T Message { get; internal set; }
            public double SentAt { get; internal set; }
            public double ArrivesAt { get; internal set; }
            public bool Lost { get; internal set; }

            /// <summary>0 when it leaves, 1 when it arrives.</summary>
            public double Progress(double now) =>
                ArrivesAt <= SentAt ? 1 : Math.Min(1, Math.Max(0, (now - SentAt) / (ArrivesAt - SentAt)));
        }

        private readonly Random random;
        private readonly List<Flight> inFlight = new List<Flight>();

        public SimulatedLink(double latency, Random random)
        {
            Latency = latency;
            this.random = random;
        }

        /// <summary>One way, in seconds.</summary>
        public double Latency { get; set; }

        /// <summary>Longest extra delay, in seconds. More than the time between messages changes their order.</summary>
        public double Jitter { get; set; }

        /// <summary>Part of the messages that never arrive, from 0 to 1.</summary>
        public double Loss { get; set; }

        /// <summary>Messages on their way. A lost one stays until half of the trip, so that it can be shown.</summary>
        public IReadOnlyList<Flight> InFlight => inFlight;

        public int Sent { get; private set; }
        public int LostCount { get; private set; }
        public int Delivered { get; private set; }

        public Flight Send(T message, double now)
        {
            // Always two numbers per message: changing one setting does not move the luck of the others
            double delay = random.NextDouble(), luck = random.NextDouble();
            var flight = new Flight
            {
                Message = message, SentAt = now, ArrivesAt = now + Latency + Jitter * delay, Lost = luck < Loss
            };
            inFlight.Add(flight);
            Sent++;
            return flight;
        }

        /// <summary>The messages that arrived up to now, in order of arrival.</summary>
        public List<T> Receive(double now)
        {
            var arrived = new List<Flight>();
            for (int i = 0; i < inFlight.Count; i++)
            {
                Flight flight = inFlight[i];
                if (flight.Lost ? flight.Progress(now) < 0.5 : flight.ArrivesAt > now) continue;
                inFlight.RemoveAt(i--);
                if (flight.Lost) LostCount++;
                else arrived.Add(flight);
            }
            arrived.Sort((a, b) => a.ArrivesAt.CompareTo(b.ArrivesAt));
            Delivered += arrived.Count;
            return arrived.ConvertAll(flight => flight.Message);
        }
    }
}
