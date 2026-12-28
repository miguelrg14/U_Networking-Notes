using System.Collections.Generic;

namespace NetworkingNotes.D05_AsyncIO
{
    /// <summary>
    /// A few threads and a queue of work. Simplified model: a request needs a little CPU, then waits
    /// for a database or the network, then needs a little CPU again. Times are stretched to be seen.
    /// </summary>
    public abstract class Server
    {
        public const double CpuSeconds = 0.15;
        private const double Done = 1e-9;

        private readonly Queue<Request> ready = new Queue<Request>();
        private readonly Request[] threads;
        private readonly List<Request> away = new List<Request>();
        private double work, elapsed;

        protected Server(int threadCount) => threads = new Request[threadCount];

        public double WaitSeconds { get; set; } = 1.5;

        /// <summary>The request each thread holds, or null when the thread is free.</summary>
        public IReadOnlyList<Request> Threads => threads;

        /// <summary>Requests that wait with no thread on them.</summary>
        public IReadOnlyList<Request> Away => away;

        /// <summary>Requests that wait for a free thread.</summary>
        public int Queued => ready.Count;

        public int Served { get; private set; }

        /// <summary>Part of all thread time spent on CPU work, from 0 to 1.</summary>
        public double Work => elapsed > 0 ? work / (elapsed * threads.Length) : 0;

        /// <summary>Threads that hold a request and do nothing.</summary>
        public int Blocked
        {
            get
            {
                int count = 0;
                foreach (Request request in threads)
                    if (request?.Phase == RequestPhase.Waiting) count++;
                return count;
            }
        }

        public void Add(Request request) => ready.Enqueue(request);

        public void Step(double dt)
        {
            elapsed += dt;
            for (int i = 0; i < away.Count; i++)
            {
                Request request = away[i];
                if ((request.Left -= dt) > Done) continue;
                Answer(request);
                away.RemoveAt(i--);
                ready.Enqueue(request);
            }

            for (int i = 0; i < threads.Length; i++)
            {
                if (threads[i] == null && ready.Count > 0) threads[i] = ready.Dequeue();
                Request request = threads[i];
                if (request == null) continue;
                if (request.Phase == RequestPhase.Waiting)
                {
                    if ((request.Left -= dt) <= Done) Answer(request);
                    continue;
                }
                work += dt;
                if ((request.Left -= dt) > Done) continue;
                if (request.Phase == RequestPhase.Starting)
                {
                    request.Phase = RequestPhase.Waiting;
                    request.Left = WaitSeconds;
                    if (LeavesThread(request))
                    {
                        away.Add(request);
                        threads[i] = null;
                    }
                }
                else
                {
                    Served++;
                    threads[i] = null;
                }
            }
        }

        /// <summary>Whether a request that starts to wait gives its thread back.</summary>
        protected abstract bool LeavesThread(Request request);

        private static void Answer(Request request)
        {
            request.Phase = RequestPhase.Finishing;
            request.Left = CpuSeconds;
        }
    }
}
