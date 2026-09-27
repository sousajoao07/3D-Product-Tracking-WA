using System.Globalization;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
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
        /// The calibration in force - the room's own when <paramref name="roomId"/> has one, the
        /// built-in table otherwise - with the distance the model predicts for each point it was
        /// fitted to. Predicted should track measured closely; if it does not, recalibrate.
        /// </summary>
        [HttpGet("rfid/calibration")]
        public async Task<IActionResult> GetCalibration([FromQuery] Guid? roomId = null)
        {
            if (roomId.HasValue && await _unitOfWork.Rooms.getRoomById(roomId.Value) == null)
                return NotFound($"Room {roomId} does not exist.");

            var calibration = roomId.HasValue
                ? await _unitOfWork.RoomCalibrations.GetActiveForRoom(roomId.Value)
                : null;

            return Ok(DescribeInForce(roomId, calibration));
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
            var invalid = ValidatePoints(resource);
            if (invalid != null)
                return BadRequest(invalid);

            return Ok(Describe(ToTuples(resource)));
        }

        /// <summary>
        /// Makes the measured points the calibration of a room. Step 4 of recalibrating, and the
        /// alternative to pasting the snippet: from the next reading on, scans in that room estimate
        /// distances with this fit, without rebuilding the API. The calibration it replaces is closed,
        /// not deleted - see <see cref="GetRoomCalibrationHistory"/>.
        /// </summary>
        [HttpPut("rfid/calibration/rooms/{roomId:guid}")]
        public async Task<IActionResult> ApplyRoomCalibration(Guid roomId, RoomCalibrationResource resource)
        {
            if (await _unitOfWork.Rooms.getRoomById(roomId) == null)
                return NotFound($"Room {roomId} does not exist.");

            var invalid = ValidatePoints(resource);
            if (invalid != null)
                return BadRequest(invalid);

            // A fit where the signal does not weaken with distance turns every estimate into NaN,
            // which would silently stop every match in the room. Reporting it is fine; applying it is not.
            var fit = RfidDistanceCalculator.Fit(ToTuples(resource));
            if (!(fit.PathLoss > 0))
                return BadRequest("These points do not show the signal weakening with distance, so they cannot be "
                                + "applied. Re-take them keeping the antenna orientation and surroundings identical.");

            var calibration = await Activate(
                roomId,
                resource.Points.Select(p => (p.Distance, p.Rssi)),
                string.IsNullOrWhiteSpace(resource.Notes) ? null : resource.Notes.Trim());

            return Ok(DescribeInForce(roomId, calibration));
        }

        /// <summary>
        /// Every calibration the room has had, newest first, each with its fit and when it was in
        /// force. Nothing is ever removed from it.
        /// </summary>
        [HttpGet("rfid/calibration/rooms/{roomId:guid}/history")]
        public async Task<IActionResult> GetRoomCalibrationHistory(Guid roomId)
        {
            if (await _unitOfWork.Rooms.getRoomById(roomId) == null)
                return NotFound($"Room {roomId} does not exist.");

            var history = await _unitOfWork.RoomCalibrations.GetHistory(roomId);

            return Ok(history.Select(c => DescribeInForce(roomId, c)).ToList());
        }

        /// <summary>
        /// Puts an earlier calibration of the room back in force. It is applied as a new entry with
        /// the same points, so the history keeps showing when each one was actually used.
        /// </summary>
        [HttpPost("rfid/calibration/rooms/{roomId:guid}/history/{id:int}/reapply")]
        public async Task<IActionResult> ReapplyRoomCalibration(Guid roomId, int id)
        {
            var earlier = await _unitOfWork.RoomCalibrations.GetInRoom(roomId, id);

            if (earlier == null)
                return NotFound($"Room {roomId} has no calibration {id}.");

            var notes = earlier.Notes == null
                ? $"Re-applied #{earlier.Id}"
                : $"Re-applied #{earlier.Id}: {earlier.Notes}";

            var calibration = await Activate(roomId, earlier.Points.Select(p => (p.Distance, p.Rssi)), notes);

            return Ok(DescribeInForce(roomId, calibration));
        }

        /// <summary>
        /// Stops using the room's own calibration, so it goes back to the built-in table. The
        /// calibration stays in the history. Returns the calibration now in force.
        /// </summary>
        [HttpDelete("rfid/calibration/rooms/{roomId:guid}")]
        public async Task<IActionResult> ResetRoomCalibration(Guid roomId)
        {
            if (await _unitOfWork.Rooms.getRoomById(roomId) == null)
                return NotFound($"Room {roomId} does not exist.");

            await Deactivate(roomId, DateTime.Now);

            return Ok(DescribeInForce(roomId, null));
        }

        /// <summary>
        /// Closes the room's active calibration and makes the given points the new one. The close is
        /// saved first: at most one active calibration per room is enforced by a unique index.
        /// </summary>
        private async Task<RoomCalibration> Activate(Guid roomId, IEnumerable<(double Distance, double Rssi)> points, string? notes)
        {
            var now = DateTime.Now;

            await Deactivate(roomId, now);

            var calibration = new RoomCalibration { RoomId = roomId, AppliedAt = now, Notes = notes };
            foreach (var (distance, rssi) in points.OrderBy(p => p.Distance))
                calibration.Points.Add(new RoomCalibrationPoint { Distance = distance, Rssi = rssi });

            await _unitOfWork.RoomCalibrations.Add(calibration);
            await _unitOfWork.RoomCalibrations.Save();

            return calibration;
        }

        private async Task Deactivate(Guid roomId, DateTime when)
        {
            var active = await _unitOfWork.RoomCalibrations.GetActiveForRoom(roomId);

            if (active == null)
                return;

            active.DeactivatedAt = when;
            await _unitOfWork.RoomCalibrations.Save();
        }

        private static string? ValidatePoints(CalibrationFitResource resource)
        {
            if (resource.Points == null || resource.Points.Count < 2)
                return "At least two points are required to fit the model.";

            if (resource.Points.Any(p => p.Distance <= 0))
                return "Every point must have a distance greater than zero.";

            if (resource.Points.Select(p => p.Distance).Distinct().Count() < 2)
                return "The points must span at least two different distances.";

            return null;
        }

        private static List<(double Distance, double Rssi)> ToTuples(CalibrationFitResource resource) =>
            resource.Points.Select(p => (p.Distance, p.Rssi)).ToList();

        private static CalibrationInForceDto DescribeInForce(Guid? roomId, RoomCalibration? calibration)
        {
            var points = calibration != null && calibration.Points.Count > 0
                ? calibration.Points.Select(p => (p.Distance, p.Rssi)).ToList()
                : RfidDistanceCalculator.CalibrationPoints.Select(p => (p.Distance, p.Rssi)).ToList();

            var described = Describe(points);

            return new CalibrationInForceDto
            {
                ReferenceRssi = described.ReferenceRssi,
                PathLossExponent = described.PathLossExponent,
                WorstErrorPercent = described.WorstErrorPercent,
                Points = described.Points,
                Verdict = described.Verdict,
                CalibrationPointsSnippet = described.CalibrationPointsSnippet,
                RoomId = roomId,
                IsRoomCalibration = calibration != null && calibration.Points.Count > 0,
                CalibrationId = calibration?.Id,
                AppliedAt = calibration?.AppliedAt,
                DeactivatedAt = calibration?.DeactivatedAt,
                IsActive = calibration?.IsActive ?? true,
                Notes = calibration?.Notes
            };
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
