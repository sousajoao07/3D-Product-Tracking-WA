using System;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Models.Auth;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
	[ApiController]
	[Route("api")]
	public class Tag3DPositionController : ControllerBase
	{
        private readonly ILogger<LogController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public Tag3DPositionController(ILogger<LogController> logger, IUnitOfWork unitOfWork, IMapper mapper)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        [HttpPost("tag3D/position")]
        public async Task<IActionResult> PostPosition(DistanceTimeStampResource distanceTimeStamp)
        {
            var logs = await _unitOfWork.Logs.GetAll();

            var logTagLeft = logs.FirstOrDefault(l => IsWithinTimeThreshold(l.Timestamp, distanceTimeStamp.TSControlTag1));
            var logTagRight = logs.FirstOrDefault(l => IsWithinTimeThreshold(l.Timestamp, distanceTimeStamp.TSControlTag2));
            var logTagPosUnknown = logs.FirstOrDefault(l => IsWithinTimeThreshold(l.Timestamp, distanceTimeStamp.TSHeight));

            if (logTagLeft == null || logTagRight == null)
            {
                return NotFound("Missing logs of tags to match this request.");
            }

            var tagEPCLeft = logTagLeft?.ControlTagEPC;
            var tagEPCRight = logTagRight?.ControlTagEPC;
            var tagEPCPosUnknown = logTagPosUnknown?.TagEPC;

            var controlTagDict = (await _unitOfWork.ControlTag.GetAll())
                .ToDictionary(t => t.EPC);

            if (!controlTagDict.TryGetValue(tagEPCLeft, out var controlTagLeft) ||
                !controlTagDict.TryGetValue(tagEPCRight, out var controlTagRight))            
            {
                return NotFound($"One or more tags were not found.");
            }

            var tagPosUnknown = (await _unitOfWork.Tags.GetAll())
                .FirstOrDefault(t => t.EPC == tagEPCPosUnknown);

            if (tagPosUnknown == null)
            {
                return NotFound($"Tag: {tagEPCPosUnknown} was not found.");
            }

            var tag3DPosition = Calculate3DPosition.GetPositionAbsolute(
                controlTagLeft,
                (float)distanceTimeStamp.DistanceLeft,
                controlTagRight,
                (float)distanceTimeStamp.DistanceRight,
                tagPosUnknown,
                (float)distanceTimeStamp.DistanceHeight);

            //save data for relative position and return relative and absolute

            var newTag3DPosition = new Tag3DPosition
            {
                Id = Guid.NewGuid(),
                ControlTagEPCLeft = tagEPCLeft,
                ControlTagEPCRight = tagEPCRight,
                TagEPC = tagEPCPosUnknown,
                DateTimeRegistered = DateTime.Now, //server datetime
                DistanceLeft = distanceTimeStamp.DistanceLeft,
                DistanceRight = distanceTimeStamp.DistanceRight,
                DistanceHigh = distanceTimeStamp.DistanceHeight,
                RelativePosX = tag3DPosition.RelTagX,
                RelativePosY = tag3DPosition.RelTagY,
                RelativePosZ = 0, //to remove

            };

            await _unitOfWork.Tag3DPosition.Add(newTag3DPosition); //add new tag

            await _unitOfWork.Tag3DPosition.Save(); //save

            return Ok(tag3DPosition); //return to user the result (DTO)
        }

        private bool IsWithinTimeThreshold(DateTime logTimestamp, DateTime targetTimestamp)
        {
            return Math.Abs((logTimestamp - targetTimestamp).TotalSeconds) <= 30;
        }

        [HttpGet("tag3D/position/absolute/{tagEPC}")]
        public async Task<IActionResult> GetLastAbsolutePosition(string tagEPC)
        {
            var tag3DPosition = await _unitOfWork.Tag3DPosition.GetLastTag3DPosition(tagEPC);

            if(tag3DPosition == null)
            {
                return NotFound();
            }

            var controlTagDict = (await _unitOfWork.ControlTag.GetAll())
               .ToDictionary(t => t.EPC);

            if (!controlTagDict.TryGetValue(tag3DPosition.ControlTagEPCLeft, out var controlTagLeft) ||
                !controlTagDict.TryGetValue(tag3DPosition.ControlTagEPCRight, out var controlTagRight))
            {
                return NotFound($"One or more tags were not found.");
            }

            var tagPosUnknown = (await _unitOfWork.Tags.GetAll())
                .FirstOrDefault(t => t.EPC == tag3DPosition.TagEPC);

            if (tagPosUnknown == null)
            {
                return NotFound($"Tag: {tag3DPosition.TagEPC} was not found.");
            }

            // now with data pos relative its possible to get the values
            // it's just needs to get the position absolute of control tags that can change thru time (eg: if room size changes or changes room)

            var position3DDto = Calculate3DPosition.GetPositionAbsolute(
                controlTagLeft,
                (float)tag3DPosition.DistanceLeft,
                controlTagRight,
                (float)tag3DPosition.DistanceRight,
                tagPosUnknown,
                (float)tag3DPosition.DistanceHigh);

            return Ok(position3DDto);
        }

        [HttpGet("tag3D/position/{tagEPC}")]
        public async Task<IActionResult> GetPosition(string tagEPC)
        {
            var tagPosition = (await _unitOfWork.Tag3DPosition.Find(t=>t.TagEPC == tagEPC)).FirstOrDefault();

            if (tagPosition == null)
            {
                return NotFound($"Position of Tag {tagEPC} was not found.");
            }

            return Ok(tagPosition);

        }
    }
}

