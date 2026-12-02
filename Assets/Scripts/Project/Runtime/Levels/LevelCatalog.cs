using System.Collections.Generic;
using Match3.Levels.Runtime;
using UnityEngine;

namespace Project.Levels.Runtime
{
    [CreateAssetMenu(menuName = "Match3/Levels/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        [SerializeField] private TextAsset[] levels;

        private List<LevelData> _cache;

        public IReadOnlyList<LevelData> Levels => _cache ??= Parse();

        private List<LevelData> Parse()
        {
            var parsed = new List<LevelData>(levels.Length);
            foreach (var file in levels)
            {
                parsed.Add(JsonUtility.FromJson<LevelData>(file.text));
            }

            return parsed;
        }

        private void OnValidate()
        {
            _cache = null;
        }
    }
}
