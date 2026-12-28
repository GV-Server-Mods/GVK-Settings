using System;
using System.Collections.Generic;
using System.Linq;
using GVK.Navigation;
using Xunit;

namespace GVKSettings.Tests
{
    /// <summary>The corner radar's range, rings, Expanded Close Range curve, ring numbers and size default, with the owner's examples from 2026-12-26.</summary>
    public class RadarScaleTests
    {
        static double[] Rings(double rangeKm)
        {
            var rings = new double[GvkRadarScale.MAX_RINGS];
            int n = GvkRadarScale.GetRings(rangeKm * 1000.0, rings);
            return rings.Take(n).Select(m => m / 1000.0).ToArray();
        }

        static IEnumerable<double> SliderSteps()
        {
            for (int i = 2; i <= 80; i++) yield return i * 0.5;
        }

        [Theory]
        [InlineData(3.0, new[] { 1.0, 2.0, 3.0 })]
        [InlineData(8.0, new[] { 2.0, 4.0, 6.0, 8.0 })]
        [InlineData(20.0, new[] { 5.0, 10.0, 15.0, 20.0 })]
        [InlineData(30.0, new[] { 10.0, 20.0, 30.0 })]
        [InlineData(40.0, new[] { 10.0, 20.0, 30.0, 40.0 })]
        [InlineData(1.5, new[] { 0.5, 1.0, 1.5 })]
        [InlineData(1.0, new[] { 0.25, 0.5, 0.75, 1.0 })]
        [InlineData(4.5, new[] { 1.5, 3.0, 4.5 })]
        [InlineData(12.0, new[] { 3.0, 6.0, 9.0, 12.0 })]
        [InlineData(7.0, new[] { 2.0, 4.0, 7.0 })]
        public void RingsMatchTheOwnersExamples(double rangeKm, double[] expected)
        {
            Assert.Equal(expected, Rings(rangeKm));
        }

        [Fact]
        public void EveryRangeHasAtMostFourEvenRingsAndNoneCrowdsTheEdgeInNormalView()
        {
            foreach (double km in SliderSteps())
            {
                var rings = Rings(km);
                Assert.InRange(rings.Length, 2, GvkRadarScale.MAX_RINGS);
                Assert.Equal(km, rings[rings.Length - 1], 6);
                double step = GvkRadarScale.LinearStep(km * 1000.0) / 1000.0;
                for (int i = 0; i < rings.Length - 1; i++) Assert.Equal((i + 1) * step, rings[i], 6);
                Assert.True(1.0 - rings[rings.Length - 2] / km >= 0.15, $"{km} km: ring at {rings[rings.Length - 2]} km crowds the edge");
            }
        }

        [Fact]
        public void ExpandedCloseRangeIsASquareRootOfTheRange()
        {
            Assert.Equal(1.0, GvkRadarScale.Normalize(30000.0, 30000.0, true), 9);
            Assert.Equal(0.5, GvkRadarScale.Normalize(7500.0, 30000.0, true), 9);
            Assert.Equal(Math.Sqrt(2.0 / 3.0), GvkRadarScale.Normalize(20000.0, 30000.0, true), 9);
            Assert.Equal(0.5, GvkRadarScale.Normalize(2000.0, 8000.0, true), 9);
            Assert.Equal(0.0, GvkRadarScale.Normalize(0.0, 8000.0, true), 9);
            Assert.True(GvkRadarScale.Normalize(40000.0, 30000.0, true) > 1.0);
            Assert.Equal(0.5, GvkRadarScale.Normalize(4000.0, 8000.0, false), 9);
        }

        [Fact]
        public void DesignDocRingTableMatchesTheCode()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir, "setk.ini"))) dir = System.IO.Path.GetDirectoryName(dir);
            Assert.NotNull(dir);
            var rows = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "Docs", "design", "zone-nav-hud.md"))
                .Select(l => l.Trim()).Where(l => l.StartsWith("| ") && char.IsDigit(l[2])).ToList();
            Assert.Equal(79, rows.Count);
            var screen = new Screen(1920, 1080, GvkRadarScale.DEFAULT_SIZE);
            foreach (string row in rows)
            {
                string[] cells = row.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                double km = double.Parse(cells[0], System.Globalization.CultureInfo.InvariantCulture);
                Assert.Equal(string.Join(", ", Rings(km).Select(Km)), cells[1]);
                Assert.Equal(screen.NumberedRings(km * 1000.0, false), cells[2]);
                Assert.Equal(screen.NumberedRings(km * 1000.0, true), cells[3]);
            }
        }

        static string Km(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

        [Theory]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        [InlineData(3840, 2160)]
        [InlineData(1920, 1200)]
        [InlineData(2560, 1080)]
        [InlineData(1600, 1200)]
        [InlineData(1280, 1024)]
        public void RingNumbersNeverTouchAtAnyRangeOrSize(int width, int height)
        {
            var bad = new List<string>();
            foreach (float size in new[] { 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f })
            {
                var screen = new Screen(width, height, size);
                foreach (double km in SliderSteps())
                    foreach (bool expanded in new[] { false, true })
                    {
                        string why = screen.Check(km * 1000.0, expanded);
                        if (why != null) bad.Add($"{size:P0} {km} km{(expanded ? " expanded" : "")}: {why}");
                    }
            }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        [Theory]
        [InlineData(3.0, false, "1, 2, 3")]
        [InlineData(8.0, true, "2, 4, 6, 8")]
        [InlineData(12.0, false, "3, 6, 9, 12")]
        [InlineData(20.0, false, "5, 10, 15, 20")]
        [InlineData(30.0, true, "10, 20, 30")]
        [InlineData(40.0, false, "10, 20, 30, 40")]
        [InlineData(9.5, true, "2.5, 5, 9.5")]
        [InlineData(28.5, true, "7.5, 15, 28.5")]
        public void NumberedRingsAtTheDefaultSize(double km, bool expanded, string expected)
        {
            Assert.Equal(expected, new Screen(1920, 1080, GvkRadarScale.DEFAULT_SIZE).NumberedRings(km * 1000.0, expanded));
        }

        [Theory]
        [InlineData(new[] { 0.5, 0.95, 1.0 }, 0b101)] // 0.95 would touch the edge number: the edge stays
        [InlineData(new[] { 0.15, 1.0 }, 0b10)]       // 0.15 would touch the arrow
        [InlineData(new[] { 0.25, 0.5, 0.75, 1.0 }, 0b1111)]
        [InlineData(new[] { 0.7, 0.8, 0.9, 1.0 }, 0b1010)]
        public void ANumberThatWouldTouchIsLeftOffAndTheEdgeStays(double[] fractions, int mask)
        {
            Assert.Equal(mask, GvkRadarScale.ShownNumbers(fractions, fractions.Length, 0.04, 0.1, 0.03));
        }

        /// <summary>
        /// The radar card at one window size and Radar Size, as BuildScreenSpaceMinimap and AddRingNumbers lay it out, in
        /// fractions of the radius down the line behind the arrow. Text sizes come from the game's White font
        /// (Content/Fonts/white/FontDataPA.xml: advance widths, 1 unit between letters, digits 22 units tall), sized as
        /// GvkScreenLayer.MeasureTextScale sizes it: "0123456789NESW" is 0.13854 of the window height at text scale 1.
        /// </summary>
        public sealed class Screen
        {
            static readonly Dictionary<char, int> ADVANCE = new Dictionary<char, int>
            {
                { '0', 19 }, { '1', 9 }, { '2', 19 }, { '3', 17 }, { '4', 19 }, { '5', 19 }, { '6', 19 }, { '7', 16 },
                { '8', 19 }, { '9', 19 }, { '.', 9 }, { 'N', 21 }, { 'E', 18 }, { 'S', 21 }, { 'W', 31 },
                { 'K', 17 }, { 'M', 26 }, { 'I', 8 }, { 'G', 20 }, { ' ', 8 },
            };

            readonly double arrowHalf, minGap, halfHeight, cardEdge;
            readonly double radiusX, radiusY, unitHudX, aspect, cardLeft, cardRight, needleGap;
            readonly double seenX0, seenX1, seenY0, seenY1;

            public Screen(int width, int height, float s)
            {
                double aspect = (double)width / height;
                double cardHeight = 0.312 * s * 0.5 * aspect;
                radiusY = cardHeight * 0.95 * 0.5 * (235.5 / 256.0);
                radiusX = radiusY / aspect;
                unitHudX = 0.46 * s * (0.13854 * height / Units("0123456789NESW")) / width * 2.0;
                arrowHalf = 0.017 * s * 0.5 / radiusX;
                minGap = 3.0 * Math.Max(1.0, Math.Round(height / 1080.0)) * 2.0 / height / radiusY;
                halfHeight = 11.0 * unitHudX * aspect / radiusY;
                cardEdge = (cardHeight * 0.5 + 0.004 * s * aspect) / radiusY;
                this.aspect = aspect;
                double bgWidth = cardHeight * 0.95 / aspect + 0.024 * s;
                cardLeft = (bgWidth * 0.5 - 0.0075 * s) / radiusX;
                cardRight = bgWidth * 0.5 / radiusX;
                needleGap = Math.Max(GvkRadarScale.NEEDLE_GAP, 2.0 / height / radiusY);
                // SEEN's capitals, top left, at its longest likely text: 8.8 to 30.8 font units below its anchor
                seenX0 = (-bgWidth * 0.5 + 0.012 * s) / radiusX;
                seenX1 = seenX0 + Units("12.5 KM SIG") * unitHudX / radiusX;
                double seenTop = cardEdge - 0.006 * s / radiusY;
                seenY1 = seenTop - 8.8 * unitHudX / radiusX;
                seenY0 = seenTop - 30.8 * unitHudX / radiusX;
            }

            GvkRadarScale.NeedleRoom Room(double range, bool seen)
            {
                var room = new GvkRadarScale.NeedleRoom
                {
                    Gap = needleGap, CardLeft = cardLeft, CardRight = cardRight, CardHalfHeight = cardEdge,
                    NumberHalfWidth = Units(GvkRadarScale.RingNumber(range)) * unitHudX * 0.5 / radiusX, NumberHalfHeight = halfHeight
                };
                if (seen)
                {
                    room.SeenX0 = seenX0;
                    room.SeenX1 = seenX1;
                    room.SeenY0 = seenY0;
                    room.SeenY1 = seenY1;
                }
                return room;
            }

            /// <summary>Why a compass needle at this screen angle is wrong for the range's edge number, or null.</summary>
            public int SeenTouches;

            public string CheckNeedle(double range, double angle, bool seen)
            {
                var room = Room(range, seen);
                double length, x0, y0, x1, y1;
                double ux = Math.Sin(angle), uy = Math.Cos(angle);
                double d = GvkRadarScale.PlaceNeedle(angle, ref room, out length);
                GvkRadarScale.NeedleBounds(ux, uy, d, length, out x0, out y0, out x1, out y1);
                if (length < 0.6 * GvkRadarScale.NEEDLE_LENGTH) return $"shortened to {length / GvkRadarScale.NEEDLE_LENGTH:P0}";
                if (x0 < -cardLeft - 1e-9 || x1 > cardRight + 1e-9 || y0 < -cardEdge - 1e-9 || y1 > cardEdge + 1e-9) return "off the card";
                if (GvkRadarScale.NeedleTouchesSeen(ux, uy, d, length, ref room))
                {
                    // Only where a long SIG readout reaches the ring itself (5:4): inside the ring would touch it too
                    if (aspect > 1.3 || !GvkRadarScale.NeedleTouchesSeen(ux, uy, 1.0 - needleGap - GvkRadarScale.NEEDLE_LENGTH, GvkRadarScale.NEEDLE_LENGTH, ref room))
                        return "touches SEEN";
                    SeenTouches++;
                }
                if (d < 1.0)
                {
                    if (d + length > 1.0 - needleGap + 1e-9) return "inside the ring but on it";
                    var bare = Room(range, false);
                    double outside, l2;
                    outside = GvkRadarScale.PlaceNeedle(angle, ref bare, out l2);
                    if (!GvkRadarScale.NeedleTouchesSeen(ux, uy, outside, l2, ref room)) return "inside the ring with SEEN clear";
                    return null;
                }
                if (d < 1.0 + needleGap - 1e-9) return "on the edge ring";
                double g = needleGap - 1e-9;
                if (x0 < GvkRadarScale.MARK_HALF_WIDTH + g && x1 > -GvkRadarScale.MARK_HALF_WIDTH - g && y0 < GvkRadarScale.MARK_TOP + g && y1 > 1.0 - g)
                    return "touches the heading mark";
                if (x0 < room.NumberHalfWidth + g && x1 > -room.NumberHalfWidth - g && y0 < -1.0 + halfHeight + g && y1 > -1.0 - halfHeight - g)
                    return "touches the edge number";
                return null;
            }

            /// <summary>How far past its spot just outside the ring the needle's base sits, in radii (negative: inside the ring).</summary>
            public double NeedlePush(double range, double angle, bool seen)
            {
                var room = Room(range, seen);
                double length;
                return GvkRadarScale.PlaceNeedle(angle, ref room, out length) - 1.0 - needleGap;
            }

            static int Units(string text) => text.Sum(c => ADVANCE[c]) + text.Length - 1;

            int Lay(double range, bool expanded, double[] f, string[] numbers)
            {
                var rings = new double[GvkRadarScale.MAX_RINGS];
                int count = GvkRadarScale.GetRings(range, rings);
                for (int i = 0; i < count; i++)
                {
                    f[i] = GvkRadarScale.Normalize(rings[i], range, expanded);
                    numbers[i] = GvkRadarScale.RingNumber(rings[i]);
                }
                return count;
            }

            public string Check(double range, bool expanded)
            {
                double[] f = new double[4];
                string[] numbers = new string[4];
                int count = Lay(range, expanded, f, numbers);
                int mask = GvkRadarScale.ShownNumbers(f, count, halfHeight, arrowHalf, minGap);
                if ((mask & (1 << (count - 1))) == 0) return "edge number left off";
                if (f[count - 1] + halfHeight > cardEdge) return "edge number runs off the card";
                double outer = double.MaxValue;
                for (int i = count - 1; i >= 0; i--)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    if (outer - (f[i] + halfHeight) < minGap - 1e-9) return numbers[i] + " touches the number outside it";
                    if (f[i] - halfHeight - arrowHalf < minGap - 1e-9) return numbers[i] + " touches the arrow";
                    outer = f[i] - halfHeight;
                }
                return null;
            }

            public string NumberedRings(double range, bool expanded)
            {
                double[] f = new double[4];
                string[] numbers = new string[4];
                int count = Lay(range, expanded, f, numbers);
                int mask = GvkRadarScale.ShownNumbers(f, count, halfHeight, arrowHalf, minGap);
                return string.Join(", ", Enumerable.Range(0, count).Where(i => (mask & (1 << i)) != 0).Select(i => numbers[i]));
            }
        }

        [Theory]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        [InlineData(3840, 2160)]
        [InlineData(1920, 1200)]
        [InlineData(2560, 1080)]
        [InlineData(1600, 1200)]
        [InlineData(1280, 1024)]
        public void CompassNeedlesStayOnTheCardAndClearTheMarkTheEdgeNumberAndSeen(int width, int height)
        {
            var bad = new List<string>();
            foreach (float size in new[] { 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f })
            {
                var screen = new Screen(width, height, size);
                foreach (double km in SliderSteps())
                    for (int deg = 0; deg < 360; deg += 2)
                        foreach (bool seen in new[] { true, false })
                        {
                            string why = screen.CheckNeedle(km * 1000.0, deg * Math.PI / 180.0, seen);
                            if (why != null && bad.Count < 20) bad.Add($"{size:P0} {km} km {deg} deg{(seen ? "" : " on foot")}: {why}");
                        }
            }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        [Fact]
        public void CompassNeedlesStepOutOnlyForTheHeadingMarkAndTheEdgeNumber()
        {
            var screen = new Screen(1920, 1080, GvkRadarScale.DEFAULT_SIZE);
            Assert.True(screen.NeedlePush(30000.0, 0.0, true) > 0.0);           // At the top: past the heading mark
            Assert.True(screen.NeedlePush(30000.0, Math.PI, true) > 0.0);       // At the bottom: past the edge number
            Assert.Equal(0.0, screen.NeedlePush(30000.0, -Math.PI / 4.0, true), 9); // Top left, under SEEN
            Assert.Equal(0.0, screen.NeedlePush(30000.0, -Math.PI / 2.0, true), 9);
            Assert.Equal(0.0, screen.NeedlePush(30000.0, Math.PI * 0.75, true), 9);
            Assert.True(screen.NeedlePush(30000.0, -0.42, true) < -GvkRadarScale.NEEDLE_LENGTH);         // Just left of the top, where SEEN reaches over the ring
            Assert.Equal(0.0, screen.NeedlePush(30000.0, -0.42, false), 9);      // On foot, with no SEEN
        }

        [Theory]
        [InlineData(1.0f, 0, 1.5f)]
        [InlineData(1.25f, 0, 1.25f)]
        [InlineData(0.75f, 0, 0.75f)]
        [InlineData(1.0f, 1, 1.0f)]
        [InlineData(1.75f, 1, 1.75f)]
        [InlineData(5.0f, 1, 1.5f)]
        public void RadarSizeMovesFrom100To150Once(float saved, int version, float expected)
        {
            Assert.Equal(expected, GvkRadarScale.LoadSize(saved, version, 0.70f, 2.10f));
        }

        [Theory]
        [InlineData(4100.0, "4.1")]
        [InlineData(4000.0, "4")]
        [InlineData(30000.0, "30")]
        [InlineData(500.0, "0.5")]
        [InlineData(4149.0, "4.1")]
        [InlineData(4150.0, "4.2")]
        public void RangeLabelRoundsInsteadOfCutting(double meters, string expected)
        {
            Assert.Equal(expected, GvkRadarScale.FormatKm(meters));
        }

        [Theory]
        [InlineData(100.0, 1000.0)]
        [InlineData(500.0, 1000.0)]
        [InlineData(4100.0, 4000.0)]
        [InlineData(4300.0, 4500.0)]
        [InlineData(99999.0, 40000.0)]
        [InlineData(double.NaN, 3000.0)]
        public void SliderSnapsToHalfKilometresInsideTheLimits(double meters, double expected)
        {
            Assert.Equal(expected, GvkRadarScale.SnapRange(meters));
        }

        [Fact]
        public void RangeKeyCyclesThePresetsAndWraps()
        {
            double r = 1500.0;
            var seen = new List<double>();
            for (int i = 0; i < 8; i++)
            {
                r = GvkRadarScale.NextPreset(r);
                seen.Add(r);
            }
            Assert.Equal(new[] { 3000.0, 5000.0, 10000.0, 20000.0, 30000.0, 40000.0, 1500.0, 3000.0 }, seen);
            Assert.Equal(5000.0, GvkRadarScale.NextPreset(4500.0)); // From a slider value: the next preset up
        }

        [Theory]
        [InlineData(250.0, "0.25")]
        [InlineData(500.0, "0.5")]
        [InlineData(10000.0, "10")]
        [InlineData(1500.0, "1.5")]
        public void RingNumbersAreKilometres(double ring, string number)
        {
            Assert.Equal(number, GvkRadarScale.RingNumber(ring));
        }

        [Theory]
        [InlineData(7400.0, "7.4 KM SIG")]
        [InlineData(50000.0, "50 KM SIG")]
        [InlineData(400.0, "400 M SIG")]
        [InlineData(996.0, "1 KM SIG")]
        [InlineData(0.0, "0 KM SIG")]
        public void SeenTextShowsTheLargestBroadcast(double radius, string expected)
        {
            Assert.Equal(expected, GvkRadarScale.SeenText(radius));
        }

        // North as UpdateCompassAndWaypoints works it out for the ribbon's N: Cross(Cross(side1, side2), side2).
        [Theory]
        [InlineData(62495.55, 28019.04, 37195.71)] // Crossroads Tower
        [InlineData(40000.0, 60000.0, 20000.0)]    // Near the +Y pole
        [InlineData(10000.0, 20000.0, 50000.0)]
        public void NorthNeedlePointsWhereTheRibbonReadsN(double px, double py, double pz)
        {
            double[] centre = { 32768.0, 32768.0, 32768.0 };
            double[] pos = { px, py, pz };
            double[] up = Unit(Sub(pos, centre));
            double[] side1 = Sub(new[] { centre[0], centre[1] + 30000.0, centre[2] }, pos);
            double[] side2 = Sub(centre, pos);
            double[] north = Unit(Cross(Cross(side1, side2), side2));
            double[] east = Cross(north, up); // The ribbon reads E here (VRageMath azimuths, worked through by hand)

            AssertNeedle(up, north, 0.0);
            AssertNeedle(up, east, -90.0);
            AssertNeedle(up, Neg(north), 180.0);
            AssertNeedle(up, Neg(east), 90.0);
        }

        [Fact]
        public void NorthNeedleHidesAtAPole()
        {
            Assert.False(GvkRadarScale.NorthAngle(1.0, 0.0, 0.0, out _));
            Assert.False(GvkRadarScale.NorthAngle(-1.0, 0.0, 0.0, out _));
        }

        private static void AssertNeedle(double[] up, double[] forward, double expectedDegrees)
        {
            double[] right = Unit(Cross(forward, up)); // As GetRadarFrame builds it
            Assert.True(GvkRadarScale.NorthAngle(up[1], forward[1], right[1], out double angle));
            double diff = Math.IEEERemainder(angle * 180.0 / Math.PI - expectedDegrees, 360.0);
            Assert.True(Math.Abs(diff) < 0.01, $"needle at {angle * 180.0 / Math.PI:F2} deg, ribbon wants {expectedDegrees}");
        }

        private static double[] Sub(double[] a, double[] b) => new[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] };
        private static double[] Neg(double[] a) => new[] { -a[0], -a[1], -a[2] };
        private static double[] Cross(double[] a, double[] b) =>
            new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        private static double[] Unit(double[] a)
        {
            double len = Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]);
            return new[] { a[0] / len, a[1] / len, a[2] / len };
        }

        [Theory]
        [InlineData(7400.0, 10000.0, false, 0.74)]
        [InlineData(7400.0, 10000.0, true, 0.8602325267)]
        [InlineData(7400.0, 30000.0, false, 0.2466666667)]
        [InlineData(400.0, 10000.0, true, 0.2)]
        [InlineData(5000.0, 5000.0, false, 1.0)]   // At the range: on the edge ring
        [InlineData(5.0, 5000.0, false, 0.001)]
        [InlineData(20000.0, 5000.0, false, -1.0)] // Past the range: hidden
        [InlineData(5000.5, 5000.0, true, -1.0)]
        [InlineData(0.0, 5000.0, false, -1.0)]     // Nothing broadcasting
        [InlineData(4.9, 5000.0, false, -1.0)]
        [InlineData(-1.0, 5000.0, false, -1.0)]    // On foot
        [InlineData(double.NaN, 5000.0, false, -1.0)]
        public void SignalRingSitsAtTheSignalAndHidesPastTheRange(double signal, double range, bool expanded, double expected)
        {
            Assert.Equal(expected, GvkRadarScale.SignalRingFraction(signal, range, expanded), 9);
        }

        [Fact]
        public void SignalRingDotsAreTwoPixelsSixApartAtTheDefaultSize()
        {
            const double pxPerHudX = 1920.0 / 2.0;
            float s = GvkRadarScale.DEFAULT_SIZE;
            Assert.Equal(2.0, GvkRadarScale.SIGNAL_DOT * s * pxPerHudX, 1);
            Assert.Equal(6.0, GvkRadarScale.SIGNAL_DOT_SPACING * s * pxPerHudX, 1);

            // The edge ring at 150% on 1080p has a 98 px radius: about 100 dots, as in the mock-up
            double radiusX = 0.312 * s * 0.5 * (1920.0 / 1080.0) * 0.95 * 0.5 * (235.5 / 256.0) / (1920.0 / 1080.0);
            int rim = GvkRadarScale.RingDotCount(2.0 * Math.PI * radiusX, GvkRadarScale.SIGNAL_DOT_SPACING * s);
            Assert.InRange(rim, 95, 110);
            Assert.Equal(GvkRadarScale.SIGNAL_MIN_DOTS, GvkRadarScale.RingDotCount(0.001, GvkRadarScale.SIGNAL_DOT_SPACING * s));
            Assert.Equal(0, GvkRadarScale.RingDotCount(0.0, 0.006));

            // The round dot is drawn 1.25x its 3.5 px rim, as in the item 441 mock-up
            double sprite = GvkRadarScale.SIGNAL_DOT * GvkRadarScale.SIGNAL_DOT_EDGE * GvkRadarScale.SIGNAL_DOT_SPRITE * s * pxPerHudX;
            Assert.Equal(4.4, sprite, 1);
        }

        // Ring radii of the item 441 mock-up: 2.5, 5 and 7.5 km on a 10 km radar at 150%, 1080p (98 px) and 1440p (131 px)
        [Theory]
        [InlineData(24.5, 0, 0.79)]
        [InlineData(49.0, 1, 0.78)]
        [InlineData(73.5, 1, 1.18)]
        [InlineData(32.75, 0, 1.06)]
        [InlineData(65.5, 1, 1.05)]
        [InlineData(98.25, 2, 0.78)]
        public void RingTextureKeepsTheLineNearOnePixel(double radiusPx, int expected, double expectedLine)
        {
            double sizePx, linePx;
            Assert.Equal(expected, GvkRadarScale.RingTexture(radiusPx, out sizePx, out linePx));
            Assert.Equal(expectedLine, linePx, 2);
            int n = GvkRadarScale.RING_TEXTURE_SIZE[expected], t = GvkRadarScale.RING_TEXTURE_LINE[expected];
            double lineCentre = (n * 0.5 - t * 0.5 - GvkRadarScale.RING_INSET) * sizePx / n;
            Assert.Equal(radiusPx, lineCentre, 6);
        }

        [Fact]
        public void RingTextureDrawsNothingForNoRing()
        {
            double sizePx, linePx;
            GvkRadarScale.RingTexture(0.0, out sizePx, out linePx);
            Assert.Equal(0.0, sizePx);
        }

        [Theory]
        [InlineData(1.18, 0.30)]
        [InlineData(1.0, 0.30)]
        [InlineData(0.5, 0.60)]
        [InlineData(0.2, 1.0)]
        public void ThinRingLinesGetMoreAlpha(double linePx, double expected)
        {
            Assert.Equal(expected, GvkRadarScale.RingLineAlpha(0.30f, linePx), 5);
        }

        // The map ring is a circle on the ground round your ground point, the signal away along the ground, not where a
        // sphere round you meets sea level (which shrinks or vanishes as you climb).
        [Theory]
        [InlineData(62495.55, 28019.04, 37195.71, 7400.0)] // Crossroads Tower
        [InlineData(62495.55, 28019.04, 37195.71, 400.0)]
        [InlineData(10000.0, 20000.0, 50000.0, 20000.0)]
        [InlineData(33000.0, 64000.0, 33500.0, 50000.0)]   // Near the +Y pole, where the basis is built from X
        public void MapSignalRingIsTheSignalAwayAlongTheGround(double px, double py, double pz, double signal)
        {
            const double planetRadius = 30000.0;
            double[] up = Unit(new[] { px - 32768.0, py - 32768.0, pz - 32768.0 });
            double angle = signal / planetRadius;
            const int count = 360;
            double[] prev = null;
            double step = -1.0;
            for (int i = 0; i < count; i++)
            {
                GvkRadarScale.GroundRingPoint(up[0], up[1], up[2], angle, i, count, out double x, out double y, out double z);
                double[] p = { x, y, z };
                Assert.Equal(1.0, Math.Sqrt(x * x + y * y + z * z), 9);
                double ground = Math.Acos(Math.Max(-1.0, Math.Min(1.0, x * up[0] + y * up[1] + z * up[2]))) * planetRadius;
                Assert.Equal(signal, ground, 3);
                if (prev != null)
                {
                    double chord = Math.Sqrt(Sub(p, prev).Sum(c => c * c));
                    if (step < 0.0) step = chord;
                    Assert.Equal(step, chord, 9); // Evenly round the circle
                }
                prev = p;
            }
        }
    }
}
