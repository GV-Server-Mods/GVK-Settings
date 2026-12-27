using System;
using System.Linq;
using GVK.Navigation;
using Xunit;

namespace GVKSettings.Tests
{
    /// <summary>The corner radar's range, rings and log curve (hub #918), with the owner's examples from 2026-12-26.</summary>
    public class RadarScaleTests
    {
        static double[] Rings(double rangeKm, bool log)
        {
            var rings = new double[GvkRadarScale.MAX_RINGS];
            int n = GvkRadarScale.GetRings(rangeKm * 1000.0, log, rings);
            return rings.Take(n).Select(m => m / 1000.0).ToArray();
        }

        [Theory]
        [InlineData(3.0, new[] { 1.0, 2.0, 3.0 })]
        [InlineData(8.0, new[] { 2.0, 4.0, 6.0, 8.0 })]
        [InlineData(20.0, new[] { 5.0, 10.0, 15.0, 20.0 })]
        [InlineData(30.0, new[] { 10.0, 20.0, 30.0 })]
        [InlineData(1.5, new[] { 0.5, 1.0, 1.5 })]
        [InlineData(0.5, new[] { 0.25, 0.5 })]
        [InlineData(4.5, new[] { 1.5, 3.0, 4.5 })]
        [InlineData(12.0, new[] { 3.0, 6.0, 9.0, 12.0 })]
        [InlineData(7.0, new[] { 2.0, 4.0, 7.0 })]
        public void NormalViewRingsMatchTheOwnersExamples(double rangeKm, double[] expected)
        {
            Assert.Equal(expected, Rings(rangeKm, false));
        }

        [Fact]
        public void DesignDocRingTableMatchesTheCode()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir, "setk.ini"))) dir = System.IO.Path.GetDirectoryName(dir);
            Assert.NotNull(dir);
            var rows = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, "Docs", "design", "zone-nav-hud.md"))
                .Select(l => l.Trim()).Where(l => l.StartsWith("| ") && char.IsDigit(l[2])).ToList();
            Assert.Equal(60, rows.Count);
            foreach (string row in rows)
            {
                string[] cells = row.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                double km = double.Parse(cells[0], System.Globalization.CultureInfo.InvariantCulture);
                string normal = string.Join(", ", Rings(km, false).Select(Km));
                string log = string.Join(", ", Rings(km, true).Select(v => v < 1.0 ? Km(v * 1000.0) + " m" : Km(v) + " km"));
                Assert.Equal(normal, cells[1]);
                Assert.Equal(log, cells[2]);
            }
        }

        static string Km(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

        [Fact]
        public void LogViewAt30KmHas300m1And5KmRings()
        {
            Assert.Equal(new[] { 0.3, 1.0, 5.0, 30.0 }, Rings(30.0, true));
        }

        [Fact]
        public void EveryRangeHasAtMostFourRoundRingsAndNoneCrowdsTheEdge()
        {
            for (double km = 0.5; km <= 30.0; km += 0.5)
            {
                foreach (bool log in new[] { false, true })
                {
                    var rings = Rings(km, log);
                    Assert.InRange(rings.Length, 2, GvkRadarScale.MAX_RINGS);
                    Assert.Equal(km, rings[rings.Length - 1], 6);
                    for (int i = 1; i < rings.Length; i++) Assert.True(rings[i] > rings[i - 1], $"{km} km log={log}: rings out of order");
                    double edge = GvkRadarScale.Normalize(km * 1000.0, km * 1000.0, log);
                    double lastInner = GvkRadarScale.Normalize(rings[rings.Length - 2] * 1000.0, km * 1000.0, log);
                    Assert.True(edge - lastInner >= 0.15, $"{km} km log={log}: ring at {rings[rings.Length - 2]} km crowds the edge");
                    if (!log)
                    {
                        double step = GvkRadarScale.LinearStep(km * 1000.0) / 1000.0;
                        for (int i = 0; i < rings.Length - 1; i++) Assert.Equal((i + 1) * step, rings[i], 6);
                    }
                }
            }
        }

        [Fact]
        public void LogCurveKeepsTodaysShapeAt30Km()
        {
            Assert.Equal(1.0 / 3.0, GvkRadarScale.Normalize(300.0, 30000.0, true), 9);
            Assert.Equal(2.0 / 3.0, GvkRadarScale.Normalize(3000.0, 30000.0, true), 9);
            Assert.Equal(1.0, GvkRadarScale.Normalize(30000.0, 30000.0, true), 9);
            Assert.Equal(1.0 / 6.0, GvkRadarScale.Normalize(150.0, 30000.0, true), 9);
            Assert.True(GvkRadarScale.Normalize(40000.0, 30000.0, true) > 1.0);
        }

        [Fact]
        public void LogCurveScalesWithTheRange()
        {
            Assert.Equal(1.0 / 3.0, GvkRadarScale.Normalize(80.0, 8000.0, true), 9);
            Assert.Equal(1.0, GvkRadarScale.Normalize(8000.0, 8000.0, true), 9);
            Assert.Equal(0.5, GvkRadarScale.Normalize(4000.0, 8000.0, false), 9);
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
        [InlineData(100.0, 500.0)]
        [InlineData(4100.0, 4000.0)]
        [InlineData(4300.0, 4500.0)]
        [InlineData(99999.0, 30000.0)]
        [InlineData(double.NaN, 3000.0)]
        public void SliderSnapsToHalfKilometresInsideTheLimits(double meters, double expected)
        {
            Assert.Equal(expected, GvkRadarScale.SnapRange(meters));
        }

        [Fact]
        public void RangeKeyCyclesThePresetsAndWraps()
        {
            double r = 1500.0;
            var seen = new System.Collections.Generic.List<double>();
            for (int i = 0; i < 7; i++)
            {
                r = GvkRadarScale.NextPreset(r);
                seen.Add(r);
            }
            Assert.Equal(new[] { 3000.0, 5000.0, 10000.0, 20000.0, 30000.0, 1500.0, 3000.0 }, seen);
            Assert.Equal(5000.0, GvkRadarScale.NextPreset(4500.0)); // From a slider value: the next preset up
        }

        [Theory]
        [InlineData(3.0, false, "RINGS 1 KM")]
        [InlineData(0.5, false, "RINGS 250 M")]
        [InlineData(10.0, false, "RINGS 2.5 KM")]
        [InlineData(30.0, true, "RINGS 0.3, 1, 5 KM")]
        [InlineData(0.5, true, "RINGS 5, 20, 100 M")]
        public void RingLabelNamesTheSpacingOrTheDistances(double rangeKm, bool log, string expected)
        {
            var rings = new double[GvkRadarScale.MAX_RINGS];
            int n = GvkRadarScale.GetRings(rangeKm * 1000.0, log, rings);
            Assert.Equal(expected, GvkRadarScale.RingText(rangeKm * 1000.0, log, rings, n));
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
