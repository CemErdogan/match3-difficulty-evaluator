using System;
using Match3.Levels.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Interface.Runtime
{
    public class LevelCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text details;
        [SerializeField] private DifficultyChip chip;

        public void Bind(LevelData level, Action<LevelData> onClick)
        {
            title.text = level.displayName;
            details.text = level.goalType == GoalType.Score
                ? string.Format(InterfaceText.LevelMetaScore, level.width, level.height, level.colorCount, level.moveLimit, level.targetScore)
                : string.Format(InterfaceText.LevelMetaCollect, level.width, level.height, level.colorCount, level.moveLimit);
            chip.Show(level.designerLabel);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick(level));
        }
    }
}
