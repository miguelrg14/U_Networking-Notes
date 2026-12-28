namespace NetworkingNotes.D04_Backpressure
{
    public readonly struct Delivery
    {
        public readonly int Client;
        public readonly StateUpdate Update;

        public Delivery(int client, StateUpdate update)
        {
            Client = client;
            Update = update;
        }
    }
}
