using System.Collections.Generic;

namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>One tick of the server: who gets what, and how much traffic that is.</summary>
    public sealed class ServerTick
    {
        public const int PerSecond = 20;

        /// <summary>Simulated size of one position message, in bytes.</summary>
        public const int MessageSize = 16;

        private readonly IRecipients recipients;
        private readonly List<int> list = new List<int>();

        public ServerTick(IRecipients recipients) => this.recipients = recipients;

        /// <summary>Messages of the last tick, all players together.</summary>
        public int Messages { get; private set; }

        public static float KilobytesPerSecond(int messages) => messages * MessageSize * PerSecond / 1024f;

        public void Send(IReadOnlyList<Player> players)
        {
            recipients.Update(players);
            Messages = 0;
            for (int i = 0; i < players.Count; i++)
            {
                recipients.Collect(i, list);
                Messages += list.Count;
            }
        }
    }
}
