using System;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
	[ApiController]
	[Route("api")]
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

		[HttpPost("controlTag")]
		public async Task<IActionResult> Create(ControlTagResource controlTagResource)
		{
			var controlTag = _mapper.Map<ControlTagResource, ControlTag>(controlTagResource);

			await _unitOfWork.ControlTag.Add(controlTag);
			await _unitOfWork.ControlTag.Save();

			return Ok();
		}

		[HttpGet("controlTag/all")]
		public async Task<IActionResult> GetAll()
		{
			var result = await _unitOfWork.ControlTag.GetAll();

			return Ok(result);
		}

		[HttpDelete("controlTag/{id}")]
		public async Task<IActionResult> Delete(string id)
		{
			var tag = (await _unitOfWork.ControlTag.Find(c => c.Id == Guid.Parse(id))).ToList()[0];

			if (tag != null)
			{
				await _unitOfWork.ControlTag.Remove(tag);
				await _unitOfWork.ControlTag.Save();
			}

			return Ok();
		}

        [HttpPut("controlTag/{id}")]
        public async Task<IActionResult> Update(string id, ControlTagResource controlTagResource)
        {
            var controlTag = _mapper.Map<ControlTagResource, ControlTag>(controlTagResource);
			var updatedControlTag = await _unitOfWork.ControlTag.UpdateControlTagAsync(Guid.Parse(id), controlTag);
			if (updatedControlTag == null)
			{
				return NotFound("This tag does not exist.");
			}
            return Ok(updatedControlTag);
        }

    }
}

