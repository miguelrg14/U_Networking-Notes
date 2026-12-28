using System.Collections;
using System.Collections.Generic;

namespace NetworkingNotes.D14_ClientPrediction
{
    /// <summary>
    /// Inputs that the client already applied and the server has not confirmed. When a correction arrives,
    /// they are applied again on top of it.
    /// </summary>
    public sealed class PendingInputs<T> : IEnumerable<T>
    {
        private readonly Queue<(int Number, T Input)> inputs = new Queue<(int, T)>();
        private int last;

        public int Count => inputs.Count;

        /// <summary>Returns the number that travels with the input.</summary>
        public int Add(T input)
        {
            inputs.Enqueue((++last, input));
            return last;
        }

        /// <summary>Forgets every input up to this number: the position of the server includes them.</summary>
        public void Confirm(int number)
        {
            while (inputs.Count > 0 && inputs.Peek().Number <= number) inputs.Dequeue();
        }

        public IEnumerator<T> GetEnumerator()
        {
            foreach ((int Number, T Input) pending in inputs) yield return pending.Input;
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
