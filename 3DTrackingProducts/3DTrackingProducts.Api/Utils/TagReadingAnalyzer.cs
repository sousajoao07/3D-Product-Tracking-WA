using System;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Utils
{
    /// <summary>
    /// Turns raw reader logs into the answer the operator actually needs: which tag was the antenna
    /// pointed at.
    ///
    /// A directional antenna this large sprays over neighbouring tags, so a reading window nearly
    /// always contains several EPCs. Ranking them by RSSI alone is not enough - a reflection off a
    /// metal rack can make a tag one position over look closer than the one being aimed at. The
    /// laser gives the one measurement RF cannot: the true distance to the point being aimed at, so
    /// it is used to arbitrate between the RF candidates.
    /// </summary>
    public static class TagReadingAnalyzer
    {
        /// <summary>Default number of reads below which a tag is treated as noise rather than a candidate.</summary>
        public const int DefaultMinimumReadCount = 3;

        /// <summary>Default distance, in meters, beyond which a candidate cannot be what the laser hit.</summary>
        public const double DefaultToleranceMeters = 0.75;

        /// <summary>
        /// Collapses the logs of a reading window into one entry per EPC. Distances are estimated
        /// with <paramref name="calibration"/> - the calibration of the room being scanned - or with
        /// the built-in one when none is given.
        /// </summary>
        public static List<TagReadingDto> Aggregate(IEnumerable<Log> logs, PathLossFit? calibration = null)
        {
            var fit = calibration ?? RfidDistanceCalculator.DefaultCalibration;

            return logs
                .Select(log => new { Epc = log.TagEPC ?? log.ControlTagEPC, IsControlTag = log.TagEPC == null, Log = log })
                .Where(x => !string.IsNullOrEmpty(x.Epc))
                .GroupBy(x => x.Epc!)
                .Select(group =>
                {
                    var rssis = group.Select(x => (double)x.Log.RSSI).ToList();
                    var medianRssi = RfidDistanceCalculator.Median(rssis);

                    return new TagReadingDto
                    {
                        Epc = group.Key,
                        IsControlTag = group.Any(x => x.IsControlTag),
                        ReadCount = group.Count(),
                        MedianRssi = medianRssi,
                        MaxRssi = rssis.Max(),
                        LastSeen = group.Max(x => x.Log.Timestamp),
                        EstimatedDistance = RfidDistanceCalculator.CalculateDistance(medianRssi, fit)
                    };
                })
                .ToList();
        }

        /// <summary>
        /// Orders tags by how strongly they were heard, dropping those with too few reads to trust.
        /// Ties on signal strength are broken by recency, so the answer tracks where the antenna is
        /// pointed now rather than where it was pointed a moment ago.
        /// </summary>
        public static List<TagReadingDto> RankByStrength(
            IEnumerable<TagReadingDto> readings,
            int minimumReadCount = DefaultMinimumReadCount)
        {
            return readings
                .Where(r => r.ReadCount >= minimumReadCount)
                .OrderByDescending(r => r.MedianRssi)
                .ThenByDescending(r => r.LastSeen)
                .ToList();
        }

        /// <summary>
        /// Picks the tag whose RSSI-implied distance best agrees with what the laser measured.
        /// Candidates further than <paramref name="toleranceMeters"/> from the laser reading are
        /// rejected outright rather than being allowed to win by default.
        /// </summary>
        public static TagMatchDto MatchByLaserDistance(
            IEnumerable<TagReadingDto> readings,
            double laserDistance,
            double toleranceMeters = DefaultToleranceMeters,
            int minimumReadCount = DefaultMinimumReadCount)
        {
            var candidates = readings
                .Where(r => r.ReadCount >= minimumReadCount)
                .Where(r => !double.IsNaN(r.EstimatedDistance))
                .OrderBy(r => Math.Abs(r.EstimatedDistance - laserDistance))
                .ThenByDescending(r => r.MedianRssi)
                .ToList();

            var withinTolerance = candidates
                .Where(r => Math.Abs(r.EstimatedDistance - laserDistance) <= toleranceMeters)
                .ToList();

            var result = new TagMatchDto
            {
                LaserDistance = laserDistance,
                Candidates = candidates
            };

            if (withinTolerance.Count == 0)
                return result;

            var winner = withinTolerance[0];
            var winnerError = Math.Abs(winner.EstimatedDistance - laserDistance);

            result.Match = winner;
            result.DistanceError = winnerError;
            result.Confidence = ConfidenceAgainstRunnerUp(withinTolerance, laserDistance, winnerError);

            return result;
        }

        /// <summary>
        /// Scores how clearly the winner beat the next best candidate. A winner that is only
        /// marginally better than the runner-up is reported as low confidence so the caller can ask
        /// the operator to aim again instead of silently recording a coin flip.
        /// </summary>
        private static double ConfidenceAgainstRunnerUp(
            IReadOnlyList<TagReadingDto> withinTolerance,
            double laserDistance,
            double winnerError)
        {
            if (withinTolerance.Count == 1)
                return 1.0;

            var runnerUpError = Math.Abs(withinTolerance[1].EstimatedDistance - laserDistance);

            if (runnerUpError <= 0)
                return 0.0;

            return Math.Clamp(1.0 - (winnerError / runnerUpError), 0.0, 1.0);
        }
    }
}
