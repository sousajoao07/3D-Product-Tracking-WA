using System;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class RackRepository : Repository<Rack>, IRackRepository
    {
        public RackRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<List<Rack>> GetAllWithRoomAsync()
        {
            return await _context.Racks.Include(r => r.Room).ToListAsync();
        }

        public async Task<Rack?> GetByIdWithRoomAsync(int id)
        {
            return await _context.Racks.Include(r => r.Room).SingleOrDefaultAsync(r => r.Id == id);
        }
    }
}
