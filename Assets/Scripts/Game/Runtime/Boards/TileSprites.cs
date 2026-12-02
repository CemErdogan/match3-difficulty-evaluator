using Match3.Items.Runtime;
using UnityEngine;

namespace Game.Boards.Runtime
{
    [CreateAssetMenu(menuName = "Match3/Game/Tile Sprites", fileName = "TileSprites")]
    public class TileSprites : ScriptableObject
    {
        [field: SerializeField] public Sprite[] Colors { get; private set; }
        [field: SerializeField] public Sprite RocketHorizontal { get; private set; }
        [field: SerializeField] public Sprite RocketVertical { get; private set; }
        [field: SerializeField] public Sprite Bomb { get; private set; }
        [field: SerializeField] public Sprite Disco { get; private set; }
        [field: SerializeField] public Sprite[] Blockers { get; private set; }
        [field: SerializeField] public Sprite Cell { get; private set; }
        [field: SerializeField] public Sprite Backdrop { get; private set; }

        public Sprite BodyFor(Item item)
        {
            switch (item)
            {
                case BlockerItem blocker:
                    return Blockers[blocker.Layers - 1];
                case DiscoItem:
                    return Disco;
                case RocketItem rocket:
                    return rocket.IsHorizontal ? RocketHorizontal : RocketVertical;
                case BombItem:
                    return Bomb;
                default:
                    return Colors[item.Color];
            }
        }
    }
}
