using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography.Xml;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/tags")]
    public class TagController : Controller
    {
        private readonly ILogger<TagController> _logger;
        private readonly ITagService _tagService;
        private readonly ILogService _logService;

        public TagController(ILogger<TagController> logger, ITagService tagService, ILogService logService)
        {
            _logger = logger;
            _tagService = tagService;
            _logService = logService;
        }

        //Get endpoint for returning all tags registerd
        [HttpGet("all")]
        public async Task<ActionResult<List<Tag>>> GetAllTags()
        {
            return Ok(await _tagService.GetAllTags());
        }

        //Get endpoint for return tag with especific epc
        [HttpGet("{epc}")]
        public async Task<ActionResult<Tag>> GetTag(string epc)
        {
            if(epc.IsNullOrEmpty() || !epc.StartsWith("EPC"))
            {
                return BadRequest($"EPC Field cant be empty and must start with 'EPC'");
            }

            Tag? tag = await _tagService.GetTagWithEPC(epc);
            if(tag == null)
            {
                return NotFound($"No tag registered with epc: {epc}");
            }
            return Ok(tag);
        }


        //Post endpoint to register new tag
        [HttpPost]
        public async Task<ActionResult<Tag>> AddTag(Tag newTag)
        {
            Tag? tag = await _tagService.GetTagWithEPC(newTag.EPC);
            if(tag != null)
            {
                return Conflict("Can't register tag with epc: {epc} because there's already a tag registered with that EPC");
            }

            if (!await _tagService.AddTag(newTag))
            {
                return StatusCode(500, $"There was an error that prevented the service from inserting tag: {newTag}");
            }

            return CreatedAtAction(nameof(AddTag),new { epc = newTag.EPC}, newTag);
        }

        //Delete endpoint to delete tag and logs associated the tag
        [HttpDelete("{epc}")]
        public async Task<ActionResult<Tag>> DeleteTag(string epc)
        {
            if (epc.IsNullOrEmpty() || !epc.StartsWith("EPC"))
            {
                return BadRequest($"EPC field cant be empty and must start with 'EPC'");
            }

            Tag? tag = await _tagService.GetTagWithEPC(epc);
            if(tag == null)
            {
                return NotFound("Tried to delete unregistered tag");
            }

            if(!await _logService.DeleteLogsFromTagWithEPC(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting logs from tag: {tag}");
            }

            if(!await _tagService.DeleteTag(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting tag: {tag}");
            }

            return NoContent();
        }
    }
}
