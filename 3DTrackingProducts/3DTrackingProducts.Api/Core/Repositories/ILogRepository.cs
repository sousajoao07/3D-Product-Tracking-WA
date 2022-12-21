using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface ILogRepository : IRepository<Log>
    {
        Task<List<Log>> GetAllLogs();

        Task<List<Log>> GetLogsFromTagWithEPC(string epc);

        Task<List<string>> GetIPAddressThatRegisteredTagWithEPC(string epc);

        Task<List<Log>> GetLogsFromTagWithEPCInIPAddress(string epc, string ipaddress);

        Task<bool> AddLog(Log newLog);

        Task<bool> DeleteLogsFromTagWithEPC(string epc);
    }
}
