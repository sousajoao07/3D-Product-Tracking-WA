using System;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Models.Auth;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class ControlTagRepository : Repository<ControlTag>, IControlTagRepository
    {
        public ControlTagRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<ControlTag> UpdateControlTagAsync(Guid id, ControlTag controlTag)
        {
            ControlTag? controlTagInDB = await SingleOrDefault(ct => ct.Id == id);
            if (controlTagInDB == null)
            {
                return null;
            }
            controlTagInDB.X_Tag = controlTag.X_Tag;
            controlTagInDB.Y_Tag = controlTag.Y_Tag;
            controlTagInDB.Description = controlTag.Description;
            await Save();

            return controlTagInDB;
        }
    }
}

