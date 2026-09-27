using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IRackPositionTagRepository : IRepository<RackPositionTag>
    {
        Task<RackPositionTag?> GetLatestByTagEpcAsync(string tagEpc);

        /// <summary>Every registration ever made for this tag, newest first - the position over time.</summary>
        Task<List<RackPositionTag>> GetHistoryByTagEpcAsync(string tagEpc);

        /// <summary>
        /// How many distinct products have a position on record. Registrations are appended rather
        /// than replaced, so counting rows would count re-scans of the same box several times.
        /// </summary>
        Task<int> CountDistinctTagsAsync();
    }
}
