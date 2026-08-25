using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IRackPositionTagRepository : IRepository<RackPositionTag>
    {
        Task<RackPositionTag?> GetLatestByTagEpcAsync(string tagEpc);
    }
}
