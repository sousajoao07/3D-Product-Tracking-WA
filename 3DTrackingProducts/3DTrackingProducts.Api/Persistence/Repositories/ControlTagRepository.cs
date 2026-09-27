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

        public async Task<List<ControlTag>> GetControlTagsByRoomAsync(Guid roomId)
        {
            List<ControlTag> controlTagsByRoom = (List<ControlTag>) await Find(ct=>ct.RoomId == roomId);

            return controlTagsByRoom;
        }

        /// <summary>
        /// Updates the editable fields of a control tag. The EPC is not one of them: it is the
        /// primary key and what a RackPosition binds to, so rewriting it would orphan the slot the
        /// tag marks. Both the description and the room are written - the room used to be silently
        /// dropped here, which made "edit" look broken from the web app.
        /// </summary>
        public async Task<ControlTag?> UpdateControlTagAsync(string epc, string description, Guid roomId)
        {
            ControlTag? controlTagInDB = await SingleOrDefault(ct => ct.EPC == epc);
            if (controlTagInDB == null)
            {
                return null;
            }
            controlTagInDB.Description = description;
            controlTagInDB.RoomId = roomId;
            await Save();

            return controlTagInDB;
        }
    }
}

