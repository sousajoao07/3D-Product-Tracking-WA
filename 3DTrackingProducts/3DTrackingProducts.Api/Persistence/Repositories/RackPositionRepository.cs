using System;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class RackPositionRepository : Repository<RackPosition>, IRackPositionRepository
    {
        public RackPositionRepository(ApplicationDbContext context) : base(context)
        {
        }

        /// <summary>
        /// Resolves the rack position a control tag marks. This is the first step of registering a
        /// product: the operator aims at the tag on the floor and the system answers which slot of
        /// which rack they are standing at.
        /// </summary>
        public async Task<RackPosition?> GetByControlTagEpcAsync(string epc)
        {
            return await _context.RackPositions
                .Include(rp => rp.Rack)
                    .ThenInclude(r => r!.Room)
                .Include(rp => rp.RackPositionsTags)
                .SingleOrDefaultAsync(rp => rp.EPC == epc);
        }

        public async Task<List<RackPosition>> GetByRackIdAsync(int rackId)
        {
            return await _context.RackPositions
                .Include(rp => rp.Rack)
                    .ThenInclude(r => r!.Room)
                .Include(rp => rp.RackPositionsTags)
                .Where(rp => rp.RackId == rackId)
                .ToListAsync();
        }
    }
}
