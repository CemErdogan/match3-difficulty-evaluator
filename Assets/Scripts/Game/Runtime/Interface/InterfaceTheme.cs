using Match3.Levels.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Interface.Runtime
{
    [CreateAssetMenu(menuName = "Match3/Game/Interface Theme", fileName = "InterfaceTheme")]
    public class InterfaceTheme : ScriptableObject
    {
        [field: SerializeField] public TMP_FontAsset HeadingFont { get; private set; }
        [field: SerializeField] public TMP_FontAsset BodyFont { get; private set; }
        [field: SerializeField] public Sprite Panel { get; private set; }
        [field: SerializeField] public Sprite ButtonIdle { get; private set; }
        [field: SerializeField] public Sprite ButtonActive { get; private set; }
        [field: SerializeField] public Color Chip { get; private set; } = new(0.910f, 0.929f, 0.965f, 1f);
        [field: SerializeField] public Color Press { get; private set; } = new(0.890f, 0.910f, 0.950f, 1f);
        [field: SerializeField] public Color Line { get; private set; } = new(0.835f, 0.855f, 0.902f, 1f);
        [field: SerializeField] public Color Accent { get; private set; } = new(0.110f, 0.624f, 0.843f, 1f);
        [field: SerializeField] public Color Text { get; private set; } = new(0.180f, 0.188f, 0.282f, 1f);
        [field: SerializeField] public Color Muted { get; private set; } = new(0.400f, 0.416f, 0.525f, 1f);
        [field: SerializeField] public Color ActiveText { get; private set; } = Color.white;
        [field: SerializeField] public Color Easy { get; private set; } = new(0.106f, 0.553f, 0.353f, 1f);
        [field: SerializeField] public Color Medium { get; private set; } = new(0.722f, 0.416f, 0f, 1f);
        [field: SerializeField] public Color Hard { get; private set; } = new(0.800f, 0.227f, 0.196f, 1f);
        [field: SerializeField] public Color Overlay { get; private set; } = new(0.078f, 0.110f, 0.200f, 0.55f);

        public Color For(DifficultyLabel label)
        {
            switch (label)
            {
                case DifficultyLabel.Easy:
                    return Easy;
                case DifficultyLabel.Medium:
                    return Medium;
                default:
                    return Hard;
            }
        }

        public ColorBlock Tint()
        {
            var block = ColorBlock.defaultColorBlock;
            block.normalColor = Color.white;
            block.highlightedColor = Press;
            block.selectedColor = Color.white;
            block.pressedColor = Press;
            return block;
        }
    }
}
