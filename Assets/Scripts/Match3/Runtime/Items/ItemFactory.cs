using System;

namespace Match3.Items.Runtime
{
    public static class ItemFactory
    {
        public const int ColorCapacity = 10;

        private static readonly CubeItem[] Cubes = new CubeItem[ColorCapacity];
        private static readonly RocketItem HorizontalRocket = new(true);
        private static readonly RocketItem VerticalRocket = new(false);
        private static readonly BombItem BombInstance = new();
        private static readonly DiscoItem DiscoInstance = new();
        private static readonly BlockerItem[] Blockers = new BlockerItem[BlockerItem.MaxLayers];

        static ItemFactory()
        {
            for (var color = 0; color < ColorCapacity; color++)
            {
                Cubes[color] = new CubeItem(color);
            }

            for (var layers = 1; layers <= BlockerItem.MaxLayers; layers++)
            {
                Blockers[layers - 1] = new BlockerItem(layers);
            }
        }

        public static Item Cube(int color)
        {
            return Cubes[color];
        }

        public static Item Rocket(bool horizontal)
        {
            return horizontal ? HorizontalRocket : VerticalRocket;
        }

        public static Item Blocker(int layers)
        {
            return Blockers[layers - 1];
        }

        public static Item Create(ItemType type, int color)
        {
            switch (type)
            {
                case ItemType.Cube:
                    return Cubes[color];
                case ItemType.RocketHorizontal:
                    return HorizontalRocket;
                case ItemType.RocketVertical:
                    return VerticalRocket;
                case ItemType.Bomb:
                    return BombInstance;
                case ItemType.Disco:
                    return DiscoInstance;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        public static Item FromSymbol(char symbol)
        {
            if (BlockerItem.TryLayers(symbol, out var layers))
            {
                return Blockers[layers - 1];
            }

            switch (symbol)
            {
                case RocketItem.HorizontalSymbol:
                    return HorizontalRocket;
                case RocketItem.VerticalSymbol:
                    return VerticalRocket;
                case BombItem.BombSymbol:
                    return BombInstance;
                case DiscoItem.DiscoSymbol:
                    return DiscoInstance;
            }

            if (TryOffset(symbol, CubeItem.FirstSymbol, out var color))
            {
                return Cubes[color];
            }

            throw new FormatException($"Unknown item symbol '{symbol}'.");
        }

        private static bool TryOffset(char symbol, char first, out int color)
        {
            color = symbol - first;
            return color >= 0 && color < ColorCapacity;
        }
    }
}
