using System;

namespace Match3.Episodes.Runtime
{
    public static class WilsonInterval
    {
        public const double Z95 = 1.959963984540054;

        public static (double low, double high) Of(int successes, int trials, double z = Z95)
        {
            if (trials == 0)
            {
                return (0.0, 1.0);
            }

            var p = (double)successes / trials;
            var z2 = z * z;
            var denominator = 1.0 + z2 / trials;
            var centre = (p + z2 / (2.0 * trials)) / denominator;
            var half = z * Math.Sqrt(p * (1.0 - p) / trials + z2 / (4.0 * trials * trials)) / denominator;
            return (Math.Max(0.0, centre - half), Math.Min(1.0, centre + half));
        }
    }
}
