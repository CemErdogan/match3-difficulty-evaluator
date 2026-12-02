namespace Game.Flow.Runtime
{
    public sealed class PlayerOption
    {
        public const string HumanName = "you";

        public PlayerOption(string name, PlayerKind kind, int tierIndex = -1)
        {
            Name = name;
            Kind = kind;
            TierIndex = tierIndex;
        }

        public string Name { get; }
        public PlayerKind Kind { get; }
        public int TierIndex { get; }
    }
}
