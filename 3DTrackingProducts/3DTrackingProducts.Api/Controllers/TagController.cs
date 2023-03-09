using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence.Repositories;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography.Xml;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/tags")]
    public class TagController : ControllerBase
    {
        private readonly ILogger<TagController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public TagController(ILogger<TagController> logger, IUnitOfWork unitOfWork, IMapper mapper)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        //Get endpoint for returning all tags registerd
        [HttpGet("all")]
        public async Task<IActionResult> GetAllTags()
        {
            var tags = await _unitOfWork.Tags.GetAllTags();
            IList<TagDto> tagsDtos = new List<TagDto>();
            foreach(var tag in tags)
            {
                var category = await _unitOfWork.CategoryRepository.GetByIdAsync(tag.CategoryId);
                tagsDtos.Add(new TagDto ( tag.EPC, category.Name , tag.Description ));
            };
            return Ok(tagsDtos);
        }

        //Get endpoint for return tag with especific epc
        [HttpGet("{epc}")]
        public async Task<IActionResult> GetTag(string epc)
        {
            if(epc.IsNullOrEmpty() || !epc.StartsWith("EPC"))
            {
                return BadRequest($"EPC Field cant be empty and must start with 'EPC'");
            }

            Tag? tag = await _unitOfWork.Tags.GetTagWithEPC(epc);
            if(tag == null)
            {
                return NotFound($"No tag registered with epc: {epc}");
            }
            return Ok(tag);
        }


        //Post endpoint to register new tag
        [HttpPost]
        public async Task<IActionResult> AddTag(TagResource tagResource)
        {
            var newTag = _mapper.Map<TagResource, Tag>(tagResource);

            Tag? tag = await _unitOfWork.Tags.GetTagWithEPC(tagResource.EPC);
            
            if(tag != null)
            {
                return Conflict("Can't register tag with epc: {epc} because there's already a tag registered with that EPC");
            }

            Category? category = await _unitOfWork.CategoryRepository.GetByIdAsync(tagResource.CategoryId);

            if(category == null)
            {
                return NotFound($"No category with id: {tagResource.CategoryId} found");
            }

            if (!await _unitOfWork.Tags.AddTag(newTag))
            {
                return StatusCode(500, $"There was an error that prevented the service from inserting tag: {newTag}");
            }

            return CreatedAtAction(nameof(AddTag),new { epc = newTag.EPC}, newTag);
        }

        //Delete endpoint to delete tag and logs associated the tag
        [HttpDelete("{epc}")]
        public async Task<IActionResult> DeleteTag(string epc)
        {
            if (epc.IsNullOrEmpty() || !epc.StartsWith("EPC"))
            {
                return BadRequest($"EPC field cant be empty and must start with 'EPC'");
            }

            Tag? tag = await _unitOfWork.Tags.GetTagWithEPC(epc);
            if(tag == null)
            {
                return NotFound("Tried to delete unregistered tag");
            }

            if(!await _unitOfWork.Logs.DeleteLogsFromTagWithEPC(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting logs from tag: {tag}");
            }

            if(!await _unitOfWork.TagPositions.DeleteTagPositionsFromTagWithEPC(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting recorder positions from tag: {tag}");
            }

            if(!await _unitOfWork.Tags.DeleteTag(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting tag: {tag}");
            }

            return NoContent();
        }
      
    }
}
