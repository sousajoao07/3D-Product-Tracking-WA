using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/racks")]
    public class RackController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public RackController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var racks = await _unitOfWork.Racks.GetAllWithRoomAsync();

            return Ok(racks.Select(ToDto).ToList());
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var rack = await _unitOfWork.Racks.GetByIdWithRoomAsync(id);

            if (rack == null)
                return NotFound($"No rack with id: {id} found");

            return Ok(ToDto(rack));
        }

        [HttpPost]
        public async Task<IActionResult> Create(RackResource rackResource)
        {
            var room = await _unitOfWork.Rooms.getRoomById(rackResource.RoomId);

            if (room == null)
                return NotFound($"No room with id: {rackResource.RoomId} found");

            var outOfBounds = DescribeOutOfBounds(rackResource.PositionX, rackResource.PositionY, room);

            if (outOfBounds != null)
                return BadRequest(outOfBounds);

            var rack = new Rack
            {
                Name = rackResource.Name,
                Lines = rackResource.Lines,
                Columns = rackResource.Columns,
                PositionX = rackResource.PositionX,
                PositionY = rackResource.PositionY,
                RoomId = rackResource.RoomId
            };

            await _unitOfWork.Racks.Add(rack);
            await _unitOfWork.Racks.Save();

            rack.Room = room;

            return CreatedAtAction(nameof(GetById), new { id = rack.Id }, ToDto(rack));
        }

        [HttpPatch("{id:int}")]
        public async Task<IActionResult> Update(int id, RackPatchResource rackPatchResource)
        {
            var rack = await _unitOfWork.Racks.GetByIdWithRoomAsync(id);

            if (rack == null)
                return NotFound($"No rack with id: {id} found");

            if (rackPatchResource.Name != null)
                rack.Name = rackPatchResource.Name;

            if (rackPatchResource.Lines.HasValue)
                rack.Lines = rackPatchResource.Lines.Value;

            if (rackPatchResource.Columns.HasValue)
                rack.Columns = rackPatchResource.Columns.Value;

            var newX = rackPatchResource.PositionX ?? rack.PositionX;
            var newY = rackPatchResource.PositionY ?? rack.PositionY;

            if (rack.Room != null)
            {
                var outOfBounds = DescribeOutOfBounds(newX, newY, rack.Room);

                if (outOfBounds != null)
                    return BadRequest(outOfBounds);
            }

            rack.PositionX = newX;
            rack.PositionY = newY;

            await _unitOfWork.Racks.Save();

            return Ok(ToDto(rack));
        }

        /// <summary>
        /// The rack's position is what tells an operator where to walk in the room, so a rack placed
        /// outside the room's floor plan would send them nowhere and vanish off the 2D plan.
        /// Returns null when the position is valid.
        /// </summary>
        private static string? DescribeOutOfBounds(double x, double y, Room room)
        {
            if (x < 0 || y < 0 || x > room.Width || y > room.Length)
            {
                return $"Position ({x}, {y}) is outside room '{room.Name}', which is {room.Width} x {room.Length} meters.";
            }

            return null;
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rack = await _unitOfWork.Racks.SingleOrDefault(r => r.Id == id);

            if (rack == null)
                return NotFound($"No rack with id: {id} found");

            await _unitOfWork.Racks.Remove(rack);
            await _unitOfWork.Racks.Save();

            return NoContent();
        }

        private static RackDto ToDto(Rack rack) => new RackDto
        {
            Id = rack.Id,
            Name = rack.Name,
            Lines = rack.Lines,
            Columns = rack.Columns,
            PositionX = rack.PositionX,
            PositionY = rack.PositionY,
            RoomId = rack.RoomId,
            Room = rack.Room?.Name
        };
    }
}
