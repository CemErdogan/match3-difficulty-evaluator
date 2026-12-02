using System.Collections.Generic;
using UnityEngine;

namespace Agents.Learning.Runtime
{
    [CreateAssetMenu(menuName = "Match3/Agents/Agent Tier Catalog", fileName = "AgentTierCatalog")]
    public class AgentTierCatalog : ScriptableObject
    {
        [SerializeField] private AgentTier[] tiers;

        public IReadOnlyList<AgentTier> Tiers => tiers;
    }
}
