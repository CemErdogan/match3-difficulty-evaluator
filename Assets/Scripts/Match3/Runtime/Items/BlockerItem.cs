namespace Match3.Items.Runtime
{
    public sealed class BlockerItem : Item
    {
        public const char FirstLetter = 'X';
        public const int MaxLayers = 3;

        public BlockerItem(int layers) : base(NoColor)
        {
            Layers = layers;
        }

        public int Layers { get; }
        public override ItemType Type => ItemType.Blocker;
        public override char Symbol => (char)(FirstLetter + Layers - 1);

        public static bool TryLayers(char symbol, out int layers)
        {
            layers = symbol - FirstLetter + 1;
            return layers >= 1 && layers <= MaxLayers;
        }
    }
}
