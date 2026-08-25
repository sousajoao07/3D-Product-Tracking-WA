using System;
using System.Linq.Expressions;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class RoomTagRepository(ApplicationDbContext context) : Repository<RoomTag>(context), IRoomTagRepository
    {
        public async Task<RoomTag> GetByTagEPC(string tagEPC)
        {
            return await SingleOrDefault(rt => rt.TagID == tagEPC);
        }
    }
}

