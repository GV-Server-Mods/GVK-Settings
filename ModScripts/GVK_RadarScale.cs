using System;

namespace GVK.Navigation
{
    /// <summary>
    /// The corner radar's range, rings, Expanded Close Range curve, ring numbers and size default. No game calls, so unit tests run it as it is.
    /// Distances are metres.
    /// </summary>
    public static class GvkRadarScale
    {
        public const double MIN_RANGE = 1000.0; // 0.5 km until 2026-12-26 (owner)
        public const double MAX_RANGE = 40000.0; // 30 km until 2026-12-26 (owner)
        public const double RANGE_STEP = 500.0;
        public const double DEFAULT_RANGE = 3000.0;
        public const int MAX_RINGS = 4; // Outer edge included (owner, 2026-12-26)

        public const float DEFAULT_SIZE = 1.5f; // Radar Size; 100% until 2026-12-26, when the owner found it too small
        public const int SIZE_VERSION = 1;      // Configs saved before then are version 0

        private static readonly double[] ROUND_STEPS = { 250.0, 500.0, 1000.0, 2000.0, 2500.0, 5000.0, 10000.0 };
        private static readonly double[] OTHER_STEPS = { 1500.0, 3000.0, 4000.0, 6000.0, 7500.0 };
        private static readonly double[] PRESETS = { 1500.0, 3000.0, 5000.0, 10000.0, 20000.0, 30000.0, 40000.0 };

        public static double ClampRange(double meters)
        {
            if (double.IsNaN(meters)) return DEFAULT_RANGE;
            return Math.Max(MIN_RANGE, Math.Min(MAX_RANGE, meters));
        }

        /// <summary>The slider's value: the nearest 500 m step inside the range limits.</summary>
        public static double SnapRange(double meters)
        {
            return ClampRange(Math.Round(ClampRange(meters) / RANGE_STEP) * RANGE_STEP);
        }

        /// <summary>The range key's next stop: the next preset above the range, back to the first after the last.</summary>
        public static double NextPreset(double range)
        {
            for (int i = 0; i < PRESETS.Length; i++)
                if (PRESETS[i] > range + 1.0) return PRESETS[i];
            return PRESETS[0];
        }

        /// <summary>
        /// Saved Radar Size: a config from before the 150% default still on 100% moves to it once; any other size,
        /// or 100% picked since, stays. Out of range loads as the default.
        /// </summary>
        public static float LoadSize(float saved, int savedVersion, float min, float max)
        {
            if (!(saved >= min && saved <= max)) return DEFAULT_SIZE;
            if (savedVersion < SIZE_VERSION && Math.Abs(saved - 1f) < 0.01f) return DEFAULT_SIZE;
            return saved;
        }

        /// <summary>
        /// A distance as a fraction of the radar radius: 0 at the centre, 1 at the range, more beyond it. Expanded Close
        /// Range is a square root, so near contacts spread out and equal rings close up toward the edge.
        /// </summary>
        public static double Normalize(double distance, double range, bool expanded)
        {
            if (!expanded) return distance / range;
            return Math.Sqrt(Math.Max(0.0, distance) / range);
        }

        /// <summary>
        /// Ring spacing, from steps of at least a quarter of the range: the first that divides the range evenly from
        /// 0.25, 0.5, 1, 2, 2.5, 5, 10 km, then from 1.5, 3, 4, 6, 7.5 km; else the one fitting the most rings.
        /// </summary>
        public static double LinearStep(double range)
        {
            double s = FirstEvenStep(range, ROUND_STEPS);
            if (s > 0.0) return s;
            s = FirstEvenStep(range, OTHER_STEPS);
            if (s > 0.0) return s;
            double best = 0.0;
            int bestCount = -1;
            for (int pass = 0; pass < 2; pass++)
            {
                double[] steps = pass == 0 ? ROUND_STEPS : OTHER_STEPS;
                for (int i = 0; i < steps.Length; i++)
                {
                    if (!IsStepAllowed(range, steps[i])) continue;
                    int count = InnerRingCount(range, steps[i]);
                    if (count > bestCount || (count == bestCount && steps[i] < best))
                    {
                        best = steps[i];
                        bestCount = count;
                    }
                }
            }
            return best > 0.0 ? best : range;
        }

        private static bool IsStepAllowed(double range, double step)
        {
            return step * MAX_RINGS >= range - 1e-6 && step < range - 1e-6;
        }

        private static double FirstEvenStep(double range, double[] steps)
        {
            for (int i = 0; i < steps.Length; i++)
            {
                double k = range / steps[i];
                if (IsStepAllowed(range, steps[i]) && Math.Abs(k - Math.Round(k)) < 1e-9) return steps[i];
            }
            return 0.0;
        }

        /// <summary>Rings inside the edge at every step, leaving out one under 3/4 of a step from the edge so none crowds it.</summary>
        private static int InnerRingCount(double range, double step)
        {
            int n = 0;
            while (n < MAX_RINGS - 1 && range - (n + 1) * step >= 0.75 * step - 1e-6) n++;
            return n;
        }

        /// <summary>
        /// Ring distances, nearest first, into rings (length MAX_RINGS or more); the last is the range. Returns the count.
        /// Both views share them: every LinearStep, leaving out a ring under 3/4 of a step from the edge.
        /// </summary>
        public static int GetRings(double range, double[] rings)
        {
            double step = LinearStep(range);
            int inner = InnerRingCount(range, step);
            int n = 0;
            for (int k = 1; k <= inner; k++)
                rings[n++] = k * step;
            rings[n++] = range;
            return n;
        }

        /// <summary>Kilometres to the nearest 0.1 without a trailing .0: "4.1", "30".</summary>
        public static string FormatKm(double meters)
        {
            long tenths = (long)Math.Round(meters / 100.0);
            return tenths % 10 == 0 ? (tenths / 10).ToString() : (tenths / 10) + "." + (tenths % 10);
        }

        /// <summary>Kilometres to the nearest 0.01 without trailing zeros: "0.25", "0.5", "5".</summary>
        private static string FormatKmFine(double meters)
        {
            long h = (long)Math.Round(meters / 10.0);
            long whole = h / 100, frac = h % 100;
            if (frac == 0) return whole.ToString();
            if (frac % 10 == 0) return whole + "." + (frac / 10);
            return whole + "." + (frac < 10 ? "0" : "") + frac;
        }

        /// <summary>A ring's number in km, without its unit: "0.25", "0.5", "10".</summary>
        public static string RingNumber(double distance)
        {
            return FormatKmFine(distance);
        }

        /// <summary>Half a digit's height in HUD Y units, from the width of "0": in the White font a digit is 19 units wide
        /// and its capitals 22 tall.</summary>
        public static double DigitHalfHeightHud(double zeroWidthHudX, double aspect)
        {
            return zeroWidthHudX * aspect * 11.0 / 19.0;
        }

        /// <summary>
        /// The ring numbers to show, bit i for ring i (nearest first). They sit on the line behind the arrow where each
        /// ring crosses it; lengths are radius units along that line (1 = the edge ring). The edge's number always shows;
        /// going inward, a number that would come within minGap of the one outside it, or of the arrow, is left off.
        /// </summary>
        public static int ShownNumbers(double[] fractions, int count, double halfHeight, double arrowHalf, double minGap)
        {
            if (count <= 0) return 0;
            int mask = 1 << (count - 1);
            double outerEdge = fractions[count - 1] - halfHeight;
            for (int i = count - 2; i >= 0; i--)
            {
                double f = fractions[i];
                if (outerEdge - (f + halfHeight) < minGap - 1e-9 || f - halfHeight - arrowHalf < minGap - 1e-9) continue;
                mask |= 1 << i;
                outerEdge = f - halfHeight;
            }
            return mask;
        }

        /// <summary>The header text for how far the player's grid can be seen: "SEEN 7.4 KM", "SEEN 400 M", "SEEN 0 KM".</summary>
        public static string SeenText(double radius)
        {
            if (radius < 5.0) return "SEEN 0 KM";
            if (radius < 995.0) return "SEEN " + (long)(Math.Round(radius / 10.0) * 10.0) + " M";
            return "SEEN " + FormatKm(radius) + " KM";
        }
    }
}
