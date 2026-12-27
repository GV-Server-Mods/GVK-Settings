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
            };

            readonly double arrowHalf, minGap, halfHeight, cardEdge;

            public Screen(int width, int height, float s)
            {
                double aspect = (double)width / height;
                double cardHeight = 0.312 * s * 0.5 * aspect;
                double radiusY = cardHeight * 0.95 * 0.5 * (235.5 / 256.0);
                double radiusX = radiusY / aspect;
                double unitHudX = 0.46 * s * (0.13854 * height / Units("0123456789NESW")) / width * 2.0;
                arrowHalf = 0.017 * s * 0.5 / radiusX;
                minGap = 3.0 * Math.Max(1.0, Math.Round(height / 1080.0)) * 2.0 / height / radiusY;
                halfHeight = 11.0 * unitHudX * aspect / radiusY;
                cardEdge = (cardHeight * 0.5 + 0.004 * s * aspect) / radiusY;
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
        [InlineData(7400.0, "SEEN 7.4 KM")]
        [InlineData(50000.0, "SEEN 50 KM")]
        [InlineData(400.0, "SEEN 400 M")]
        [InlineData(996.0, "SEEN 1 KM")]
        [InlineData(0.0, "SEEN 0 KM")]
        public void SeenTextShowsTheLargestBroadcast(double radius, string expected)
        {
            Assert.Equal(expected, GvkRadarScale.SeenText(radius));
        }
    }
}
