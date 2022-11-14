using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Services
{
    public interface ILogService
    {
        public Task<List<Log>> GetAllLogs();

        public Task<List<Log>> GetLogsFromTagWithEPC(string epc);

        public Task<List<Log>> GetLogsFromTagWithEPCInIPAddress(string epc, string ipaddress);

        public Task<bool> AddLog(Log newLog);

        public Task<bool> DeleteLogsFromTagWithEPC(string epc);
    }
    public class LogService : ILogService
    {
        private ApplicationDbContext _context;
        public LogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Log>> GetAllLogs()
        {
            List<Log> logs = await _context.Logs.ToListAsync();
            if (logs == null)
            {
                return new List<Log>();
            }

            return logs;
        }

        public async Task<List<Log>> GetLogsFromTagWithEPC(string epc)
        {
            List<Log> logs = await _context.Logs.Where(t => t.Tag.EPC == epc).ToListAsync();
            if(logs == null)
            {
                return new List<Log>();
            }
            return logs;
        }

        public async Task<List<Log>> GetLogsFromTagWithEPCInIPAddress(string epc, string ipaddress)
        {
            List<Log> logs = await _context.Logs.Where(t => t.Tag.EPC == epc && t.IPAddress == ipaddress).ToListAsync();
            if (logs == null)
            {
                return new List<Log>();
            }
            return logs;
        }

        public async Task<bool> AddLog(Log newLog)
        {
            _context.Logs.Add(newLog);

            return await Save();
        }

        public async Task<bool> DeleteLogsFromTagWithEPC(string epc)
        {
            List<Log> logs = await GetLogsFromTagWithEPC(epc);

            foreach(Log log in logs)
            {
                _context.Logs.Remove(log);
            }

            return await Save();
        }

        public async Task<bool> Save()
        {
            return await _context.SaveChangesAsync() > 0 ? true : false;
        }
    }
}
