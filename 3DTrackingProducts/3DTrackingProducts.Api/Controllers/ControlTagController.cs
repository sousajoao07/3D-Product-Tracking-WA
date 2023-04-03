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
						PositionX = r.PositionX,
						PositionY = r.PositionY,
						Room = room == null ? null : room.Name
						}
					);
			};
		
			return Ok(controlTags);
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
                        PositionX = r.PositionX,
                        PositionY = r.PositionY,
                        Room = room == null ? null : room.Name
                    }
                    );
            };

            return Ok(controlTags);
        }

        [HttpDelete("{id}")]
		public async Task<IActionResult> Delete(string epc)
		{
			var tag = (await _unitOfWork.ControlTag.Find(c => c.EPC == epc)).ToList()[0];

			if (tag != null)
				await _unitOfWork.ControlTag.Remove(tag);
				await _unitOfWork.ControlTag.Save();

			return Ok();
		}

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string epc, ControlTagResource controlTagResource)
        {
            var controlTag = _mapper.Map<ControlTagResource, ControlTag>(controlTagResource);
			var updatedControlTag = await _unitOfWork.ControlTag.UpdateControlTagAsync(epc, controlTag);

			if (updatedControlTag == null)
				return NotFound("This tag does not exist.");
			
            return Ok(updatedControlTag);
        }

    }
}

