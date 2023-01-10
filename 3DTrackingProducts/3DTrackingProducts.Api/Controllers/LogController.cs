using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence.Repositories;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class LogController : ControllerBase
    {
        private readonly ILogger<LogController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public LogController(ILogger<LogController> logger, IUnitOfWork unitOfWork, IMapper mapper)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }


        //Get endpoint to return all records in logs table
        [HttpGet("logs/all")]
        public async Task<IActionResult> GetAllLogs()
        {
            List<Log> logs = await _unitOfWork.Logs.GetAllLogs();
            return Ok(logs);
        }

        //Get endpoint to return records from log table from tag with especific epc
        [HttpGet("logs/{id}")]
        public async Task<IActionResult> GetLogWithId (Guid id)
        {
            Log? log = await _unitOfWork.Logs.GetLogWithId(id);
            if(log == null)
            {
                return NotFound($"No log with {id} found");
            }
            return Ok(log);
        }

        //Get endpoint to return records from log table from tag with especific epc
        [HttpGet("tags/{epc}/logs")]
        public async Task<IActionResult> GetLogsWithEPC (string epc)
        {
            List<Log> epcLogs = await _unitOfWork.Logs.GetLogsFromTagWithEPC(epc);
            if(epcLogs.Count == 0 || epcLogs == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs");
            }
            return Ok(epcLogs);
        }

        [HttpGet("tags/{epc}/logs/ips")]
        public async Task<IActionResult> GetIPAddresses(string epc)
        {
            List<string> ipAddresses = await _unitOfWork.Logs.GetIPAddressThatRegisteredTagWithEPC(epc);
            return Ok(ipAddresses);
        }

        //Get endpoint to return records from log table from tag with especific epc and from especific ipadress (reader)
        [HttpGet("tags/{epc}/logs/ips/{ipaddress}")]
        public async Task<IActionResult> GetLogsWithEPCFromIPAdress(string epc, string ipaddress)
        {
            List<Log> ipAdressLogs = await _unitOfWork.Logs.GetLogsFromIPAddress(ipaddress);
            if (ipAdressLogs.Count == 0 || ipAdressLogs == null)
            {
                return NotFound($"No logs found from IPAddress: {ipaddress}");
            }

            List<Log> epcLogs = filterLogsByEPC(ipAdressLogs, epc);
            if (epcLogs.Count == 0)
            {
                return NotFound($"No logs with epc: {epc} from IPAddress: {ipaddress} found");
            }
            return Ok(epcLogs);
        }

        //Get endpoint to get angle from tag with especific epc between ipaddresses
        [HttpPost("logs/position")]
        public async Task<IActionResult> GetPositionFromTagWithEPC(CalculatePositionResource calculatePosition)
        {
            //Search when IPAddress1
            List<Log> logsFromIPAddress1 = await _unitOfWork.Logs.GetLogsFromIPAddress(calculatePosition.ipaddress1);
            if (logsFromIPAddress1.Count == 0 || logsFromIPAddress1 == null)
            {
                return NotFound($"No logs found from IPAddress: {calculatePosition.ipaddress1}");
            }

            List<Log> epcLogsFromIPAddress1 = filterLogsByEPC(logsFromIPAddress1, calculatePosition.epc);
            if (epcLogsFromIPAddress1.Count == 0 || epcLogsFromIPAddress1 == null)
            {
                return NotFound($"Tag with {calculatePosition.epc} doesn't have any logs from IPAddress: {calculatePosition.ipaddress1}");
            }

            //Search when IPAddress2
            List<Log> logsFromIPAddress2 = await _unitOfWork.Logs.GetLogsFromIPAddress(calculatePosition.ipaddress2);
            if (logsFromIPAddress2.Count == 0 || logsFromIPAddress2 == null)
            {
                return NotFound($"No logs found from IPAddress: {calculatePosition.ipaddress2}");
            }

            List<Log> epcLogsFromIPAddress2 = filterLogsByEPC(logsFromIPAddress2, calculatePosition.epc);
            if (epcLogsFromIPAddress2.Count == 0 || epcLogsFromIPAddress2 == null)
            {
                return NotFound($"Tag with {calculatePosition.epc} doesn't have any logs from IPAddress: {calculatePosition.ipaddress2}");
            }

            CalculatePosition result = CalculatePosition.calculate(epcLogsFromIPAddress1, epcLogsFromIPAddress2, calculatePosition.dist_readers, calculatePosition.real_x, calculatePosition.real_y);

            return Ok(result);
        }

        [HttpPost("logs")]
        public async Task<IActionResult> AddLog(LogResource logResource)
        {
            var log = _mapper.Map<LogResource, Log>(logResource);

            Tag? tag = await _unitOfWork.Tags.GetTagWithEPC(log.TagEPC);
            if(tag == null)
            {
                return NotFound("Can't insert log from non registered tag");
            }

            if(!await _unitOfWork.Logs.AddLog(log))
            {
                return StatusCode(500, $"There was an error that prevented the service from inserting log: {log}");
            }

            return CreatedAtAction(nameof(AddLog), new {id = log.Id}, log);
        }

        [HttpDelete("logs/{id}")]
        public async Task<IActionResult> DeleteLogWithId(Guid id)
        {
            Log? log = await _unitOfWork.Logs.GetLogWithId(id);
            if (log == null)
            {
                return NotFound($"No log with {id} found");
            }

            if (!await _unitOfWork.Logs.DeleteLog(id))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting log with id: {id}");
            }

            return NoContent();
        }

        //Delete endpoint to delete records from log table from tag with especific epc
        [HttpDelete("tags/{epc}/logs")]
        public async Task<IActionResult> DeleteLogsWithEPC(string epc)
        {
            List<Log> epcLogs = await _unitOfWork.Logs.GetLogsFromTagWithEPC(epc);
            if (epcLogs.Count == 0 || epcLogs == null)
            {
                return NotFound($"Tag with {epc} doesn't have any logs");
            }

            if (!await _unitOfWork.Logs.DeleteLogsFromTagWithEPC(epc))
            {
                return StatusCode(500, $"There was an error that prevented the service from deleting logs from tag with EPC: {epc}");
            }

            return NoContent();
        }

        private List<Log> filterLogsByEPC(List<Log> logsWithoutFilter, string epc)
        {
            List<Log> epcLogs = new List<Log>();
            foreach (Log log in logsWithoutFilter)
            {
                if (log.TagEPC == epc)
                {
                    epcLogs.Add(log);
                }
            }
            return epcLogs;
        }

    }
}
