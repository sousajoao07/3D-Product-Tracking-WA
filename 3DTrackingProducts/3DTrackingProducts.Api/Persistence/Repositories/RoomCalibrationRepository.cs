using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class RoomCalibrationRepository : Repository<RoomCalibration>, IRoomCalibrationRepository
    {
        public RoomCalibrationRepository(ApplicationDbContext context) : base(context) { }

        public async Task<RoomCalibration?> GetActiveForRoom(Guid roomId)
        {
            return await _context.RoomCalibrations
                .Include(c => c.Points)
                .SingleOrDefaultAsync(c => c.RoomId == roomId && c.DeactivatedAt == null);
        }

        public async Task<List<RoomCalibration>> GetHistory(Guid roomId)
        {
            return await _context.RoomCalibrations
                .Include(c => c.Points)
                .Where(c => c.RoomId == roomId)
                .OrderByDescending(c => c.AppliedAt)
                .ToListAsync();
        }

        public async Task<RoomCalibration?> GetInRoom(Guid roomId, int id)
        {
            return await _context.RoomCalibrations
                .Include(c => c.Points)
                .SingleOrDefaultAsync(c => c.RoomId == roomId && c.Id == id);
        }
    }
}
