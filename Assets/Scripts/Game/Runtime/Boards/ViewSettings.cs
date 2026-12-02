using UnityEngine;

namespace Game.Boards.Runtime
{
    [CreateAssetMenu(menuName = "Match3/Game/View Settings", fileName = "ViewSettings")]
    public class ViewSettings : ScriptableObject
    {
        [field: SerializeField] public float CellSize { get; private set; } = 1f;
        [field: SerializeField] public float TileScale { get; private set; } = 0.86f;
        [field: SerializeField] public float SwapSeconds { get; private set; } = 0.14f;
        [field: SerializeField] public float ClearSeconds { get; private set; } = 0.16f;
        [field: SerializeField] public float FallSecondsPerCell { get; private set; } = 0.055f;
        [field: SerializeField] public float MinFallSeconds { get; private set; } = 0.12f;
        [field: SerializeField] public float SpawnStagger { get; private set; } = 0.03f;
        [field: SerializeField] public float PopSeconds { get; private set; } = 0.18f;
        [field: SerializeField] public float ShuffleSeconds { get; private set; } = 0.35f;
        [field: SerializeField] public float AiThinkSeconds { get; private set; } = 0.25f;
        [field: SerializeField] public float SwipeThresholdCells { get; private set; } = 0.35f;
        [field: SerializeField] public float BoardMarginCells { get; private set; } = 0.6f;
        [field: SerializeField] public float HudMarginCells { get; private set; } = 2.2f;
        [field: SerializeField] public Color CellTint { get; private set; } = new(1f, 1f, 1f, 0.62f);
        [field: SerializeField] public Color Background { get; private set; } = new(0.82f, 0.93f, 0.98f, 1f);
    }
}
