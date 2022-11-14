using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface ILogRepository
    {
        public Task<List<Log>> GetAllLogs();

        public Task<List<Log>> GetLogsFromTagWithEPC(string epc);

        public Task<List<Log>> GetLogsFromTagWithEPCInIPAddress(string epc, string ipaddress);

        public Task<bool> AddLog(Log newLog);

        public Task<bool> DeleteLogsFromTagWithEPC(string epc);
    }
}
