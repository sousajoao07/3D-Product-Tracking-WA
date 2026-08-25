using System;
using System.Net.Mime;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
	[ApiController]
	[Route("api/roomTag")]
	public class RoomTagController(IUnitOfWork unitOfWork, IMapper mapper) : ControllerBase
	{
		[Route("")]
        [HttpPost]
        public async Task<IActionResult> AddRoomTag(RoomTagResource roomTagResource)
		{
            var roomTag = await unitOfWork.RoomsTags.GetByTagEPC(roomTagResource.TagEPC);
			if (roomTag == null)
			{
				roomTag = mapper.Map<RoomTagResource, RoomTag>(roomTagResource);
				
				await unitOfWork.RoomsTags.Add(roomTag);
				await unitOfWork.RoomsTags.Save();

                return CreatedAtAction(nameof(AddRoomTag), new { room = roomTag.RoomID, epc = roomTag.TagID }, roomTagResource);
            }
            else
			{
				return BadRequest(new { error = "Room and Tag are already associated." }); ;
			}
		}

		[Route("all")]
		[HttpGet]
		public async Task<IActionResult> GetRoomsTags()
		{
			var roomTags = await unitOfWork.RoomsTags.GetAll();
			return Ok(roomTags);
		}

		[Route("{id}")]
		[HttpGet]
		public async Task<IActionResult> GetRoomByEPC(string id, string tagEpc)
		{
			var roomTag = await unitOfWork.RoomsTags.GetByTagEPC(tagEpc);
			var room = await unitOfWork.Rooms.getRoomById(roomTag.RoomID);
			
			if(room == null)
			{
				return NotFound();
			}

			return Ok(new
            {
				roomId = room.id,
				roomName = room.Name
			});
		}
	}
}

