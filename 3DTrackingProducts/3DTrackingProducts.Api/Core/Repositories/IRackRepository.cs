using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IRackRepository : IRepository<Rack>
    {
        Task<List<Rack>> GetAllWithRoomAsync();
        Task<Rack?> GetByIdWithRoomAsync(int id);
    }
}
