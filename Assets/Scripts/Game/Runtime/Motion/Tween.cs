using System;
using UnityEngine;

namespace Game.Motion.Runtime
{
    public static class Tween
    {
        public static async Awaitable Run(float seconds, Action<float> apply)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                apply(elapsed);
                await Awaitable.NextFrameAsync();
                elapsed += Time.deltaTime;
            }

            apply(seconds);
        }

        public static float EaseOutCubic(float t)
        {
            var inverse = 1f - Mathf.Clamp01(t);
            return 1f - inverse * inverse * inverse;
        }

        public static float EaseInQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        public static float EaseOutBack(float t)
        {
            const float overshoot = 1.70158f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }
    }
}
