namespace Match3.Items.Runtime
{
    public sealed class CubeItem : Item
    {
        public const char FirstSymbol = '0';

        public CubeItem(int color) : base(color)
        {
        }

        public override ItemType Type => ItemType.Cube;
        public override char Symbol => (char)(FirstSymbol + Color);
    }
}
