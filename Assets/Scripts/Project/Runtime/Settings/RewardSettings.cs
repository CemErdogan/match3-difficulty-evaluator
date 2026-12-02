using System;

namespace Project.Settings.Runtime
{
    [Serializable]
    public class RewardSettings
    {
        public float progressWeight = 1f;
        public float winReward = 1f;
        public float movesLeftBonus = 0.5f;
    }
}
