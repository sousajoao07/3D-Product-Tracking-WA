using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Services
{
    public interface ILogService
    {
        public List<Log> GetAllLogs();

        public List<Log> GetLogsFromTagWithEPC(string epc);

        public Log AddLog(Log newLog);

        public void DeleteLogsFromTagWithEPC(string epc);
    }
    public class LogService : ILogService
    {
        private ApplicationDbContext _context;
        public LogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<Log> GetAllLogs()
        {
            return _context.Logs.ToList();
        }

        public List<Log> GetLogsFromTagWithEPC(string epc)
        {
            List<Log> logs = _context.Logs.Where(t => t.Tag.EPC == epc).ToList();
            if(logs == null)
            {
                return new List<Log>();
            }
            return logs;
        }

        public Log AddLog(Log newLog)
        {
            var log = _context.Logs.Add(newLog);
            _context.SaveChanges();

            return log.Entity;
        }

        public void DeleteLogsFromTagWithEPC(string epc)
        {
            List<Log> logs = GetLogsFromTagWithEPC(epc);

            foreach(Log log in logs)
            {
                _context.Logs.Remove(log);
            }

            _context.SaveChanges();
        }
    }
}
