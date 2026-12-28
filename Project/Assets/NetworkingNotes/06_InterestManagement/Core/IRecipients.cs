using System.Collections.Generic;

namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>Decides which positions the server sends to each player.</summary>
    public interface IRecipients
    {
        /// <summary>Call it once per tick, after the players moved.</summary>
        void Update(IReadOnlyList<Player> players);

        /// <summary>Fills the list with the players whose position this receiver gets.</summary>
        void Collect(int receiver, List<int> into);
    }
}
