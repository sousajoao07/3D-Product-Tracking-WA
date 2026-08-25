using _3DTrackingProducts.Api.Utils;
using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    public class RfidDistanceCalculatorTests
    {
        [Fact]
        public void ReferenceRssi_IsFittedNotCopiedFromTheOneMetreMeasurement()
        {
            // The fit is least squares over every point, so no single measurement is treated as
            // exact - the reference lands near the 1 m reading without being pinned to it.
            RfidDistanceCalculator.ReferenceRssi.Should().BeApproximately(198.52, 2.0);
        }

        [Fact]
        public void CalculateDistance_NearTheReferenceRssi_LandsNearOneMetre()
        {
            RfidDistanceCalculator.CalculateDistance(198.52).Should().BeApproximately(1.0, 0.1);
        }

        [Theory]
        [InlineData(1.0, 198.52)]
        [InlineData(1.5, 190.68)]
        [InlineData(2.0, 180.82)]
        public void CalculateDistance_ReproducesCalibrationPoints_WithinTenPercent(double measuredDistance, double measuredRssi)
        {
            var estimated = RfidDistanceCalculator.CalculateDistance(measuredRssi);

            // The old hardcoded exponent of 3.0 was out by 94% at 2 m; anything near that is a regression.
            estimated.Should().BeApproximately(measuredDistance, measuredDistance * 0.10);
        }

        [Fact]
        public void CalculateDistance_IsMonotonic_StrongerSignalMeansCloser()
        {
            var near = RfidDistanceCalculator.CalculateDistance(198.52);
            var mid = RfidDistanceCalculator.CalculateDistance(190.68);
            var far = RfidDistanceCalculator.CalculateDistance(180.82);

            near.Should().BeLessThan(mid);
            mid.Should().BeLessThan(far);
        }

        [Fact]
        public void PathLoss_IsFittedToCalibrationData_NotTheGenericIndoorConstant()
        {
            // 3.0 is the textbook indoor value the calculator used to hardcode; it was out by 94%
            // at 2 m against these very measurements.
            RfidDistanceCalculator.PathLoss.Should().BeApproximately(5.786, 0.01);
            RfidDistanceCalculator.PathLoss.Should().NotBeApproximately(3.0, 0.5);
        }

        [Fact]
        public void Fit_RecoversTheParametersOfACurveItIsGivenExactly()
        {
            // Points generated from a known curve must fit back to that curve.
            const double referenceRssi = 200.0;
            const double pathLoss = 4.0;
            var points = new[] { 1.0, 1.5, 2.0, 3.0 }
                .Select(d => (Distance: d, Rssi: referenceRssi - 10 * pathLoss * Math.Log10(d)))
                .ToArray();

            var fit = RfidDistanceCalculator.Fit(points);

            fit.ReferenceRssi.Should().BeApproximately(referenceRssi, 0.001);
            fit.PathLoss.Should().BeApproximately(pathLoss, 0.001);
        }

        [Fact]
        public void Fit_WithFewerThanTwoPoints_FallsBackRatherThanProducingNonsense()
        {
            var fit = RfidDistanceCalculator.Fit(new[] { (1.0, 198.52) });

            fit.PathLoss.Should().Be(3.0, "the slope is undefined from a single point");
        }

        [Fact]
        public void Fit_WithEveryPointAtTheSameDistance_FallsBack()
        {
            var fit = RfidDistanceCalculator.Fit(new[] { (1.0, 198.0), (1.0, 199.0) });

            fit.PathLoss.Should().Be(3.0);
        }

        [Fact]
        public void Fit_IsBetterThanPinningTheCurveToASingleMeasurement()
        {
            // Least squares spreads the error instead of forcing one point to be exact, which is
            // why the fitting method was changed.
            var points = RfidDistanceCalculator.CalibrationPoints;
            var fit = RfidDistanceCalculator.Fit(points);

            var worstError = points.Max(p =>
            {
                var predicted = RfidDistanceCalculator.CalculateDistance(p.Rssi, fit);
                return Math.Abs(predicted - p.Distance) / p.Distance;
            });

            worstError.Should().BeLessThan(0.075, "pinning to the 1 m point left a 7.5% worst case");
        }

        [Fact]
        public void CalculateDistanceFromReadings_UsesMedian_SoOutliersDoNotDragTheEstimate()
        {
            // Four consistent reads around the 1.5 m point plus one wild reflection.
            var readings = new List<double> { 190.0, 190.68, 191.0, 190.5, 120.0 };

            var withOutlier = RfidDistanceCalculator.CalculateDistanceFromReadings(readings);
            var withoutOutlier = RfidDistanceCalculator.CalculateDistanceFromReadings(
                new List<double> { 190.0, 190.68, 191.0, 190.5 });

            withOutlier.Should().BeApproximately(withoutOutlier, 0.05);
        }

        [Fact]
        public void Median_OnEmptySequence_ReturnsNaN()
        {
            RfidDistanceCalculator.Median(new List<double>()).Should().Be(double.NaN);
        }

        [Fact]
        public void Median_OnEvenCount_AveragesTheTwoMiddleValues()
        {
            RfidDistanceCalculator.Median(new List<double> { 10, 20, 30, 40 }).Should().Be(25);
        }
    }
}
