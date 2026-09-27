using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    
    public class TagRepository : Repository<Tag>, ITagRepository
    {
        public TagRepository(ApplicationDbContext context) : base(context) { }

        public async Task<List<Tag>> GetAllTags()
        {
            List<Tag> tags = (List<Tag>) await Find(t => !t.Deleted);
            if (tags == null)
            {
                return new List<Tag>();
            }

            return tags;

        }

        public async Task<Tag?> GetTagWithEPC(string epc)
        {
            // Unfiltered by Deleted on purpose: historical Logs/RackPositionTags still resolve their
            // tag, and AddTag needs to find a soft-deleted row to revive instead of conflicting on it.
            return await SingleOrDefault(t => t.EPC == epc);
        }

        public async Task<bool> AddTag(Tag newTag)
        {
            await Add(newTag);
            return await Save();
        }

        /// <summary>
        /// Soft delete: flips <see cref="Tag.Deleted"/> rather than removing the row, so it stops
        /// showing up as an active tag without touching any Log/RackPositionTag history that
        /// references its EPC. See the field comment on Tag.Deleted for why.
        /// </summary>
        public async Task<bool> DeleteTag(string epc)
        {
            Tag? tag = await GetTagWithEPC(epc);

            if(tag == null)
            {
                return false;
            }

            tag.Deleted = true;
            return await Save();
        }

    }
}
