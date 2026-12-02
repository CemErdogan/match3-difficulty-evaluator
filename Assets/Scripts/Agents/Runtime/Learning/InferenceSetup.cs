using Unity.MLAgents.Policies;

namespace Agents.Learning.Runtime
{
    public static class InferenceSetup
    {
        public static void UseModel(Match3Agent agent, AgentTier tier)
        {
            var behavior = agent.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = AgentObservations.BehaviorName;
            behavior.BehaviorType = BehaviorType.InferenceOnly;
            behavior.DeterministicInference = false;
            behavior.Model = tier.model;
            if (agent.isActiveAndEnabled)
            {
                agent.SetModel(AgentObservations.BehaviorName, tier.model);
            }
        }
    }
}
