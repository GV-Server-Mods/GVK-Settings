using System;

namespace GVK.Navigation
{
    /// <summary>
    /// The corner radar's range, rings and log curve. No game calls, so unit tests run it as it is.
    /// Distances are metres.
    /// </summary>
    public static class GvkRadarScale
    {
        public const double MIN_RANGE = 500.0;
        public const double MAX_RANGE = 30000.0;
        public const double RANGE_STEP = 500.0;
        public const double DEFAULT_RANGE = 3000.0;
        public const int MAX_RINGS = 4; // Outer edge included (owner, 2026-12-26)

        private static readonly double[] ROUND_STEPS = { 250.0, 500.0, 1000.0, 2000.0, 2500.0, 5000.0, 10000.0 };
        private static readonly double[] OTHER_STEPS = { 1500.0, 3000.0, 4000.0, 6000.0, 7500.0 };
        private static readonly double[] NICE_MANTISSAS = { 1.0, 2.0, 3.0, 5.0 };
        // Log view at 30 km: 300 m (the knee), 1 km, 5 km; scaled to any range before rounding
        private static readonly double[] LOG_RING_FRACTIONS = { 0.01, 0.0316227766, 0.177827941 };
        private static readonly double[] PRESETS = { 1500.0, 3000.0, 5000.0, 10000.0, 20000.0, 30000.0 };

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
        /// A distance as a fraction of the radar radius: 0 at the centre, 1 at the range, more beyond it. Log view
        /// keeps the 30 km curve's shape at every range: linear to range/100 at a third, then log10 to the edge.
        /// </summary>
        public static double Normalize(double distance, double range, bool log)
        {
            if (!log) return distance / range;
            double knee = range * 0.01;
            if (distance <= knee) return distance / knee / 3.0;
            return (1.0 + Math.Log10(distance / knee)) / 3.0;
        }

        /// <summary>
        /// The normal view's ring spacing, from steps of at least a quarter of the range: the first that divides the range
        /// evenly from 0.25, 0.5, 1, 2, 2.5, 5, 10 km, then from 1.5, 3, 4, 6, 7.5 km; else the one fitting the most rings.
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
        /// Normal view: every LinearStep, leaving out a ring under 3/4 of a step from the edge so none crowds it.
        /// Log view: the 30 km rings scaled to the range and rounded to 1, 2, 3 or 5 times a power of ten.
        /// </summary>
        public static int GetRings(double range, bool log, double[] rings)
        {
            int n = 0;
            if (log)
            {
                double prev = 0.0;
                for (int i = 0; i < LOG_RING_FRACTIONS.Length; i++)
                {
                    double v = RoundNice(range * LOG_RING_FRACTIONS[i]);
                    if (v <= prev || v >= range) continue;
                    rings[n++] = v;
                    prev = v;
                }
            }
            else
            {
                double step = LinearStep(range);
                int inner = InnerRingCount(range, step);
                for (int k = 1; k <= inner; k++)
                    rings[n++] = k * step;
            }
            rings[n++] = range;
            return n;
        }

        /// <summary>The nearest of 1, 2, 3 or 5 times a power of ten, by ratio.</summary>
        public static double RoundNice(double v)
        {
            if (v <= 0.0) return 0.0;
            double best = v, bestErr = double.MaxValue;
            double p = Math.Pow(10.0, Math.Floor(Math.Log10(v)) - 1.0);
            for (int e = 0; e < 3; e++, p *= 10.0)
            {
                for (int m = 0; m < NICE_MANTISSAS.Length; m++)
                {
                    double c = NICE_MANTISSAS[m] * p;
                    double err = Math.Abs(Math.Log(v / c));
                    if (err < bestErr - 1e-9)
                    {
                        best = c;
                        bestErr = err;
                    }
                }
            }
            return best;
        }

        /// <summary>Kilometres to the nearest 0.1 without a trailing .0: "4.1", "30".</summary>
        public static string FormatKm(double meters)
        {
            long tenths = (long)Math.Round(meters / 100.0);
            return tenths % 10 == 0 ? (tenths / 10).ToString() : (tenths / 10) + "." + (tenths % 10);
        }

        /// <summary>Kilometres to the nearest 0.01 without trailing zeros: "0.25", "0.3", "5".</summary>
        private static string FormatKmFine(double meters)
        {
            long h = (long)Math.Round(meters / 10.0);
            long whole = h / 100, frac = h % 100;
            if (frac == 0) return whole.ToString();
            if (frac % 10 == 0) return whole + "." + (frac / 10);
            return whole + "." + (frac < 10 ? "0" : "") + frac;
        }

        /// <summary>The corner label for the rings: "RINGS 2 KM" (the spacing) or, in log view, "RINGS 0.3, 1, 5 KM".</summary>
        public static string RingText(double range, bool log, double[] rings, int count)
        {
            if (!log)
            {
                double step = LinearStep(range);
                return count < 2 ? string.Empty : step < 1000.0 ? "RINGS " + (long)Math.Round(step) + " M" : "RINGS " + FormatKmFine(step) + " KM";
            }
            if (count < 2) return string.Empty;
            bool meters = rings[count - 2] < 1000.0;
            string text = "RINGS ";
            for (int i = 0; i < count - 1; i++)
            {
                if (i > 0) text += ", ";
                text += meters ? ((long)Math.Round(rings[i])).ToString() : FormatKmFine(rings[i]);
            }
            return text + (meters ? " M" : " KM");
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
