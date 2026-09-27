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

