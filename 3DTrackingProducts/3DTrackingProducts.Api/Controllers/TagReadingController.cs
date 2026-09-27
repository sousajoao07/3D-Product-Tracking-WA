using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Resources;
using _3DTrackingProducts.Api.Utils;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
    /// <summary>
    /// Reads the recent reader logs and answers what the antenna is currently pointed at.
    /// </summary>
    [ApiController]
    [Route("api/readings")]
    public class TagReadingController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public TagReadingController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// The control tag the antenna is most likely aimed at: strongest signal in the window,
        /// most recent read breaking ties. This is the first step of registering a product - it
        /// identifies which rack position the operator is standing over.
        /// </summary>
        [HttpGet("controlTags/strongest")]
        public async Task<IActionResult> GetStrongestControlTag(
            [FromQuery] int windowSeconds = 10,
            [FromQuery] int? minimumReadCount = null,
            [FromQuery] string? ipAddress = null,
            [FromQuery] int? maxAgeSeconds = null,
            [FromQuery] Guid? roomId = null)
        {
            var readings = await GetReadings(windowSeconds, ipAddress, roomId, maxAgeSeconds);

            var strongest = TagReadingAnalyzer
                .RankByStrength(readings.Where(r => r.IsControlTag), minimumReadCount ?? TagReadingAnalyzer.DefaultMinimumReadCount)
                .FirstOrDefault();

            if (strongest == null)
                return NotFound($"No control tag read in the last {windowSeconds} seconds.");

            return Ok(strongest);
        }

        /// <summary>
        /// Tags heard in the window, strongest first. Use it to see what the antenna is picking up
        /// before committing to a reading.
        /// </summary>
        [HttpGet("tags/strongest")]
        public async Task<IActionResult> GetStrongestTags(
            [FromQuery] int windowSeconds = 10,
            [FromQuery] int top = 5,
            [FromQuery] int? minimumReadCount = null,
            [FromQuery] bool includeControlTags = false,
            [FromQuery] int? maxAgeSeconds = null,
            [FromQuery] Guid? roomId = null)
        {
            var readings = await GetReadings(windowSeconds, null, roomId, maxAgeSeconds);

            if (!includeControlTags)
                readings = readings.Where(r => !r.IsControlTag).ToList();

            var ranked = TagReadingAnalyzer
                .RankByStrength(readings, minimumReadCount ?? TagReadingAnalyzer.DefaultMinimumReadCount)
                .Take(top)
                .ToList();

            return Ok(ranked);
        }

        /// <summary>
        /// Identifies which tag the laser was actually pointed at, by scoring each RF candidate
        /// against the distance the laser measured. Returns the candidate list alongside the match
        /// so a low-confidence result can be shown to the operator instead of silently accepted.
        /// </summary>
        [HttpPost("match")]
        public async Task<IActionResult> MatchByLaser(TagMatchResource resource)
        {
            if (resource.LaserDistance <= 0)
                return BadRequest("laserDistance must be greater than zero.");

            if (resource.WindowSeconds <= 0)
                return BadRequest("windowSeconds must be greater than zero.");

            var readings = await GetReadings(resource.WindowSeconds, resource.IpAddress, resource.RoomId, resource.MaxAgeSeconds, resource.Since);

            var match = TagReadingAnalyzer.MatchByLaserDistance(
                readings.Where(r => !r.IsControlTag),
                resource.LaserDistance,
                resource.ToleranceMeters ?? TagReadingAnalyzer.DefaultToleranceMeters,
                resource.MinimumReadCount ?? TagReadingAnalyzer.DefaultMinimumReadCount);

            return Ok(match);
        }

        /// <summary>
        /// How long the reader may be silent before its last readings stop counting as "current".
        /// </summary>
        private const int DefaultMaxAgeSeconds = 60;

        private async Task<List<TagReadingDto>> GetReadings(int windowSeconds, string? ipAddress, Guid? roomId, int? maxAgeSeconds = null, DateTime? since = null)
        {
            var logs = await _unitOfWork.Logs.GetReadingWindow(
                windowSeconds,
                maxAgeSeconds ?? DefaultMaxAgeSeconds,
                ipAddress,
                since);

            // Distances come from the calibration of the room being scanned, when the caller says
            // which one it is; otherwise from the built-in table.
            var calibration = roomId.HasValue
                ? RfidDistanceCalculator.For(await _unitOfWork.RoomCalibrations.GetActiveForRoom(roomId.Value))
                : RfidDistanceCalculator.DefaultCalibration;

            var readings = TagReadingAnalyzer.Aggregate(logs, calibration);

            await FillDescriptions(readings);

            return readings;
        }

        /// <summary>
        /// Joins each reading with the description under which the tag was registered. Kept out of
        /// the analyzer, which knows only about logs and must stay usable offline; the registry
        /// lookup belongs to the controller that already has the unit of work.
        /// </summary>
        private async Task FillDescriptions(IReadOnlyList<TagReadingDto> readings)
        {
            if (readings.Count == 0)
                return;

            var epcs = readings.Select(r => r.Epc).ToList();
            var descriptions = new Dictionary<string, string?>();

            foreach (var tag in await _unitOfWork.Tags.Find(t => epcs.Contains(t.EPC)))
                descriptions[tag.EPC] = tag.Description;

            foreach (var controlTag in await _unitOfWork.ControlTag.Find(ct => epcs.Contains(ct.EPC)))
                descriptions[controlTag.EPC] = controlTag.Description;

            foreach (var reading in readings)
            {
                if (descriptions.TryGetValue(reading.Epc, out var description))
                    reading.Description = description;
            }
        }
    }
}
