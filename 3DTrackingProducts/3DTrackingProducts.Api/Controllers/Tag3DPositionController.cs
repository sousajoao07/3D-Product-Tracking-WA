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

            var logTagLeft = logs.FirstOrDefault(l => IsWithinTimeThreshold(l.Timestamp, distanceTimeStamp.TSLeft));
            var logTagRight = logs.FirstOrDefault(l => IsWithinTimeThreshold(l.Timestamp, distanceTimeStamp.TSRight));
            var logTagPosUnknown = logs.FirstOrDefault(l => IsWithinTimeThreshold(l.Timestamp, distanceTimeStamp.TSHeight));

            if (logTagLeft == null || logTagRight == null)
            {
                return NotFound("Missing logs of tags to match this request.");
            }

            var tagEPCLeft = logTagLeft.TagEPC;
            var tagEPCRight = logTagRight.TagEPC;
            var tagEPCPosUnknown = logTagPosUnknown.TagEPC;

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

            var dto = Calculate3DPosition.GetPositionAbsolute(
                controlTagLeft,
                (float)distanceTimeStamp.DistanceLeft,
                controlTagRight,
                (float)distanceTimeStamp.DistanceRight,
                tagPosUnknown,
                (float)distanceTimeStamp.DistanceHeight);

            return Ok(dto);
        }

        private bool IsWithinTimeThreshold(DateTime logTimestamp, DateTime targetTimestamp)
        {
            return Math.Abs((logTimestamp - targetTimestamp).TotalSeconds) <= 30;
        }

        [HttpGet("tag3D/position/absolute/{tagEPC}")]
        public async Task<IActionResult> GetAbsolutePosition(string tagEPC)
        {

            return Ok();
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

