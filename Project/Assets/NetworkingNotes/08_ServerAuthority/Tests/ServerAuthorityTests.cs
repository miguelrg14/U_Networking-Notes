using System.Numerics;
using NUnit.Framework;

namespace NetworkingNotes.D08_ServerAuthority
{
    public class ServerAuthorityTests
    {
        private static readonly Vector2[] Start = { new Vector2(-4, 0), new Vector2(4, 0) };

        private static (int Cheater, int Honest, int Refused) Race(bool authoritative, CheatKind cheat)
        {
            var treasure = new Treasure(3, 2);
            var naive = new NaiveServer(treasure, Start);
            var server = new AuthoritativeServer(treasure, Start);
            var clients = new[] { new RunnerClient(Start[0]) { Cheat = cheat }, new RunnerClient(Start[1]) };
            for (int tick = 1; tick <= 1500; tick++)
            {
                server.Tick();
                for (int i = 0; i < 2; i++)
                {
                    int player = (i + tick) % 2;
                    int inputs = clients[player].Play(treasure.Position, tick, out Vector2 direction);
                    if (!authoritative) naive.Report(player, clients[player].Position);
                    else
                        for (int n = 0; n < inputs; n++) server.Input(player, direction);
                    if (authoritative && tick % 50 == 0 && player == 0) clients[0].Position = server.Position(0);
                }
            }
            return (treasure.Score(0), treasure.Score(1), server.Refused);
        }

        [TestCase(CheatKind.Speed)]
        [TestCase(CheatKind.Teleport)]
        [TestCase(CheatKind.ExtraInputs)]
        public void Naive_TheCheaterWins(CheatKind cheat)
        {
            var result = Race(false, cheat);

            Assert.That(result.Cheater, Is.GreaterThan(result.Honest * 1.5f));
        }

        [TestCase(CheatKind.Speed)]
        [TestCase(CheatKind.Teleport)]
        [TestCase(CheatKind.ExtraInputs)]
        public void Authoritative_TheCheatGivesNoAdvantage(CheatKind cheat)
        {
            var result = Race(true, cheat);

            Assert.That(result.Refused, Is.GreaterThan(0));
            Assert.That(result.Cheater, Is.LessThanOrEqualTo(result.Honest * 1.3f));
        }

        [Test]
        public void Authoritative_AnHonestClientIsNeverRefused()
        {
            var result = Race(true, CheatKind.None);

            Assert.That(result.Refused, Is.Zero);
            Assert.That(result.Cheater + result.Honest, Is.GreaterThan(5));
        }

        [Test]
        public void ManyInputs_MoveNoFartherThanTheTicksAllow()
        {
            var server = new AuthoritativeServer(new Treasure(1, 1), new[] { new Vector2(-4, 1) });
            for (int tick = 0; tick < 50; tick++)
            {
                server.Tick();
                for (int i = 0; i < 10; i++) server.Input(0, Vector2.UnitX);
            }

            float moved = server.Position(0).X + 4;
            Assert.That(moved, Is.LessThanOrEqualTo(Rules.Step * (50 + AuthoritativeServer.MaxSavedInputs)));
            Assert.That(server.Refused, Is.GreaterThanOrEqualTo(440));
        }

        [Test]
        public void LongOrBrokenDirection_IsCutOrThrownAway()
        {
            var server = new AuthoritativeServer(new Treasure(1, 1), new[] { new Vector2(-4, 1) });
            server.Tick();
            server.Tick();

            server.Input(0, new Vector2(100, 0));
            server.Input(0, new Vector2(float.NaN, 0));

            Assert.That(server.Position(0).X, Is.EqualTo(-4 + Rules.Step).Within(0.0001f));
            Assert.That(server.Position(0).Y, Is.EqualTo(1));
            Assert.That(server.Refused, Is.EqualTo(2));
        }

        [Test]
        public void Pickup_NeedsTheServerPositionToBeNear()
        {
            var treasure = new Treasure(1, 1);
            var server = new AuthoritativeServer(treasure, new[] { new Vector2(-4, 0) });
            server.Tick();

            server.Input(0, new Vector2(1000, 0));

            Assert.That(treasure.Score(0), Is.Zero);
            Assert.That(treasure.TryTake(0, new Vector2(0.4f, 0)), Is.True);
        }
    }
}
