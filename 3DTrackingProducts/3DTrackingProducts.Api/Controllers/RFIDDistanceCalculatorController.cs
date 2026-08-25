using System.Globalization;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Resources;
using _3DTrackingProducts.Api.Utils;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class RFIDDistanceCalculatorController : ControllerBase
    {
        /// <summary>Below this many reads a calibration point is too thin to trust.</summary>
        private const int MinimumCalibrationReads = 10;

        /// <summary>An RSSI spread wider than this suggests an unsteady hand or heavy reflection.</summary>
        private const double NoisyRssiSpread = 15;

        private readonly IUnitOfWork _unitOfWork;

        public RFIDDistanceCalculatorController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet("rfid/distance/{rssi:double}")]
        public IActionResult CalculateDistanceWithRssi(double rssi)
        {
            var distance = RfidDistanceCalculator.CalculateDistance(rssi);
            return Ok(distance);
        }

        /// <summary>
        /// The calibration currently in force, with the distance the model predicts for each point
        /// it was fitted to. Predicted should track measured closely; if it does not, recalibrate.
        /// </summary>
        [HttpGet("rfid/calibration")]
        public IActionResult GetCalibration()
        {
            return Ok(Describe(RfidDistanceCalculator.CalibrationPoints
                .Select(p => (p.Distance, p.Rssi))
                .ToList()));
        }

        /// <summary>
        /// Measures what the antenna is hearing from a tag held at a known distance. Step 2 of
        /// recalibrating: hold the tag at a measured distance, call this, keep the RSSI it reports.
        /// </summary>
        [HttpPost("rfid/calibration/capture")]
        public async Task<IActionResult> CaptureCalibrationPoint(CalibrationCaptureResource resource)
        {
            if (resource.Distance <= 0)
                return BadRequest("distance must be greater than zero.");

            if (resource.WindowSeconds <= 0)
                return BadRequest("windowSeconds must be greater than zero.");

            var logs = await _unitOfWork.Logs.GetReadingWindow(resource.WindowSeconds, resource.WindowSeconds, resource.IpAddress);

            var readings = TagReadingAnalyzer.Aggregate(logs);

            var reading = string.IsNullOrWhiteSpace(resource.Epc)
                ? readings.OrderByDescending(r => r.MedianRssi).FirstOrDefault()
                : readings.FirstOrDefault(r => r.Epc == resource.Epc);

            if (reading == null)
            {
                return NotFound(string.IsNullOrWhiteSpace(resource.Epc)
                    ? $"No tag was heard in the last {resource.WindowSeconds} seconds."
                    : $"Tag {resource.Epc} was not heard in the last {resource.WindowSeconds} seconds.");
            }

            var rssis = logs
                .Where(l => (l.TagEPC ?? l.ControlTagEPC) == reading.Epc)
                .Select(l => (double)l.RSSI)
                .ToList();

            var spread = rssis.Max() - rssis.Min();

            return Ok(new CalibrationCaptureDto
            {
                Epc = reading.Epc,
                Distance = resource.Distance,
                Rssi = reading.MedianRssi,
                ReadCount = reading.ReadCount,
                RssiSpread = spread,
                Warning = DescribeSampleQuality(reading.ReadCount, spread)
            });
        }

        /// <summary>
        /// Fits the path loss model to measured points and reports how well it fits. Step 3 of
        /// recalibrating: the snippet it returns replaces CalibrationPoints in the calculator.
        ///
        /// This runs the same fit the runtime uses, so the numbers reported here are the numbers the
        /// system will behave with.
        /// </summary>
        [HttpPost("rfid/calibration/fit")]
        public IActionResult FitCalibration(CalibrationFitResource resource)
        {
            if (resource.Points == null || resource.Points.Count < 2)
                return BadRequest("At least two points are required to fit the model.");

            if (resource.Points.Any(p => p.Distance <= 0))
                return BadRequest("Every point must have a distance greater than zero.");

            if (resource.Points.Select(p => p.Distance).Distinct().Count() < 2)
                return BadRequest("The points must span at least two different distances.");

            return Ok(Describe(resource.Points.Select(p => (p.Distance, p.Rssi)).ToList()));
        }

        private static CalibrationFitDto Describe(IList<(double Distance, double Rssi)> points)
        {
            var fit = RfidDistanceCalculator.Fit(points);

            var evaluated = points
                .OrderBy(p => p.Distance)
                .Select(p =>
                {
                    var predicted = RfidDistanceCalculator.CalculateDistance(p.Rssi, fit);
                    var error = Math.Abs(predicted - p.Distance);

                    return new CalibrationPointFitDto
                    {
                        MeasuredDistance = p.Distance,
                        MeasuredRssi = p.Rssi,
                        PredictedDistance = predicted,
                        ErrorMeters = error,
                        ErrorPercent = p.Distance > 0 ? error / p.Distance * 100 : double.NaN
                    };
                })
                .ToList();

            var worst = evaluated.Count == 0 ? 0 : evaluated.Max(p => p.ErrorPercent);

            return new CalibrationFitDto
            {
                ReferenceRssi = fit.ReferenceRssi,
                PathLossExponent = fit.PathLoss,
                Points = evaluated,
                WorstErrorPercent = worst,
                Verdict = DescribeFitQuality(worst),
                CalibrationPointsSnippet = BuildSnippet(points)
            };
        }

        private static string? DescribeSampleQuality(int readCount, double spread)
        {
            if (readCount < MinimumCalibrationReads)
                return $"Only {readCount} reads - hold the aim longer before recording this point.";

            if (spread > NoisyRssiSpread)
                return $"RSSI ranged over {spread:0.#} - hold the antenna steady and re-take this point.";

            return null;
        }

        private static string DescribeFitQuality(double worstErrorPercent)
        {
            if (worstErrorPercent <= 10)
                return "Good fit - the model tracks the measurements closely.";

            if (worstErrorPercent <= 25)
                return "Usable, but loose. Consider more points across the working range, or a wider match tolerance.";

            return "Poor fit - the measurements do not follow a single path loss curve. Re-measure, "
                 + "keeping the antenna orientation and surroundings identical between points.";
        }

        private static string BuildSnippet(IList<(double Distance, double Rssi)> points)
        {
            var lines = points
                .OrderBy(p => p.Distance)
                .Select(p => string.Format(CultureInfo.InvariantCulture, "            ({0:0.##}, {1:0.##}),", p.Distance, p.Rssi));

            return "public static readonly (double Distance, double Rssi)[] CalibrationPoints =\n        {\n"
                 + string.Join("\n", lines)
                 + "\n        };";
        }
    }
}
