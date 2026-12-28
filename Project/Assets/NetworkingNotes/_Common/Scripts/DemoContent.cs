namespace NetworkingNotes
{
    public enum DemoMode { Without, With }
    public enum LogKind { Info, Good, Bad }

    /// <summary>Texts and diagrams of one demo. Filled once by Describe().</summary>
    public sealed class DemoContent
    {
        public string Title;
        public string Scenario;
        public string Problem, Solution, WhenNot;

        /// <summary>A null Without hides the mode switch.</summary>
        public ModeInfo Without, With;
    }

    /// <summary>What changes with the mode switch.</summary>
    public sealed class ModeInfo
    {
        public string Summary;
        public string Code;
        public Diagram Diagram;
    }
}
