using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using System;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    
    public class LogRepository : Repository<Log>,ILogRepository
    {
        public LogRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<List<Log>> GetAllLogs()
        {
            return await _context.Logs.OrderByDescending(l => l.Timestamp).ToListAsync();
        }

        public async Task<Log> GetLastLog()
        {
            List<Log> logs = (List<Log>)await GetAll();
            if (logs == null)
            {
                return new Log();
            }

            var lastLog = logs.OrderByDescending(l => l.Timestamp).First();

            return lastLog;
        }


        public async Task<Log?> GetLogWithId(Guid id)
        {
            return await SingleOrDefault(l => l.Id == id);
        }

        public async Task<List<Log>> GetLogsFromTagWithEPC(string epc)
        {
            List<Log> logs = (List<Log>) await Find(l => l.TagEPC == epc);
            if (logs == null)
            {
                return new List<Log>();
            }
            return logs;
        }

        public async Task<List<Log>> GetLogsFromIPAddressWithTagEPC(string ipaddress, string epc)
        {

            List<Log> logs = (List<Log>)await Find(t => t.IPAddress == ipaddress && t.TagEPC == epc);
            if (logs == null)
            {
                return new List<Log>();
            }
            return logs;
        }

        public async Task<bool> AddLog(Log newLog)
        {
            _ = Add(newLog);
            return await Save();
        }

        public async Task<bool> DeleteLog(Guid id)
        {
            Log? log = await GetLogWithId(id);
            if(log == null)
            {
                return false;
            }

            await Remove(log);
            return await Save();
        }

        /// <summary>
        /// Deletes every log belonging to a tag. Returns whether the deletion succeeded, not whether
        /// anything was found: a tag with no logs is nothing to do, so it reports success. Callers
        /// such as TagController.DeleteTag chain this before deleting the tag itself and would
        /// otherwise fail with a 500 for any tag that had never been read.
        /// </summary>
        public async Task<bool> DeleteLogsFromTagWithEPC(string epc)
        {
            List<Log> logs = await GetLogsFromTagWithEPC(epc);

            if(logs?.Count() == 0)
            {
                return true;
            }
            foreach (Log log in logs)
            {
                await Remove(log);
            }

            return await Save();
        }

        public async Task<List<string>> GetIPAddressThatRegisteredTagWithEPC(string epc)
        {
            List<string> ipAdresses = await _context.Logs.Where(l => l.TagEPC == epc).Select(l => l.IPAddress).Distinct().ToListAsync();
            if(ipAdresses == null)
            {
                return new List<string>();
            }

            return ipAdresses;
        }

        public async Task<List<Log>> GetLogsFromIPAddressWithTagEPCInLastXMinutes(string ipaddress, string epc, int x)
        {
            DateTime timeStampMinusXMinutes = DateTime.Now.AddMinutes(-x);
            List<Log> logs = (List<Log>) await Find(t => t.IPAddress == ipaddress && t.TagEPC == epc && t.Timestamp >= timeStampMinusXMinutes);
            if (logs == null)
            {
                return new List<Log>();
            }
            return logs;
        }

        public async Task<List<Log>> GetLogsSince(DateTime since, string? ipAddress = null)
        {
            var query = _context.Logs.Where(l => l.Timestamp >= since);

            if (!string.IsNullOrEmpty(ipAddress))
            {
                query = query.Where(l => l.IPAddress == ipAddress);
            }

            return await query.OrderByDescending(l => l.Timestamp).ToListAsync();
        }

        /// <summary>
        /// Returns the last <paramref name="windowSeconds"/> of reading activity.
        ///
        /// The window is anchored to the newest log rather than to the wall clock, because the logs
        /// are posted by a reader service on another machine: if it buffers or the network stalls, a
        /// window measured from "now" can come back empty moments after a perfectly good burst of
        /// reads landed. Anchoring to the newest log is identical when there is no lag and correct
        /// when there is.
        ///
        /// <paramref name="maxAgeSeconds"/> stops that from serving stale data: if nothing has been
        /// read for longer than that, the reader is idle or down and the result is empty rather than
        /// readings from a previous aiming position.
        ///
        /// <paramref name="since"/> overrides the <paramref name="windowSeconds"/> start: the product
        /// step of a scan passes the timestamp of the last control-tag read so the window begins when
        /// the operator stopped aiming at the floor, not a fixed number of seconds back — otherwise a
        /// quick scan still holds reads taken while the antenna pointed down. It is still bounded by
        /// <paramref name="maxAgeSeconds"/>, so a stale <paramref name="since"/> cannot resurrect old
        /// readings.
        /// </summary>
        public async Task<List<Log>> GetReadingWindow(int windowSeconds, int maxAgeSeconds, string? ipAddress = null, DateTime? since = null)
        {
            var recent = await GetLogsSince(DateTime.Now.AddSeconds(-maxAgeSeconds), ipAddress);

            if (recent.Count == 0)
            {
                return recent;
            }

            var anchor = recent.Max(l => l.Timestamp);
            var windowStart = since ?? anchor.AddSeconds(-windowSeconds);

            return recent.Where(l => l.Timestamp >= windowStart).ToList();
        }

        public async Task<Log?> GetLastLogFromTagWithEPC(string epc)
        {
            return await LastOrDefault(l => l.TagEPC == epc, l=> l.Timestamp);
        }

        public async Task<Log> GetLogByTimestamp(DateTime timestamp)
        {
            List<Log> logs = (List<Log>)await GetAll();
            Log closestLog = null;
            TimeSpan closestDifference = TimeSpan.MaxValue;

            //1 - I've introduced closestLog and closestDifference variables to keep track of the closest log found.
            //2 - I'm comparing the absolute value of the time difference to ensure we consider logs both before and after the given timestamp.
            //3 - The condition absoluteDifference <= TimeSpan.FromMinutes(1) checks whether the log falls within a minute of the given timestamp.
            //4 - The nested if statement checks if the current log has a smaller time difference than the previously found closest log. If it does, we update the closestLog and closestDifference.
            foreach (Log l in logs)
            {
                TimeSpan timeDifference = l.Timestamp - timestamp;
                TimeSpan absoluteDifference = timeDifference.Duration();

                if (absoluteDifference <= TimeSpan.FromMinutes(1))
                {
                    if (absoluteDifference < closestDifference)
                    {
                        closestDifference = absoluteDifference;
                        closestLog = l;
                    }
                }
            }

            return closestLog;
        }
    }
}
