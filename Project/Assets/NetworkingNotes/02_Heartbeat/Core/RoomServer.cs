using System.Collections.Generic;

namespace NetworkingNotes.D02_Heartbeat
{
    /// <summary>A game room with a fixed number of places. It reads its players and lets each session decide.</summary>
    public abstract class RoomServer
    {
        public const int Places = 6;

        protected readonly List<Session> sessions = new List<Session>();

        public IReadOnlyList<Session> Sessions => sessions;

        public bool TryJoin(GameClient client, double now)
        {
            if (sessions.Count >= Places) return false;
            client.Session = Open(client, now);
            sessions.Add(client.Session);
            return true;
        }

        /// <summary>Returns the sessions it closed.</summary>
        public List<Session> Step(double now)
        {
            var closed = new List<Session>();
            foreach (Session session in sessions)
            {
                Connection connection = session.Connection;
                if (connection.Receive(connection.ToServer, session.Client, now).Count > 0) session.Heard(now);
                HeartbeatAction action = session.Check(now);
                if (action == HeartbeatAction.SendPing) connection.Send(connection.ToClient, Signal.Ping, session.Client, now);
                if (action == HeartbeatAction.Close) closed.Add(session);
            }
            foreach (Session session in closed)
            {
                sessions.Remove(session);
                session.Client.Session = null;
            }
            return closed;
        }

        protected abstract Session Open(GameClient client, double now);
    }
}
