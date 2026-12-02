using System;
using Unity.InferenceEngine;

namespace Agents.Learning.Runtime
{
    [Serializable]
    public class AgentTier
    {
        public string name;
        public ModelAsset model;
        public int trainingSteps;
    }
}
