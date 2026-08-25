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

namespace _3DTrackingProducts.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class LogController : ControllerBase
    {
        /// <summary>Upper bound on a single batch, so one runaway post cannot swamp the database.</summary>
        private const int MaxBatchSize = 1000;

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

        //Get endpoint to return all records in logs table
        [HttpGet("logs/last")]
        public async Task<IActionResult> GetLastLog()
        {
            Log log = await _unitOfWork.Logs.GetLastLog();
            return Ok(log);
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
            List<Log> logs = await _unitOfWork.Logs.GetLogsFromIPAddressWithTagEPC(ipaddress, epc);
            if (logs.Count == 0 || logs == null)
            {
                return NotFound($"No logs found from IPAddress: {ipaddress}");
            }

            return Ok(logs);
        }

        [HttpPost("logs")]
        public async Task<IActionResult> AddLog(LogResource logResource)
        {
            //var log = _mapper.Map<LogResource, Log>(logResource);
            Tag? tag = await _unitOfWork.Tags.GetTagWithEPC(logResource.TagEPC);
            ControlTag? controlTag = await _unitOfWork.ControlTag.SingleOrDefault(tag => tag.EPC == logResource.TagEPC);
            //create without mapper
            var log = new Log
            {
                Angle = logResource.Angle,
                IPAddress = logResource.IPAddress,
                TagEPC = tag != null ? tag.EPC : null,
                ControlTagEPC = controlTag != null ? controlTag.EPC : null,
                RSSI = logResource.RSSI
            };

            PairAntenna? pairAntenna = await _unitOfWork.PairAntennas.getPairAntennaByIPAddress(log.IPAddress);
            if(pairAntenna == null)
            {
                return NotFound($"Can't insert log from non registered antenna IP: {log.IPAddress}");
            }

            if (tag == null && controlTag == null)
            {
                // An antenna hears whatever passes in front of it, so reads of EPCs this system does
                // not track are normal rather than an error. Accepting and dropping them keeps the
                // reader service from logging a failure for every stray tag in the factory.
                return Accepted(new { ignored = true, reason = $"Tag {logResource.TagEPC} is not registered." });
            }

            if(!await _unitOfWork.Logs.AddLog(log))
            {
                return StatusCode(500, $"There was an error that prevented the service from inserting log: {log}");
            }

            return CreatedAtAction(nameof(AddLog), new {id = log.Id}, log);
        }

        /// <summary>
        /// Stores a batch of reads in one request. The reader service streams inventory from another
        /// machine, so posting one read at a time costs an HTTP round trip and several queries each;
        /// here the tags, control tags and antennas are resolved once for the whole batch.
        /// </summary>
        [HttpPost("logs/batch")]
        public async Task<IActionResult> AddLogs(IList<LogResource> logResources)
        {
            if (logResources == null || logResources.Count == 0)
            {
                return BadRequest("The batch must contain at least one reading.");
            }

            if (logResources.Count > MaxBatchSize)
            {
                return BadRequest($"A batch may contain at most {MaxBatchSize} readings, got {logResources.Count}.");
            }

            var epcs = logResources.Select(l => l.TagEPC).Where(e => !string.IsNullOrEmpty(e)).Distinct().ToList();
            var ipAddresses = logResources.Select(l => l.IPAddress).Where(ip => !string.IsNullOrEmpty(ip)).Distinct().ToList();

            var knownTags = (await _unitOfWork.Tags.Find(t => epcs.Contains(t.EPC))).Select(t => t.EPC).ToHashSet();
            var knownControlTags = (await _unitOfWork.ControlTag.Find(ct => epcs.Contains(ct.EPC))).Select(ct => ct.EPC).ToHashSet();
            var knownAntennaIps = (await _unitOfWork.PairAntennas.Find(pa => ipAddresses.Contains(pa.antenna01IP) || ipAddresses.Contains(pa.antenna02IP)))
                .SelectMany(pa => new[] { pa.antenna01IP, pa.antenna02IP })
                .ToHashSet();

            var result = new LogBatchResultDto { Received = logResources.Count };
            var unknownIps = new HashSet<string>();
            var toInsert = new List<Log>();

            foreach (var logResource in logResources)
            {
                if (string.IsNullOrEmpty(logResource.IPAddress) || !knownAntennaIps.Contains(logResource.IPAddress))
                {
                    result.RejectedUnknownAntenna++;
                    if (!string.IsNullOrEmpty(logResource.IPAddress))
                        unknownIps.Add(logResource.IPAddress);
                    continue;
                }

                var isTag = logResource.TagEPC != null && knownTags.Contains(logResource.TagEPC);
                var isControlTag = logResource.TagEPC != null && knownControlTags.Contains(logResource.TagEPC);

                if (!isTag && !isControlTag)
                {
                    result.IgnoredUnknownTag++;
                    continue;
                }

                toInsert.Add(new Log
                {
                    Angle = logResource.Angle,
                    IPAddress = logResource.IPAddress,
                    TagEPC = isTag ? logResource.TagEPC : null,
                    ControlTagEPC = isControlTag ? logResource.TagEPC : null,
                    RSSI = logResource.RSSI
                });
            }

            result.UnknownAntennaIps = unknownIps.ToList();

            if (toInsert.Count > 0)
            {
                await _unitOfWork.Logs.AddRange(toInsert);

                if (!await _unitOfWork.Logs.Save())
                {
                    return StatusCode(500, "There was an error that prevented the service from inserting the batch.");
                }

                result.Accepted = toInsert.Count;
            }

            return Ok(result);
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

    }
}
