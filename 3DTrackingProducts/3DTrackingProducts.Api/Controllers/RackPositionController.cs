using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/rackPositions")]
    public class RackPositionController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public RackPositionController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet("{rackId:int}")]
        public async Task<IActionResult> GetByRack(int rackId)
        {
            var positions = await _unitOfWork.RackPositions.GetByRackIdAsync(rackId);

            return Ok(positions.Select(ToDto).ToList());
        }

        [HttpPost]
        public async Task<IActionResult> Create(RackPositionResource rackPositionResource)
        {
            var rack = await _unitOfWork.Racks.GetByIdWithRoomAsync(rackPositionResource.RackId);

            if (rack == null)
                return NotFound($"No rack with id: {rackPositionResource.RackId} found");

            if (rackPositionResource.Line < 1 || rackPositionResource.Line > rack.Lines ||
                rackPositionResource.Column < 1 || rackPositionResource.Column > rack.Columns)
            {
                return BadRequest($"Position must be within the rack matrix ({rack.Lines} lines x {rack.Columns} columns).");
            }

            var controlTagExists = await _unitOfWork.ControlTag.Any(ct => ct.EPC == rackPositionResource.Epc);

            if (!controlTagExists)
                return NotFound($"No control tag with epc: {rackPositionResource.Epc} found");

            if (await _unitOfWork.RackPositions.Any(rp => rp.EPC == rackPositionResource.Epc))
                return Conflict($"Control tag {rackPositionResource.Epc} is already assigned to a position.");

            if (await _unitOfWork.RackPositions.Any(rp => rp.RackId == rackPositionResource.RackId
                                                       && rp.Line == rackPositionResource.Line
                                                       && rp.Column == rackPositionResource.Column))
            {
                return Conflict($"Position (line {rackPositionResource.Line}, column {rackPositionResource.Column}) is already taken on this rack.");
            }

            var position = new RackPosition
            {
                Line = rackPositionResource.Line,
                Column = rackPositionResource.Column,
                Distance = rackPositionResource.Distance,
                EPC = rackPositionResource.Epc,
                RackId = rackPositionResource.RackId
            };

            await _unitOfWork.RackPositions.Add(position);
            await _unitOfWork.RackPositions.Save();

            position.Rack = rack;

            return CreatedAtAction(nameof(GetByRack), new { rackId = position.RackId }, ToDto(position));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, RackPositionUpdateResource rackPositionUpdateResource)
        {
            var position = await _unitOfWork.RackPositions.SingleOrDefault(rp => rp.Id == id);

            if (position == null)
                return NotFound($"No rack position with id: {id} found");

            var rack = await _unitOfWork.Racks.GetByIdWithRoomAsync(position.RackId);

            if (rackPositionUpdateResource.Line < 1 || rackPositionUpdateResource.Line > rack!.Lines ||
                rackPositionUpdateResource.Column < 1 || rackPositionUpdateResource.Column > rack.Columns)
            {
                return BadRequest($"Position must be within the rack matrix ({rack!.Lines} lines x {rack.Columns} columns).");
            }

            if (await _unitOfWork.RackPositions.Any(rp => rp.RackId == position.RackId
                                                       && rp.Line == rackPositionUpdateResource.Line
                                                       && rp.Column == rackPositionUpdateResource.Column
                                                       && rp.Id != id))
            {
                return Conflict($"Position (line {rackPositionUpdateResource.Line}, column {rackPositionUpdateResource.Column}) is already taken on this rack.");
            }

            position.Line = rackPositionUpdateResource.Line;
            position.Column = rackPositionUpdateResource.Column;
            position.Distance = rackPositionUpdateResource.Distance;

            await _unitOfWork.RackPositions.Save();

            position.Rack = rack;

            return Ok(ToDto(position));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var position = await _unitOfWork.RackPositions.SingleOrDefault(rp => rp.Id == id);

            if (position == null)
                return NotFound($"No rack position with id: {id} found");

            await _unitOfWork.RackPositions.Remove(position);
            await _unitOfWork.RackPositions.Save();

            return NoContent();
        }

        /// <summary>
        /// The rack position a control tag marks. Used when the operator aims at the tag on the
        /// floor, to show which slot they are about to register a product into.
        /// </summary>
        [HttpGet("controlTags/{epc}")]
        public async Task<IActionResult> GetByControlTag(string epc)
        {
            var position = await _unitOfWork.RackPositions.GetByControlTagEpcAsync(epc);

            if (position == null)
                return NotFound($"Control tag {epc} is not assigned to any rack position.");

            return Ok(ToDto(position));
        }

        /// <summary>
        /// Records that a product sits at the position marked by a control tag. Registrations are
        /// appended rather than replaced, so a tag moving between positions leaves a history and the
        /// most recent entry is the current location.
        /// </summary>
        [HttpPost("tags")]
        public async Task<IActionResult> RegisterProduct(RegisterProductResource resource)
        {
            if (string.IsNullOrWhiteSpace(resource.ControlTagEpc) || string.IsNullOrWhiteSpace(resource.TagEpc))
                return BadRequest("Both controlTagEpc and tagEpc are required.");

            if (resource.Distance < 0)
                return BadRequest("distance cannot be negative.");

            var position = await _unitOfWork.RackPositions.GetByControlTagEpcAsync(resource.ControlTagEpc);

            if (position == null)
                return NotFound($"Control tag {resource.ControlTagEpc} is not assigned to any rack position.");

            if (!await _unitOfWork.Tags.Any(t => t.EPC == resource.TagEpc))
                return NotFound($"No tag with epc: {resource.TagEpc} found");

            var registration = new RackPositionTag
            {
                RackPositionId = position.Id,
                TagEpc = resource.TagEpc,
                Distance = resource.Distance,
                Created = DateTime.Now
            };

            await _unitOfWork.RackPositionsTags.Add(registration);
            await _unitOfWork.RackPositionsTags.Save();

            return CreatedAtAction(nameof(GetTagPosition), new { epc = resource.TagEpc }, new RackPositionTagDto
            {
                Id = registration.Id,
                RackPositionId = registration.RackPositionId,
                TagEpc = registration.TagEpc,
                Distance = registration.Distance,
                Created = registration.Created
            });
        }

        /// <summary>
        /// Removes a single registration. Aiming a directional antenna is easy to get wrong, so the
        /// operator needs a way to undo a scan without an administrator editing the database.
        /// </summary>
        [HttpDelete("tags/{id:int}")]
        public async Task<IActionResult> DeleteRegistration(int id)
        {
            var registration = await _unitOfWork.RackPositionsTags.SingleOrDefault(rpt => rpt.Id == id);

            if (registration == null)
                return NotFound($"No registration with id: {id} found");

            await _unitOfWork.RackPositionsTags.Remove(registration);
            await _unitOfWork.RackPositionsTags.Save();

            return NoContent();
        }

        [HttpGet("tags/{epc}/position")]
        public async Task<IActionResult> GetTagPosition(string epc)
        {
            var rackPositionTag = await _unitOfWork.RackPositionsTags.GetLatestByTagEpcAsync(epc);

            if (rackPositionTag?.RackPosition?.Rack == null)
                return NotFound($"No rack position registered for tag: {epc}");

            return Ok(ToTagRackPositionDto(rackPositionTag));
        }

        /// <summary>
        /// Every place this tag has ever been registered, newest first - registrations are appended
        /// rather than replaced (see RackPositionTag), so this is the full "position over time" for a
        /// product, not just where it is right now.
        /// </summary>
        [HttpGet("tags/{epc}/history")]
        public async Task<IActionResult> GetTagPositionHistory(string epc)
        {
            var history = await _unitOfWork.RackPositionsTags.GetHistoryByTagEpcAsync(epc);

            var entries = history
                .Where(rpt => rpt.RackPosition?.Rack != null)
                .Select(ToTagRackPositionDto)
                .ToList();

            if (entries.Count == 0)
                return NotFound($"No rack position registered for tag: {epc}");

            return Ok(entries);
        }

        /// <summary>
        /// Headline numbers for the dashboard: how many products have a position on record, and how
        /// many registrations back them. The two differ because registrations are appended rather
        /// than replaced, so a product re-scanned five times counts once as a product and five
        /// times as a registration.
        /// </summary>
        [HttpGet("tags/summary")]
        public async Task<IActionResult> GetRegistrationSummary()
        {
            return Ok(new RegistrationSummaryDto
            {
                ProductsPlaced = await _unitOfWork.RackPositionsTags.CountDistinctTagsAsync(),
                Registrations = await _unitOfWork.RackPositionsTags.Count()
            });
        }

        private static TagRackPositionDto ToTagRackPositionDto(RackPositionTag rackPositionTag)
        {
            var position = rackPositionTag.RackPosition!;
            var rack = position.Rack!;
            var room = rack.Room;

            return new TagRackPositionDto
            {
                Id = rackPositionTag.Id,
                TagEpc = rackPositionTag.TagEpc,
                Line = position.Line,
                Column = position.Column,
                Distance = rackPositionTag.Distance,
                Created = rackPositionTag.Created,
                RackId = rack.Id,
                RackName = rack.Name,
                RackLines = rack.Lines,
                RackColumns = rack.Columns,
                RackPosX = rack.PositionX,
                RackPosY = rack.PositionY,
                RoomId = rack.RoomId,
                RoomName = room?.Name,
                RoomWidth = room?.Width ?? 0,
                RoomLength = room?.Length ?? 0
            };
        }

        private static RackPositionDto ToDto(RackPosition position) => new RackPositionDto
        {
            Id = position.Id,
            Line = position.Line,
            Column = position.Column,
            Distance = position.Distance,
            Epc = position.EPC,
            Rack = position.Rack == null ? null : new RackDto
            {
                Id = position.Rack.Id,
                Name = position.Rack.Name,
                Lines = position.Rack.Lines,
                Columns = position.Rack.Columns,
                PositionX = position.Rack.PositionX,
                PositionY = position.Rack.PositionY,
                RoomId = position.Rack.RoomId,
                Room = position.Rack.Room?.Name
            },
            RackPositionsTags = position.RackPositionsTags.Select(rpt => new RackPositionTagDto
            {
                Id = rpt.Id,
                RackPositionId = rpt.RackPositionId,
                TagEpc = rpt.TagEpc,
                Distance = rpt.Distance,
                Created = rpt.Created
            }).ToList()
        };
    }
}
