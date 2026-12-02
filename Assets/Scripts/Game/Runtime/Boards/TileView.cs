using Match3.Items.Runtime;
using UnityEngine;

namespace Game.Boards.Runtime
{
    public class TileView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        public void Show(Item item, TileSprites sprites)
        {
            body.sprite = sprites.BodyFor(item);
            SetAlpha(1f);
        }

        public void SetAlpha(float alpha)
        {
            var color = body.color;
            color.a = alpha;
            body.color = color;
        }
    }
}
