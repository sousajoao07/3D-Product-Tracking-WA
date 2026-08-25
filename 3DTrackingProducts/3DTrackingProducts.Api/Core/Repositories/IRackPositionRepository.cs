using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IRackPositionRepository : IRepository<RackPosition>
    {
        Task<List<RackPosition>> GetByRackIdAsync(int rackId);

        Task<RackPosition?> GetByControlTagEpcAsync(string epc);
    }
}
