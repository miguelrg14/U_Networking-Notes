using System.Collections.Generic;

namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>Everybody gets everybody: N x (N - 1) messages per tick.</summary>
    public sealed class NaiveBroadcast : IRecipients
    {
        private int count;

        public void Update(IReadOnlyList<Player> players) => count = players.Count;

        public void Collect(int receiver, List<int> into)
        {
            into.Clear();
            for (int i = 0; i < count; i++)
                if (i != receiver) into.Add(i);
        }
    }
}
