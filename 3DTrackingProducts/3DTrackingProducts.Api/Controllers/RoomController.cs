using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/rooms")]
    public class RoomController : ControllerBase
    {

        private readonly ILogger<RoomController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public RoomController(ILogger<RoomController> logger, IUnitOfWork unitOfWork, IMapper mapper)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllRooms()
        {
            return Ok(await _unitOfWork.Rooms.getAllRooms());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetRoomById(Guid id)
        {
            Room? room = await _unitOfWork.Rooms.getRoomById(id);
            if (room == null)
            {
                return NotFound($"No Room with id: {id} found");
            }
            return Ok(room);
        }

        [HttpGet("ips/{ipaddress}")]
        public async Task<IActionResult> GetRoomByIPAddress(string ipaddress)
        {
            Room? room = await _unitOfWork.Rooms.getRoomByIPAddress(ipaddress);
            if (room == null)
            {
                return NotFound($"No Room with ipAddress: {ipaddress} found");
            }
            return Ok(room);
        }

        [HttpPost]
        public async Task<IActionResult> AddRoom(RoomResource roomResource)
        {
            var roomToAdd = _mapper.Map<RoomResource, Room>(roomResource);

            Room? room = await _unitOfWork.Rooms.getRoomByIPAddress(roomToAdd.ipAddressAntenna1);
            if (room != null)
            {
                return Conflict($"Room with ipAddress: {roomToAdd.ipAddressAntenna1}");
            }

            room = await _unitOfWork.Rooms.getRoomByIPAddress(roomToAdd.ipAddressAntenna2);
            if (room != null)
            {
                return Conflict($"Room with ipAddress: {roomToAdd.ipAddressAntenna2}");
            }

            if (
                Request.HasFormContentType &&
                Request.Form != null &&
                Request.Form.Count > 0 &&
                Request.Form.Files != null &&
                Request.Form.Files.Count > 0
            )
            {
                IFormFile file = Request.Form.Files[0];
                MemoryStream ms = new MemoryStream();
                file.CopyTo(ms);
                roomToAdd.image = ms.ToArray();
                ms.Close();
                ms.Dispose();
            }

            if (!await _unitOfWork.Rooms.AddRoom(roomToAdd))
            {
                return StatusCode(500, $"There was an error that prevented the service from inserting room: {room}");
            }

            return CreatedAtAction(nameof(AddRoom), new { ipAddress1 = roomToAdd.ipAddressAntenna1, ipAddress2 = roomToAdd.ipAddressAntenna2 }, roomToAdd);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRoom(Guid id, RoomResource roomResource)
        {
            var room = _mapper.Map<RoomResource, Room>(roomResource);

            Room? roomToUpdate = await _unitOfWork.Rooms.getRoomById(id);
            if (roomToUpdate == null)
            {
                return NotFound($"No Room with id: {id} found");
            }

            if (
                Request.HasFormContentType &&
                Request.Form != null &&
                Request.Form.Count > 0 &&
                Request.Form.Files != null &&
                Request.Form.Files.Count > 0
            )
            {
                IFormFile file = Request.Form.Files[0];
                MemoryStream ms = new MemoryStream();
                file.CopyTo(ms);
                room.image = ms.ToArray();
                ms.Close();
                ms.Dispose();
            }

            if (!await _unitOfWork.Rooms.UpdateRoom(id, room))
            {
                return StatusCode(500, $"There was an error that prevented the service from updating room with id: {id}");
            }
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRoom(Guid id)
        {
            Room? roomToUpdate = await _unitOfWork.Rooms.getRoomById(id);
            if (roomToUpdate == null)
            {
                return NotFound($"No Room with id: {id} found");
            }

            if (!await _unitOfWork.Rooms.DeleteRoom(id))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting room with id: {id}");
            }
            return NoContent();
        }
    }
}
