using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface ILogRepository : IRepository<Log>
    {
        Task<List<Log>> GetAllLogs();

        Task<Log?> GetLogWithId(Guid id);

        Task<List<Log>> GetLogsFromTagWithEPC(string epc);

        Task<List<string>> GetIPAddressThatRegisteredTagWithEPC(string epc);

        Task<List<Log>> GetLogsFromIPAddressWithTagEPC(string ipaddress, string epc);

        Task<bool> AddLog(Log newLog);

        Task<bool> DeleteLog(Guid id);
        Task<bool> DeleteLogsFromTagWithEPC(string epc);
    }
}
