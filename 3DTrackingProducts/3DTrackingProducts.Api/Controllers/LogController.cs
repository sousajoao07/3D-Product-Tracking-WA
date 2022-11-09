using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/logs")]
    public class LogController : Controller
    {
        private readonly ILogger<LogController> _logger;
        private readonly ApplicationDbContext _context;
        public LogController(ApplicationDbContext context, ILogger<LogController> logger)
        {
            _logger = logger;
            _context = context;
        }


        //Get endpoint to return all records in logs table
        [HttpGet("all")]
        public async Task<ActionResult<List<Log>>> GetAllLogs()
        {
            return Ok(await _context.Logs.ToListAsync());
        }


        //Get endpoint to return records from log table from tag with especific epc
        [HttpGet("{epc}")]
        public async Task<ActionResult<List<Log>>> GetLogsWithEPC (string epc)
        {
            List<Log> epcLogsTry = await _context.Logs.ToListAsync();
            List<Log> epcLogs = await _context.Logs.Where(log => log.Tag.EPC == epc).ToListAsync();
            if(epcLogs.Count == 0 || epcLogs == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs");
            }
            return Ok(epcLogs);
        }

        //Get endpoint to return records from log table from tag with especific epc from especific ipadress (reader)
        [HttpGet("/{epc}/{ipaddress}")]
        public async Task<ActionResult<List<Log>>> GetLogsWithEPCFromIPAdress(string epc, string ipaddress)
        {
            List<Log> epcLogs = await _context.Logs.Where(log => log.Tag.EPC == epc && log.IPAddress == ipaddress).ToListAsync();
            if (epcLogs.Count == 0 || epcLogs == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs from IPAddress: {ipaddress}");
            }
            return Ok(epcLogs);
        }

        //Get endpoint to get angle from tag with especific epc between ipaddresses
        [HttpGet("/angle/{epc}/{ipaddress1}/{ipaddress2}/{dist_readers?}/{real_x?}/{real_y?}")]
        public async Task<ActionResult<AngleInfo>> GetAngleFromTagWithEPC(string epc, string ipaddress1, string ipaddress2, int dist_readers = 0, int real_x = 0, int real_y = 0)
        {
            //Search when IPAddress1
            List<Log> epcLogsFromIPAddress1 = await _context.Logs.Where(log => log.Tag.EPC == epc && log.IPAddress == ipaddress1).ToListAsync();
            if (epcLogsFromIPAddress1.Count == 0 || epcLogsFromIPAddress1 == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs from IPAddress: {ipaddress1}");
            }

            //Search when IPAddress2
            List<Log> epcLogsFromIPAddress2 = await _context.Logs.Where(log => log.Tag.EPC == epc && log.IPAddress == ipaddress2).ToListAsync();
            if (epcLogsFromIPAddress2.Count == 0 || epcLogsFromIPAddress2 == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs from IPAddress: {ipaddress2}");
            }

            AngleInfo result = AngleInfo.calculateAngle(epcLogsFromIPAddress1, epcLogsFromIPAddress2, dist_readers, real_x, real_y);

            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<List<Log>>> AddLog(Log log)
        {
            Tag tag = await _context.Tags.FirstAsync(tag => tag.EPC == log.Tag.EPC);
            if(tag == null)
            {
                return NotFound("Can't insert log from non registered tag");
            }

            _context.Logs.Add(log);
            await _context.SaveChangesAsync();

            List<Log> logs = await _context.Logs.ToListAsync();
            return Ok(logs);
        }


        //Delete endpoint to delete records from log table from tag with especific epc
        [HttpDelete("{epc}")]
        public async Task<ActionResult<List<Log>>> DeleteLogsWithEPC(string epc)
        {
            List<Log> epcLogs = await _context.Logs.Where(log => log.Tag.EPC == epc).ToListAsync();
            if (epcLogs.Count == 0 || epcLogs == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs");
            }

            foreach(Log log in epcLogs)
            {
                _context.Logs.Remove(log);
            }
            await _context.SaveChangesAsync();

            return Ok(await _context.Logs.ToListAsync());
        }


    }
}
