using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api/logs")]
    public class LogController : Controller
    {
        private readonly ILogger<LogController> _logger;
        private readonly ILogService _logService;
        private readonly ITagService _tagService;
        public LogController(ILogger<LogController> logger, ILogService logService, ITagService tagService)
        {
            _logger = logger;
            _logService = logService;
            _tagService = tagService;
        }


        //Get endpoint to return all records in logs table
        [HttpGet("all")]
        public async Task<ActionResult<List<Log>>> GetAllLogs()
        {
            return Ok(await _logService.GetAllLogs());
        }


        //Get endpoint to return records from log table from tag with especific epc
        [HttpGet("{epc}")]
        public async Task<ActionResult<List<Log>>> GetLogsWithEPC (string epc)
        {
            List<Log> epcLogs = await _logService.GetLogsFromTagWithEPC(epc);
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
            List<Log> epcLogs = await _logService.GetLogsFromTagWithEPCInIPAddress(epc, ipaddress);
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
            List<Log> epcLogsFromIPAddress1 = await _logService.GetLogsFromTagWithEPCInIPAddress(epc, ipaddress1);
            if (epcLogsFromIPAddress1.Count == 0 || epcLogsFromIPAddress1 == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs from IPAddress: {ipaddress1}");
            }

            //Search when IPAddress2
            List<Log> epcLogsFromIPAddress2 = await _logService.GetLogsFromTagWithEPCInIPAddress(epc, ipaddress2);
            if (epcLogsFromIPAddress2.Count == 0 || epcLogsFromIPAddress2 == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs from IPAddress: {ipaddress2}");
            }

            AngleInfo result = AngleInfo.calculateAngle(epcLogsFromIPAddress1, epcLogsFromIPAddress2, dist_readers, real_x, real_y);

            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<Log>> AddLog(Log log)
        {
            Tag? tag = await _tagService.GetTagWithEPC(log.Tag.EPC);
            if(tag == null)
            {
                return NotFound("Can't insert log from non registered tag");
            }

            if(!await _logService.AddLog(log))
            {
                return StatusCode(500, $"There was an error that prevented the service from inserting log: {log}");
            }

            return CreatedAtAction(nameof(AddLog), new {id = log.Id}, log);
        }


        //Delete endpoint to delete records from log table from tag with especific epc
        [HttpDelete("{epc}")]
        public async Task<ActionResult<List<Log>>> DeleteLogsWithEPC(string epc)
        {
            List<Log> epcLogs = await _logService.GetLogsFromTagWithEPC(epc);
            if (epcLogs.Count == 0 || epcLogs == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs");
            }

            if (!await _logService.DeleteLogsFromTagWithEPC(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting logs from tag with EPC: {epc}");
            }

            return NoContent();
        }


    }
}
