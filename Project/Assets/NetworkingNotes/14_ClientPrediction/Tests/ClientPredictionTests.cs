using System;
using NUnit.Framework;

namespace NetworkingNotes.D14_ClientPrediction
{
    public sealed class ClientPredictionTests
    {
        private static readonly MoveInput right = new MoveInput(1f, 0f);
        private static readonly PlayerState start = new PlayerState(0f, 0f);

        [Test]
        public void Naive_MovesOnlyWhenTheAnswerArrives()
        {
            var client = new NaiveClient(start);
            var server = new AuthorityServer(start);
            var up = new SimulatedLink<InputMessage>(0.1, new Random(1));
            var down = new SimulatedLink<StateMessage>(0.1, new Random(2));
            var timer = new ReactionTimer();
            for (int i = 1; i <= 20; i++)
            {
                double now = i * Movement.StepSeconds;
                float before = client.State.X;
                up.Send(client.Press(right), now);
                foreach (InputMessage message in up.Receive(now)) server.Receive(message);
                down.Send(server.Message, now);
                foreach (StateMessage message in down.Receive(now)) client.Receive(message);
                timer.Step(true, client.State.X != before, now);
            }
            Assert.That(timer.Last, Is.GreaterThanOrEqualTo(0.19));
        }

        [Test]
        public void Predicted_MovesAtOnce()
        {
            var client = new PredictedClient(start);
            client.Press(right);
            Assert.That(client.State.X, Is.GreaterThan(0f));
            Assert.That(client.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void Predicted_AgreesWithTheServerWithoutCorrections()
        {
            var client = new PredictedClient(start);
            var server = new AuthorityServer(start);
            var down = new SimulatedLink<StateMessage>(0.1, new Random(2));
            var up = new SimulatedLink<InputMessage>(0.1, new Random(1));
            for (int i = 1; i <= 90; i++)
            {
                double now = i * Movement.StepSeconds;
                if (i <= 60) up.Send(client.Press(right), now);
                foreach (InputMessage message in up.Receive(now)) server.Receive(message);
                down.Send(server.Message, now);
                foreach (StateMessage message in down.Receive(now)) client.Receive(message);
            }
            Assert.That(client.Corrections, Is.Zero);
            Assert.That(client.PendingCount, Is.Zero);
            Assert.That(client.State.X, Is.EqualTo(server.State.X));
        }

        [Test]
        public void Predicted_ReplaysPendingInputsOnTopOfAPush()
        {
            var client = new PredictedClient(start);
            var server = new AuthorityServer(start);
            InputMessage first = client.Press(right);
            client.Press(right);
            client.Press(right);
            server.Receive(first);
            server.Push(0f, 1f);

            float error = client.Receive(server.Message);

            Assert.That(error, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(client.PendingCount, Is.EqualTo(2));
            Assert.That(client.State.Z, Is.EqualTo(1f));
            Assert.That(client.State.X, Is.EqualTo(3 * Movement.Speed / 30).Within(1e-4f));
            Assert.That(client.Corrections, Is.EqualTo(1));
        }

        [Test]
        public void Server_IgnoresARepeatedInput()
        {
            var server = new AuthorityServer(start);
            var message = new InputMessage(1, right);
            server.Receive(message);
            PlayerState once = server.State;
            server.Receive(message);
            Assert.That(server.State.X, Is.EqualTo(once.X));
        }

        [Test]
        public void PendingInputs_NumbersAndForgetsConfirmedOnes()
        {
            var pending = new PendingInputs<string>();
            Assert.That(pending.Add("a"), Is.EqualTo(1));
            pending.Add("b");
            pending.Add("c");
            pending.Confirm(2);
            pending.Confirm(1);
            Assert.That(pending, Is.EqualTo(new[] { "c" }));
            Assert.That(pending.Add("d"), Is.EqualTo(4));
        }
    }
}
