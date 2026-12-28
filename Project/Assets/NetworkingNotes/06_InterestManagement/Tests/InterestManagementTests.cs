using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NetworkingNotes.D06_InterestManagement
{
    public class InterestManagementTests
    {
        [Test]
        public void Naive_SendsEveryPairEveryTick_EvenTheFarOnes()
        {
            var players = new[] { new Player(0, 0), new Player(10, 10), new Player(5, 5) };
            var tick = new ServerTick(new NaiveBroadcast());

            tick.Send(players);

            Assert.That(tick.Messages, Is.EqualTo(3 * 2));
        }

        [Test]
        public void Grid_FarPlayerIsNeverSent()
        {
            var players = new[] { new Player(0.5f, 0.5f), new Player(1.5f, 1.5f), new Player(9.5f, 9.5f) };
            var grid = new InterestGrid(10f, 5);
            var list = new List<int>();

            grid.Update(players);
            grid.Collect(0, list);

            Assert.That(list, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void Grid_AlwaysIncludesEveryoneWithinOneCellSize()
        {
            var map = new GameMap(80, 6);
            var grid = new InterestGrid(GameMap.Size, 5);
            var list = new List<int>();
            for (int tick = 0; tick < 100; tick++)
            {
                map.Step(0.05f);
                grid.Update(map.Players);
                for (int a = 0; a < map.Players.Count; a++)
                {
                    grid.Collect(a, list);
                    Assert.That(list, Is.Unique.And.Not.Contains(a));
                    for (int b = 0; b < map.Players.Count; b++)
                    {
                        float x = map.Players[a].X - map.Players[b].X, z = map.Players[a].Z - map.Players[b].Z;
                        if (a != b && Math.Sqrt(x * x + z * z) < grid.CellSize) Assert.That(list, Does.Contain(b));
                    }
                }
            }
        }

        [Test]
        public void Grid_SendsFarFewerMessagesThanTheNaive()
        {
            var map = new GameMap(80, 6);
            var naive = new ServerTick(new NaiveBroadcast());
            var grid = new ServerTick(new InterestGrid(GameMap.Size, 5));

            naive.Send(map.Players);
            grid.Send(map.Players);

            Assert.That(naive.Messages, Is.EqualTo(80 * 79));
            Assert.That(grid.Messages, Is.LessThan(naive.Messages / 2));
        }

        [Test]
        public void Map_IsDeterministicAndKeepsPlayersInside()
        {
            GameMap first = new GameMap(20, 6), second = new GameMap(20, 6);
            for (int i = 0; i < 2000; i++)
            {
                first.Step(0.05f);
                second.Step(0.05f);
            }

            for (int i = 0; i < 20; i++)
            {
                Assert.That(first.Players[i].X, Is.EqualTo(second.Players[i].X).And.InRange(0f, GameMap.Size));
                Assert.That(first.Players[i].Z, Is.EqualTo(second.Players[i].Z).And.InRange(0f, GameMap.Size));
            }
        }

        [Test]
        public void Traffic_ComesFromTheMessageSizeAndTickRate()
        {
            Assert.That(ServerTick.KilobytesPerSecond(64), Is.EqualTo(20f));
        }
    }
}
