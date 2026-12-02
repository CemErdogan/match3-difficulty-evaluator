using Match3.Levels.Runtime;
using TMPro;
using UnityEngine;

namespace Game.Interface.Runtime
{
    public class DifficultyChip : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private InterfaceTheme theme;

        public void Show(DifficultyLabel difficulty)
        {
            label.text = difficulty.ToString().ToLowerInvariant();
            label.color = theme.For(difficulty);
        }
    }
}
