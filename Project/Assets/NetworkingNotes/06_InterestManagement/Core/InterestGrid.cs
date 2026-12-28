using System;
using System.Collections.Generic;

namespace NetworkingNotes.D06_InterestManagement
{
    /// <summary>
    /// The map cut into square cells. A player gets only the players in its own cell and the eight
    /// around it, so everyone nearer than one cell size is always included.
    /// </summary>
    public sealed class InterestGrid : IRecipients
    {
        private readonly List<int>[] cells;
        private IReadOnlyList<Player> players;

        public InterestGrid(float mapSize, int cellsPerSide)
        {
            Side = cellsPerSide;
            CellSize = mapSize / cellsPerSide;
            cells = new List<int>[Side * Side];
            for (int i = 0; i < cells.Length; i++) cells[i] = new List<int>();
        }

        public int Side { get; }
        public float CellSize { get; }

        public int CellOf(float coordinate) => Math.Min(Side - 1, Math.Max(0, (int)(coordinate / CellSize)));

        public void Update(IReadOnlyList<Player> current)
        {
            players = current;
            foreach (List<int> cell in cells) cell.Clear();
            for (int i = 0; i < players.Count; i++)
                cells[CellOf(players[i].Z) * Side + CellOf(players[i].X)].Add(i);
        }

        public void Collect(int receiver, List<int> into)
        {
            into.Clear();
            int column = CellOf(players[receiver].X), row = CellOf(players[receiver].Z);
            for (int z = Math.Max(0, row - 1); z <= Math.Min(Side - 1, row + 1); z++)
            for (int x = Math.Max(0, column - 1); x <= Math.Min(Side - 1, column + 1); x++)
                foreach (int other in cells[z * Side + x])
                    if (other != receiver) into.Add(other);
        }
    }
}
