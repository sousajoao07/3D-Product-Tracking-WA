using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Utils
{
    /// <summary>
    /// The calibration of the log-distance path loss model: the RSSI expected at 1 m, and how
    /// quickly the signal falls off with distance.
    /// </summary>
    public readonly struct PathLossFit
    {
        public PathLossFit(double referenceRssi, double pathLoss)
        {
            ReferenceRssi = referenceRssi;
            PathLoss = pathLoss;
        }

        /// <summary>RSSI the model expects at <see cref="RfidDistanceCalculator.ReferenceDistance"/>.</summary>
        public double ReferenceRssi { get; }

        /// <summary>Path loss exponent - how sharply the signal decays. Higher means faster decay.</summary>
        public double PathLoss { get; }
    }

    /// <summary>
    /// Converts RSSI readings into an estimated distance using the log-distance path loss model:
    ///     rssi = ReferenceRssi - 10 * n * log10(d / ReferenceDistance)
    ///
    /// Neither constant is a textbook value - both depend on the antenna and on how much metal
    /// surrounds it. They are fitted from <see cref="CalibrationPoints"/>, the built-in table. A room
    /// can override it with its own measurements (<see cref="RoomCalibration"/>, applied from the
    /// Calibration page), and <see cref="For"/> picks whichever applies.
    /// </summary>
    public class RfidDistanceCalculator
    {
        /// <summary>
        /// Measured average RSSI at known distances - the calibration used in any room that has not
        /// been calibrated on its own. Replace with new measurements when the antenna changes;
        /// POST /api/rfid/calibration/fit computes what to put here and reports how well it fits.
        /// </summary>
        public static readonly (double Distance, double Rssi)[] CalibrationPoints =
        {
            // 2026-09-17, reader TX power fixed at 17 dBm (the best of five power levels measured
            // this session: 15 dBm 12.5% worst error, 18 dBm 0.62% then 6.02% on a second measurement,
            // 16 dBm 2.2%, 17 dBm 0.39% over 0.5-1.5 m).
            //
            // Extended to 2.5 m to cover the real working range. 0.5-2.0 m alone fits excellently
            // (0.62% worst error), but the 2.5 m point reads consistently weaker than that fit
            // predicts (measured 190, predicted ~195) - reproduced on a repeat measurement, so this
            // is the signal decaying faster past ~2 m, not noise. Fitting all 5 points together:
            // referenceRssi 203.57, pathLoss 2.76, worst error 23.9% (at 2.5 m) - "Usable, but loose".
            // DefaultToleranceMeters in TagReadingAnalyzer.cs should stay wide enough (>= 0.6 m) to
            // still accept a correct match out at the 2.5 m end of the range.
            (0.5, 211),
            (1, 204),
            (1.5, 200),
            (2, 197),
            (2.5, 190),
        };

        public const double ReferenceDistance = 1.0;    // Reference distance in meters

        /// <summary>Generic indoor exponent, used only when the calibration table cannot be fitted.</summary>
        private const double FallbackPathLoss = 3.0;

        private static readonly PathLossFit Calibration = Fit(CalibrationPoints);

        /// <summary>The fit of the built-in <see cref="CalibrationPoints"/>.</summary>
        public static PathLossFit DefaultCalibration => Calibration;

        public static double ReferenceRssi => Calibration.ReferenceRssi;

        public static double PathLoss => Calibration.PathLoss;

        public static double CalculateDistance(double rssi) => CalculateDistance(rssi, Calibration);

        /// <summary>
        /// The calibration in force for a room: its own measurements when it has them, the built-in
        /// table otherwise.
        /// </summary>
        public static PathLossFit For(RoomCalibration? roomCalibration)
        {
            if (roomCalibration == null || roomCalibration.Points.Count == 0)
                return Calibration;

            return Fit(roomCalibration.Points.Select(p => (p.Distance, p.Rssi)));
        }

        /// <summary>
        /// Distance implied by an RSSI under a specific calibration. Taking the fit as an argument
        /// lets a candidate calibration be evaluated without disturbing the one in force.
        /// </summary>
        public static double CalculateDistance(double rssi, PathLossFit fit)
        {
            if (fit.PathLoss <= 0)
                return double.NaN;

            return ReferenceDistance * Math.Pow(10, (fit.ReferenceRssi - rssi) / (10 * fit.PathLoss));
        }

        /// <summary>
        /// Estimates distance from several readings of the same tag. The median is used instead of
        /// the mean so that a few reflected or spurious reads do not drag the estimate.
        /// </summary>
        public static double CalculateDistanceFromReadings(IEnumerable<double> rssiReadings)
        {
            var median = Median(rssiReadings);
            return double.IsNaN(median) ? double.NaN : CalculateDistance(median);
        }

        public static double Median(IEnumerable<double> values)
        {
            var ordered = values.OrderBy(v => v).ToArray();

            if (ordered.Length == 0)
                return double.NaN;

            var middle = ordered.Length / 2;

            return ordered.Length % 2 == 1
                ? ordered[middle]
                : (ordered[middle - 1] + ordered[middle]) / 2.0;
        }

        /// <summary>
        /// Fits the model to measured (distance, rssi) pairs by ordinary least squares on
        /// rssi = A - 10n*log10(d), which is linear in log10(d). Both the reference RSSI and the
        /// exponent come out of the fit, so every measurement informs the result rather than one
        /// point being taken as exact.
        ///
        /// Needs at least two points at different distances; anything less leaves the slope
        /// undefined and falls back to the generic indoor exponent.
        /// </summary>
        public static PathLossFit Fit(IEnumerable<(double Distance, double Rssi)> points)
        {
            var usable = points
                .Where(p => p.Distance > 0)
                .Select(p => (X: Math.Log10(p.Distance / ReferenceDistance), Y: p.Rssi))
                .ToArray();

            if (usable.Length < 2)
            {
                var single = usable.Length == 1 ? usable[0].Y : 0;
                return new PathLossFit(single, FallbackPathLoss);
            }

            var meanX = usable.Average(p => p.X);
            var meanY = usable.Average(p => p.Y);

            var covariance = usable.Sum(p => (p.X - meanX) * (p.Y - meanY));
            var varianceX = usable.Sum(p => (p.X - meanX) * (p.X - meanX));

            // Every measurement taken at the same distance: the slope is undefined.
            if (varianceX == 0)
                return new PathLossFit(meanY, FallbackPathLoss);

            var slope = covariance / varianceX;          // = -10n
            var intercept = meanY - slope * meanX;       // = RSSI at the reference distance

            return new PathLossFit(intercept, -slope / 10);
        }
    }
}
