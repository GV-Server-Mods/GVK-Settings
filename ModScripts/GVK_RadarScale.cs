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

        public const double NEEDLE_LENGTH = 0.127; // Compass needle tip, outline included, in radii: 12.5 x 8 px at 150% on 1080p
        public const double NEEDLE_WIDTH = 0.081;
        public const double NEEDLE_GAP = 0.0204;   // Off the ring and what a needle steps round: 2 px at 150% on 1080p
        public const double MARK_HALF_WIDTH = 0.028; // RadarGrid.dds heading mark: columns 250-262, rows 6-18 of 512, ring radius 235.5
        public const double MARK_TOP = 1.062;

        /// <summary>
        /// The north needle's screen angle (radians clockwise from up) from the Y parts of the radar frame's unit vectors.
        /// North is the planet's -Y pole, where the compass ribbon reads N and the map's top is. False at a pole.
        /// </summary>
        public static bool NorthAngle(double upY, double fwdY, double rightY, out double angle)
        {
            angle = 0.0;
            if (1.0 - upY * upY < 1e-6) return false;
            angle = Math.Atan2(-rightY, -fwdY); // -Y projected on the tangent plane, read in the forward and right axes
            return true;
        }

        /// <summary>What a compass needle tip stays inside or clear of, in radii from the radar centre, Y up.</summary>
        public struct NeedleRoom
        {
            public double Gap;                               // Clearance, at least 1 px
            public double CardLeft, CardRight, CardHalfHeight; // CardLeft is the zone stripe's edge, as a positive distance
            public double NumberHalfWidth, NumberHalfHeight; // The edge number, centred on the ring below the centre
            public double SeenX0, SeenY0, SeenX1, SeenY1;    // SEEN's capitals, top left; empty (X1 < X0) when it is hidden
        }

        /// <summary>
        /// A compass needle tip at a screen angle (radians clockwise from up): the distance of its base from the centre,
        /// in radii. It sits just outside the edge ring and steps out only to clear the heading mark at the top or the edge
        /// number at the bottom, shortened where the card edge would cut it. Where it would touch the SIG readout, which reaches over
        /// the ring's top left, it sits just inside the ring instead, still pointing outward; on 5:4 windows a long
        /// readout can reach the ring itself, and there the needle keeps its outside spot.
        /// </summary>
        public static double PlaceNeedle(double angle, ref NeedleRoom room, out double length)
        {
            double ux = Math.Sin(angle), uy = Math.Cos(angle);
            double d = 1.0 + room.Gap;
            for (int i = 0; i < 80 && NeedleHits(ux, uy, d, NEEDLE_LENGTH, ref room); i++)
                d += room.Gap * 0.25;
            double fit = double.MaxValue;
            if (ux > 1e-9) fit = room.CardRight / ux;
            else if (ux < -1e-9) fit = room.CardLeft / -ux;
            if (Math.Abs(uy) > 1e-9) fit = Math.Min(fit, room.CardHalfHeight / Math.Abs(uy));
            length = Math.Max(0.0, Math.Min(NEEDLE_LENGTH, fit - d));
            double inside = 1.0 - room.Gap - NEEDLE_LENGTH;
            if (NeedleTouchesSeen(ux, uy, d, length, ref room) && !NeedleTouchesSeen(ux, uy, inside, NEEDLE_LENGTH, ref room))
            {
                length = NEEDLE_LENGTH;
                d = inside;
            }
            return d;
        }

        /// <summary>Whether the needle's box touches SEEN's line.</summary>
        public static bool NeedleTouchesSeen(double ux, double uy, double d, double length, ref NeedleRoom room)
        {
            if (room.SeenX1 <= room.SeenX0) return false;
            double x0, y0, x1, y1;
            NeedleBounds(ux, uy, d, length, out x0, out y0, out x1, out y1);
            return x0 < room.SeenX1 + room.Gap && x1 > room.SeenX0 - room.Gap && y0 < room.SeenY1 + room.Gap && y1 > room.SeenY0 - room.Gap;
        }

        /// <summary>The box round a needle tip whose base is d radii out along (ux, uy), Y up.</summary>
        public static void NeedleBounds(double ux, double uy, double d, double length, out double x0, out double y0, out double x1, out double y1)
        {
            double hw = NEEDLE_WIDTH * 0.5;
            double bx = d * ux, by = d * uy, vx = uy * hw, vy = -ux * hw, tx = (d + length) * ux, ty = (d + length) * uy;
            x0 = Math.Min(tx, Math.Min(bx - vx, bx + vx));
            x1 = Math.Max(tx, Math.Max(bx - vx, bx + vx));
            y0 = Math.Min(ty, Math.Min(by - vy, by + vy));
            y1 = Math.Max(ty, Math.Max(by - vy, by + vy));
        }

        private static bool NeedleHits(double ux, double uy, double d, double length, ref NeedleRoom room)
        {
            double x0, y0, x1, y1, g = room.Gap;
            NeedleBounds(ux, uy, d, length, out x0, out y0, out x1, out y1);
            bool mark = x0 < MARK_HALF_WIDTH + g && x1 > -MARK_HALF_WIDTH - g && y1 > 1.0 - g && y0 < MARK_TOP + g;
            bool number = x0 < room.NumberHalfWidth + g && x1 > -room.NumberHalfWidth - g
                && y0 < -1.0 + room.NumberHalfHeight + g && y1 > -1.0 - room.NumberHalfHeight - g;
            return mark || number;
        }

        /// <summary>The header text for how far the player's grid can be seen: "7.4 KM SIG", "400 M SIG", "0 KM SIG".</summary>
        public static string SeenText(double radius)
        {
            if (radius < MIN_SIGNAL) return "0 KM SIG";
            if (radius < 995.0) return (long)(Math.Round(radius / 10.0) * 10.0) + " M SIG";
            return FormatKm(radius) + " KM SIG";
        }

        public const double MIN_SIGNAL = 5.0;             // Below this the readout says 0 KM and there is no ring
        public const double SIGNAL_DOT = 0.00139;         // Signal ring dot per Radar Size, HUD X: 2 px at 150% on 1080p
        public const double SIGNAL_DOT_SPACING = 0.00417; // 6 px at 150% on 1080p
        public const double SIGNAL_DOT_EDGE = 1.75;       // radar_dot.dds: its dark rim as a multiple of the grey disc
        public const double SIGNAL_DOT_SPRITE = 1.25;     // The round dot is drawn this much past its rim's width so it weighs what the old squares did
        public const int SIGNAL_MIN_DOTS = 12;

        // radar_ring_64/128/256.dds (tools/radar_rings.py): texture size and line width in texels, 1 px when drawn 64, 128, 256 px across
        public static readonly int[] RING_TEXTURE_SIZE = { 256, 256, 512 };
        public static readonly int[] RING_TEXTURE_LINE = { 4, 2, 2 };
        public const double RING_INSET = 2.0; // Texels from the line's outer edge to the border

        /// <summary>
        /// The signal ring's radius as a fraction of the radar radius, or -1 when it is hidden: on foot (signal -1),
        /// nothing broadcasting, or the signal past the range.
        /// </summary>
        public static double SignalRingFraction(double signal, double range, bool expanded)
        {
            if (!(signal >= MIN_SIGNAL) || signal > range) return -1.0;
            return Normalize(signal, range, expanded);
        }

        /// <summary>Dots round a ring of this length, about spacing apart and at least SIGNAL_MIN_DOTS.</summary>
        public static int RingDotCount(double length, double spacing)
        {
            if (!(length > 0.0) || !(spacing > 0.0)) return 0;
            return Math.Max(SIGNAL_MIN_DOTS, (int)(length / spacing));
        }

        /// <summary>
        /// The ring texture whose line lands nearest 1 px for a ring radiusPx pixels round, the sprite's width in pixels
        /// that puts the line at that radius, and the line's width in pixels then.
        /// </summary>
        public static int RingTexture(double radiusPx, out double sizePx, out double linePx)
        {
            int best = 0;
            sizePx = linePx = 0.0;
            double bestMiss = double.MaxValue;
            for (int i = 0; i < RING_TEXTURE_SIZE.Length; i++)
            {
                int n = RING_TEXTURE_SIZE[i], t = RING_TEXTURE_LINE[i];
                double size = radiusPx * n / (n * 0.5 - t * 0.5 - RING_INSET);
                double line = t * size / n;
                double miss = Math.Abs(Math.Log(line));
                if (!(miss < bestMiss)) continue;
                best = i;
                bestMiss = miss;
                sizePx = size;
                linePx = line;
            }
            return best;
        }

        /// <summary>The alpha that gives a line thinner than 1 px the same weight as a 1 px line at alpha.</summary>
        public static float RingLineAlpha(float alpha, double linePx)
        {
            return linePx > 0.0 ? (float)Math.Min(1.0, alpha / Math.Min(1.0, linePx)) : alpha;
        }

        /// <summary>
        /// Point i of count on the ground circle round the ground point under unit direction (ux, uy, uz) from the planet's
        /// centre, an arc of angle radians away (the signal over the planet's radius), as a unit direction.
        /// </summary>
        public static void GroundRingPoint(double ux, double uy, double uz, double angle, int i, int count,
            out double x, out double y, out double z)
        {
            // Basis across the ground point: Y is the pole, so near a pole build it from X instead
            double ax = 0.0, ay = 1.0, az = 0.0;
            if (Math.Abs(uy) >= 0.9) { ax = 1.0; ay = 0.0; }
            double e1x = ay * uz - az * uy, e1y = az * ux - ax * uz, e1z = ax * uy - ay * ux;
            double len = Math.Sqrt(e1x * e1x + e1y * e1y + e1z * e1z);
            e1x /= len; e1y /= len; e1z /= len;
            double e2x = uy * e1z - uz * e1y, e2y = uz * e1x - ux * e1z, e2z = ux * e1y - uy * e1x;
            double a = 2.0 * Math.PI * i / count;
            double c = Math.Cos(angle), s = Math.Sin(angle), ca = Math.Cos(a), sa = Math.Sin(a);
            x = ux * c + (e1x * ca + e2x * sa) * s;
            y = uy * c + (e1y * ca + e2y * sa) * s;
            z = uz * c + (e1z * ca + e2z * sa) * s;
        }
    }
}
