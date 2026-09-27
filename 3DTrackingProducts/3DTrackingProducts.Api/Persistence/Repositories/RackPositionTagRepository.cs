using System;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class RackPositionTagRepository : Repository<RackPositionTag>, IRackPositionTagRepository
    {
        public RackPositionTagRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<RackPositionTag?> GetLatestByTagEpcAsync(string tagEpc)
        {
            return await _context.RackPositionsTags
                .Include(rpt => rpt.RackPosition)
                    .ThenInclude(rp => rp!.Rack)
                        .ThenInclude(r => r!.Room)
                .Where(rpt => rpt.TagEpc == tagEpc)
                .OrderByDescending(rpt => rpt.Created)
                .FirstOrDefaultAsync();
        }

        public async Task<int> CountDistinctTagsAsync() =>
            await _context.RackPositionsTags
                .Select(rpt => rpt.TagEpc)
                .Distinct()
                .CountAsync();

        public async Task<List<RackPositionTag>> GetHistoryByTagEpcAsync(string tagEpc)
        {
            return await _context.RackPositionsTags
                .Include(rpt => rpt.RackPosition)
                    .ThenInclude(rp => rp!.Rack)
                        .ThenInclude(r => r!.Room)
                .Where(rpt => rpt.TagEpc == tagEpc)
                .OrderByDescending(rpt => rpt.Created)
                .ToListAsync();
        }
    }
}
