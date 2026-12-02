using System;
using System.Collections.Generic;
using Unity.MLAgents.Actuators;

namespace Agents.Tests
{
    public sealed class RecordingActionMask : IDiscreteActionMask
    {
        private const int ExpectedBranch = 0;

        private readonly bool[] _enabled;

        public RecordingActionMask(int actionCount)
        {
            _enabled = new bool[actionCount];
            Array.Fill(_enabled, true);
        }

        public void SetActionEnabled(int branch, int actionIndex, bool isEnabled)
        {
            if (branch != ExpectedBranch)
            {
                throw new ArgumentException($"Unexpected branch {branch}.");
            }

            _enabled[actionIndex] = isEnabled;
        }

        public bool IsEnabled(int actionIndex)
        {
            return _enabled[actionIndex];
        }

        public HashSet<int> EnabledIndices()
        {
            var indices = new HashSet<int>();
            for (var i = 0; i < _enabled.Length; i++)
            {
                if (_enabled[i])
                {
                    indices.Add(i);
                }
            }

            return indices;
        }
    }
}
