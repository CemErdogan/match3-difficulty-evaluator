using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using UnityEngine;

namespace Project.Settings.Runtime
{
    [CreateAssetMenu(menuName = "Match3/Settings/Game Settings", fileName = "GameSettings")]
    public class GameSettings : ScriptableObject
    {
        [field: SerializeField] public ScoringRules Scoring { get; private set; } = new();
        [field: SerializeField] public ProceduralLevelSettings Procedural { get; private set; } = new();
        [field: SerializeField] public RewardSettings Rewards { get; private set; } = new();
    }
}
