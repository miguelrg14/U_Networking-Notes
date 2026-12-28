using NUnit.Framework;

namespace NetworkingNotes.D02_Heartbeat
{
    public class HeartbeatTests
    {
        private static void Advance(Lobby lobby, double seconds)
        {
            for (int i = 0; i < seconds / Lobby.Step; i++) lobby.Advance();
        }

        [Test]
        public void Monitor_PingsInSilence_ThenCloses_AndAnyMessageRestartsIt()
        {
            var monitor = new HeartbeatMonitor(1, 3, 10);
            Assert.That(monitor.Check(10.9), Is.EqualTo(HeartbeatAction.None));
            Assert.That(monitor.Check(11), Is.EqualTo(HeartbeatAction.SendPing));
            Assert.That(monitor.Check(11.5), Is.EqualTo(HeartbeatAction.None));
            monitor.Heard(12);
            Assert.That(monitor.Check(12.5), Is.EqualTo(HeartbeatAction.None));
            Assert.That(monitor.Check(14.9), Is.EqualTo(HeartbeatAction.SendPing));
            Assert.That(monitor.Check(15), Is.EqualTo(HeartbeatAction.Close));
        }

        [Test]
        public void NaiveServer_KeepsTheGhostForEver_AndTheNewPlayerStaysOut()
        {
            var lobby = new Lobby(new NaiveServer());
            Advance(lobby, 2);
            GameClient pulled = lobby.Pull();
            Advance(lobby, 600);
            Assert.That(pulled.Session, Is.Not.Null);
            Assert.That(pulled.Session.Silence(lobby.Now), Is.GreaterThan(599));
            Assert.That(lobby.Ghosts, Is.EqualTo(1));
            Assert.That(lobby.Clients[6].Session, Is.Null);
            Assert.That(lobby.RefusedJoins, Is.GreaterThan(100));
        }

        [Test]
        public void HeartbeatServer_FreesThePlace_AfterTheTimeout_AndTheNewPlayerEnters()
        {
            var lobby = new Lobby(new HeartbeatServer(1.5, 5));
            Advance(lobby, 20);
            GameClient pulled = lobby.Pull();
            Advance(lobby, 3);
            Assert.That(pulled.Session, Is.Not.Null, "closed too early");
            Advance(lobby, 5);
            Assert.That(pulled.Session, Is.Null);
            Assert.That(lobby.Ghosts, Is.Zero);
            Assert.That(lobby.Clients[6].Session, Is.Not.Null);
            Assert.That(lobby.FalseDrops, Is.Zero);
        }

        [Test]
        public void HeartbeatServer_KeepsQuietPlayersForMinutes()
        {
            var lobby = new Lobby(new HeartbeatServer(1.5, 5));
            Advance(lobby, 300);
            Assert.That(lobby.FalseDrops, Is.Zero);
            Assert.That(lobby.Server.Sessions.Count, Is.EqualTo(RoomServer.Places));
        }

        [Test]
        public void LagSpike_DropsALivePlayer_OnlyWithAShortTimeout()
        {
            foreach ((double timeout, int drops) in new[] { (2.5, 1), (10.0, 0) })
            {
                var lobby = new Lobby(new HeartbeatServer(1, timeout));
                Advance(lobby, 10);
                lobby.LagSpike();
                Advance(lobby, 10);
                Assert.That(lobby.FalseDrops, Is.EqualTo(drops), "timeout " + timeout);
            }
        }

        [Test]
        public void Configure_KeepsTheSilenceAlreadyCounted()
        {
            var server = new HeartbeatServer(1.5, 12);
            var lobby = new Lobby(server);
            GameClient pulled = lobby.Pull();
            Advance(lobby, 6);
            server.Configure(1.5, 4, lobby.Now);
            lobby.Advance();
            Assert.That(pulled.Session, Is.Null);
        }
    }
}
