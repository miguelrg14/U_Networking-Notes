using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace NetworkingNotes.D16_LiveArena.Tests
{
    public class LiveArenaTests
    {
        /// <summary>A host and its clients over simulated connections, one tick at a time.</summary>
        private sealed class Game
        {
            public readonly ArenaHost Host;
            public readonly List<string> Log = new List<string>();
            public readonly List<ArenaClient> Clients = new List<ArenaClient>();
            private readonly List<SimulatedConnection> ends = new List<SimulatedConnection>();
            private readonly Random random = new Random(16);
            private readonly double latency;

            public Game(int maxPlayers = 8, double latency = 0.1)
            {
                this.latency = latency;
                Host = new ArenaHost(maxPlayers, random, Log.Add);
            }

            public double Now { get; private set; }

            public SimulatedConnection Connect()
            {
                (SimulatedConnection client, SimulatedConnection server) = SimulatedConnection.Pair(latency, random);
                client.Advance(Now);
                server.Advance(Now);
                ends.Add(client);
                ends.Add(server);
                Host.Accept(server, Now);
                return client;
            }

            public ArenaClient Join(string name)
            {
                var client = new ArenaClient(Connect(), name);
                Clients.Add(client);
                return client;
            }

            public void Run(int ticks, Action everyTick = null)
            {
                for (int i = 0; i < ticks; i++)
                {
                    Now += ArenaRules.TickSeconds;
                    foreach (SimulatedConnection end in ends) end.Advance(Now);
                    foreach (ArenaClient client in Clients) client.Receive(Now);
                    everyTick?.Invoke();
                    Host.Tick(Now);
                }
            }
        }

        private static PlayerState OnServer(ArenaClient client) => client.State.Players.Single(player => player.Id == client.Id);

        [Test]
        public void PredictionAgreesWithTheServerWithoutCorrections()
        {
            var game = new Game();
            ArenaClient client = game.Join("ana");
            game.Run(20);
            float start = client.X;
            game.Run(1, () => client.Tick((sbyte)(start > 0 ? -1 : 1), 0, game.Now));
            Assert.That(Math.Abs(client.X - start), Is.EqualTo(ArenaRules.Speed * ArenaRules.TickSeconds).Within(1e-4), "It moves before the server answers");
            Assert.That(client.PendingCount, Is.EqualTo(1));

            game.Run(100, () => client.Tick((sbyte)(game.Host.Ticks / 15 % 3 - 1), 1, game.Now));
            game.Run(10);
            Assert.That(client.Corrections, Is.Zero);
            Assert.That(client.PendingCount, Is.Zero);
            Assert.That(OnServer(client).X, Is.EqualTo(client.X).Within(1e-3));
            Assert.That(client.RoundTrip, Is.InRange(0.2, 0.31));
        }

        [Test]
        public void SendingMoreInputsIsNotFaster()
        {
            var game = new Game();
            ArenaClient honest = game.Join("ana"), cheater = game.Join("eve");
            game.Run(20);
            float honestStart = OnServer(honest).Z, cheaterStart = OnServer(cheater).Z;
            game.Run(20, () =>
            {
                honest.Tick(0, (sbyte)(honestStart > 0 ? -1 : 1), game.Now);
                for (int i = 0; i < 5; i++) cheater.Tick(0, (sbyte)(cheaterStart > 0 ? -1 : 1), game.Now);
            });
            float limit = 20 * ArenaRules.Speed * ArenaRules.TickSeconds;
            Assert.That(Math.Abs(OnServer(cheater).Z - cheaterStart), Is.LessThanOrEqualTo(limit + 1e-3));
            Assert.That(game.Host.Refused, Is.GreaterThan(0), "The bucket refuses the flood");
        }

        [Test]
        public void StandingStillEmptiesTheQueue()
        {
            var game = new Game();
            ArenaClient client = game.Join("ana");
            game.Run(20);
            // Six inputs at once, as after a pause of the network, and then one per tick as usual
            for (int i = 0; i < 5; i++) client.Tick(0, 0, game.Now);
            game.Run(40, () => client.Tick(0, 0, game.Now));
            Assert.That(client.RoundTrip, Is.InRange(0.2, 0.31));
            Assert.That(client.Corrections, Is.Zero);
        }

        [Test]
        public void BotsCollectOrbsAndSeeEachOther()
        {
            var game = new Game();
            ArenaClient ana = game.Join("ana"), ben = game.Join("ben");
            game.Run(400, () =>
            {
                foreach (ArenaClient client in game.Clients)
                {
                    (sbyte x, sbyte z) = ArenaBot.Decide(client);
                    client.Tick(x, z, game.Now);
                }
            });
            Assert.That(ana.State.Players.Sum(player => player.Score), Is.GreaterThan(5));
            Assert.That(ana.Names.Values, Is.EquivalentTo(new[] { "ana", "ben" }));
            Assert.That(ana.TryGetOther(ben.Id, game.Now, out float x1, out float z1), Is.True);
            float distance = Math.Abs(x1 - ben.X) + Math.Abs(z1 - ben.Z);
            Assert.That(distance, Is.LessThan(3f), "Behind, but near");
        }

        [Test]
        public void APulledCableFreesThePlace()
        {
            var game = new Game(maxPlayers: 1);
            SimulatedConnection cable = game.Connect();
            var ghost = new ArenaClient(cable, "ghost");
            game.Clients.Add(ghost);
            game.Run(20);
            Assert.That(game.Host.Players, Is.EqualTo(1));
            cable.CutCable();
            game.Run(60);
            Assert.That(game.Host.Players, Is.EqualTo(1), "Three seconds are not enough to give up");
            ArenaClient early = game.Join("ana");
            game.Run(10);
            Assert.That(early.Goodbye, Is.EqualTo("The server is full"));
            Assert.That(early.IsOpen, Is.False);
            game.Run(80);
            Assert.That(ghost.IsOpen, Is.False, "The client notices too");
            Assert.That(game.Host.Players, Is.Zero);
            ArenaClient late = game.Join("ana");
            game.Run(20);
            Assert.That(late.IsPlaying, Is.True);
        }

        [Test]
        public void ASilentClientThatAnswersPingsStays()
        {
            var game = new Game();
            ArenaClient client = game.Join("ana");
            game.Run(400);
            Assert.That(client.IsOpen && game.Host.Players == 1, Is.True);
        }

        [Test]
        public void RubbishClosesOnlyThatConnection()
        {
            var game = new Game();
            ArenaClient good = game.Join("ana");
            SimulatedConnection bad = game.Connect(), empty = game.Connect(), early = game.Connect();
            bad.Send(new byte[] { 99, 1, 2 });
            empty.Send(Array.Empty<byte>());
            early.Send(ArenaProtocol.Input(1, 1, 1));
            game.Run(20);
            foreach (SimulatedConnection end in new[] { bad, empty, early })
            {
                while (end.TryReceive(out _)) { }
                Assert.That(end.IsOpen, Is.False);
            }
            Assert.That(game.Host.Connections, Is.EqualTo(1));
            Assert.That(good.IsPlaying && good.IsOpen, Is.True);
        }

        [Test]
        public void AConnectionWithoutNameDoesNotKeepAPlace()
        {
            var game = new Game(maxPlayers: 1);
            SimulatedConnection quiet = game.Connect();
            game.Run(130, () => quiet.Send(ArenaProtocol.Pong()));
            Assert.That(game.Host.Connections, Is.Zero);
        }

        [Test]
        public void TheSameGameRunsOverARealSocket()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var clock = Stopwatch.StartNew();
            try
            {
                Task<TcpConnection> connecting = TcpConnection.ConnectAsync("127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port);
                var host = new ArenaHost(4, new Random(1));
                host.Accept(new TcpConnection(listener.AcceptSocket()), 0);
                Assert.That(connecting.Wait(5000), Is.True);
                var client = new ArenaClient(connecting.Result, "ana");
                while (client.StatesReceived < 10 && clock.Elapsed.TotalSeconds < 5)
                {
                    client.Receive(clock.Elapsed.TotalSeconds);
                    client.Tick(0, 0, clock.Elapsed.TotalSeconds);
                    host.Tick(clock.Elapsed.TotalSeconds);
                    Thread.Sleep(10);
                }
                Assert.That(client.StatesReceived, Is.GreaterThanOrEqualTo(10));

                host.Stop("Bye");
                while (client.IsOpen && clock.Elapsed.TotalSeconds < 10)
                {
                    client.Receive(clock.Elapsed.TotalSeconds);
                    Thread.Sleep(10);
                }
                Assert.That(client.Goodbye, Is.EqualTo("Bye"));
                Assert.That(client.IsOpen, Is.False);
            }
            finally
            {
                listener.Stop();
            }
        }

        [TestCase("")]
        [TestCase("a name with spaces")]
        [TestCase("averyveryverylongname")]
        [TestCase("<b>x</b>")]
        public void BadNamesAreSentOut(string name)
        {
            var game = new Game();
            ArenaClient client = game.Join(name);
            game.Run(20);
            Assert.That(client.Goodbye, Is.EqualTo("Name not valid"));
            Assert.That(game.Host.Connections, Is.Zero);
        }

        [Test]
        public void StopSaysGoodbyeBeforeClosing()
        {
            var game = new Game();
            ArenaClient client = game.Join("ana");
            game.Run(20);
            game.Host.Stop("Back in a minute");
            game.Run(10);
            Assert.That(client.Goodbye, Is.EqualTo("Back in a minute"));
            Assert.That(client.IsOpen, Is.False);
            ArenaClient late = game.Join("ben");
            game.Run(10);
            Assert.That(late.Goodbye, Is.EqualTo("The server is closing"));
        }

        [Test]
        public void StateSurvivesTheTripAsBytes()
        {
            var state = new ArenaState { Tick = 70000, ConfirmedInput = -2 };
            state.Players.Add(new PlayerState(255, -7.25f, 3.5f, 1234));
            state.Orbs.Add((1.5f, -4f));
            byte[] bytes = ArenaProtocol.State(state);
            ArenaState copy = ArenaProtocol.ReadState(ArenaProtocol.Open(bytes, out ArenaMessage kind));
            Assert.That(kind, Is.EqualTo(ArenaMessage.State));
            Assert.That((copy.Tick, copy.ConfirmedInput), Is.EqualTo((70000, -2)));
            Assert.That(copy.Players, Is.EqualTo(state.Players));
            Assert.That(copy.Orbs, Is.EqualTo(state.Orbs));
            Assert.Throws<InvalidDataException>(() =>
                ArenaProtocol.ReadState(ArenaProtocol.Open(bytes.Take(20).ToArray(), out _)));
        }
    }
}
