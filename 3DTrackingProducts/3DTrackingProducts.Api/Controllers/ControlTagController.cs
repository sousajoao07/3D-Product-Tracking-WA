using System;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Migrations;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
	[ApiController]
	[Route("api/controlTag")]
	public class ControlTagController : ControllerBase
	{
		private readonly ILogger<LogController> _logger;
		private readonly IUnitOfWork _unitOfWork;
		private readonly IMapper _mapper;

		public ControlTagController(ILogger<LogController> logger, IUnitOfWork unitOfWork, IMapper mapper)
		{
			_logger = logger;
			_unitOfWork = unitOfWork;
			_mapper = mapper;
		}

		[HttpPost("")]
		public async Task<IActionResult> Create(ControlTagResource controlTagResource)
		{
			var exist = await _unitOfWork.ControlTag.Any(ct => ct.EPC == controlTagResource.Epc);

			if (exist)
			{
				return BadRequest("This request have an epc that already exists. EPC must be unique.");
            }

			var controlTag = _mapper.Map<ControlTagResource, ControlTag>(controlTagResource);
			
			await _unitOfWork.ControlTag.Add(controlTag);
			await _unitOfWork.ControlTag.Save();
			

			return Ok();
		}

		[HttpGet("all")]
		public async Task<IActionResult> GetAll()
		{
			IList<ControlTagDto> controlTags = new List<ControlTagDto>();
			var result = await _unitOfWork.ControlTag.GetAll();
			foreach(var r in result)
			{
				Room? room = await _unitOfWork.Rooms.getRoomById(r.RoomId);
				controlTags.Add(
					new ControlTagDto {
						Epc = r.EPC,
						Description = r.Description,
						Room = room == null ? null : room.Name,
						RoomId = room == null ? null : room.id
						}
					);
			};
		
			return Ok(controlTags);
		}

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailable()
        {
            var assignedEpcs = (await _unitOfWork.RackPositions.GetAll()).Select(rp => rp.EPC).ToHashSet();
            var controlTags = await _unitOfWork.ControlTag.GetAll();

            var available = controlTags
                .Where(ct => !assignedEpcs.Contains(ct.EPC))
                .Select(ct => new ControlTagDto
                {
                    Epc = ct.EPC,
                    Description = ct.Description,
                    RoomId = ct.RoomId
                })
                .ToList();

            return Ok(available);
        }

        [HttpGet("{roomId}")]
        public async Task<IActionResult> GetTagsByRoomId(string roomId)
        {
			var result = await _unitOfWork.ControlTag.GetControlTagsByRoomAsync(Guid.Parse(roomId));

			if (result == null)
				return NotFound("The specified room does not have tags associated.");
			
            IList<ControlTagDto> controlTags = new List<ControlTagDto>();
            foreach(var r in result){
                Room? room = await _unitOfWork.Rooms.getRoomById(r.RoomId);

                controlTags.Add(
                    new ControlTagDto
                    {
                        Epc = r.EPC,
                        Description = r.Description,
                        Room = room == null ? null : room.Name
                    }
                    );
            };

            return Ok(controlTags);
        }

        [HttpDelete("{epc}")]
		public async Task<IActionResult> Delete(string epc)
		{
			// Indexing the Find result blew up with an ArgumentOutOfRangeException (a 500) whenever
			// the EPC did not exist, and the missing braces meant Save() ran either way.
			var tag = await _unitOfWork.ControlTag.SingleOrDefault(c => c.EPC == epc);

			if (tag == null)
				return NotFound($"No control tag with epc: {epc} found");

			await _unitOfWork.ControlTag.Remove(tag);
			await _unitOfWork.ControlTag.Save();

			return Ok();
		}

        /// <summary>
        /// Edits a control tag. The EPC comes from the route and is never taken from the body: it is
        /// the tag's identity and the key a RackPosition binds to, so it stays fixed while the
        /// description and the room can be changed.
        /// </summary>
        [HttpPut("{epc}")]
        public async Task<IActionResult> Update(string epc, ControlTagResource controlTagResource)
        {
            if (string.IsNullOrWhiteSpace(controlTagResource.Description))
                return BadRequest("A description is required.");

            if (!Guid.TryParse(controlTagResource.RoomId, out var roomId))
                return BadRequest("A valid roomId is required.");

            var room = await _unitOfWork.Rooms.getRoomById(roomId);

            if (room == null)
                return NotFound($"No room with id: {roomId} found");

            var updatedControlTag = await _unitOfWork.ControlTag.UpdateControlTagAsync(
                epc, controlTagResource.Description, roomId);

            if (updatedControlTag == null)
                return NotFound("This tag does not exist.");

            return Ok(new ControlTagDto
            {
                Epc = updatedControlTag.EPC,
                Description = updatedControlTag.Description,
                Room = room.Name,
                RoomId = room.id
            });
        }

    }
}

