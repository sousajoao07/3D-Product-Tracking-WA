using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/tags")]
    public class TagController : Controller
    {
        private readonly ILogger<TagController> _logger;
        private readonly ApplicationDbContext _context = new ApplicationDbContext();

        public TagController(){}

        public TagController(ApplicationDbContext context, ILogger<TagController> logger)
        {
            _logger = logger;
            _context = context;
        }

        //Get endpoint for returning all tags registerd
        [HttpGet("all")]
        public async Task<ActionResult<List<Tag>>> GetAllTags()
        {
            return Ok(await _context.Tags.ToListAsync());
        }

        //Get endpoint for return tag with especific epc
        [HttpGet("{epc}")]
        public async Task<ActionResult<Tag>> GetTag(string epc)
        {
            Tag? tag = await _context.Tags.FirstAsync(tag => tag.EPC == epc);
            if(tag == null)
            {
                return NotFound($"No tag registered with epc: {epc}");
            }
            return Ok(tag);
        }


        //Post endpoint to register new tag
        [HttpPost]
        public async Task<ActionResult<List<Tag>>> AddTag(Tag newTag)
        {
            Tag? tag = await _context.Tags.FirstAsync(t => t.EPC == newTag.EPC);
            if(tag != null)
            {
                return BadRequest("Can't register tag with epc: {epc} because there's already a tag registered with that EPC");
            }

            _context.Tags.Add(newTag);
            await _context.SaveChangesAsync();

            return Ok(await _context.Tags.ToListAsync());
        }

        //Delete endpoint to delete tag and logs associated the tag
        [HttpDelete("{epc}")]
        public async Task<ActionResult<List<Tag>>> DeleteTag(string epc)
        {
            Tag? tag = await _context.Tags.FirstAsync(t => t.EPC == epc);
            if(tag == null)
            {
                return NotFound("Tried to delete unregistered tag");
            }

            List<Log> logsFromTag = await _context.Logs.Where(l => l.TagId == tag.Id).ToListAsync();
            if(logsFromTag != null && logsFromTag.Count > 0)
            {
                foreach(Log log in logsFromTag)
                {
                    _context.Logs.Remove(log);
                }
            }

            _context.Tags.Remove(tag);
            await _context.SaveChangesAsync();

            return Ok(await _context.Tags.ToListAsync());
        }
    }
}
