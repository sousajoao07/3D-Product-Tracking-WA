using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IRoomCalibrationRepository : IRepository<RoomCalibration>
    {
        /// <summary>The room's active calibration with its points, or null when the room uses the built-in one.</summary>
        Task<RoomCalibration?> GetActiveForRoom(Guid roomId);

        /// <summary>Every calibration the room has had, newest first, with their points.</summary>
        Task<List<RoomCalibration>> GetHistory(Guid roomId);

        /// <summary>One calibration of the room, with its points.</summary>
        Task<RoomCalibration?> GetInRoom(Guid roomId, int id);
    }
}
