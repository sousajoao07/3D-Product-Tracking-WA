using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class LogController : Controller
    {
        private readonly ILogger<LogController> _logger;
        private readonly AppDBContext _context;
        public LogController(AppDBContext context, ILogger<LogController> logger)
        {
            _logger = logger;
            _context = context;
        }

        [HttpGet(Name = "GetLogs")]
        public async Task<ActionResult<List<Log>>> GetLogs()
        {
            return Ok(await _context.Logs.ToListAsync());
        }
    }
}
