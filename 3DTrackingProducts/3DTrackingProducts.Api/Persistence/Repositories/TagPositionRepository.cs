using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class TagPositionRepository : Repository<TagPosition>, ITagPositionRepository
    {
        public TagPositionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<List<TagPosition>> GetAllTagPositions()
        {
            List<TagPosition> tagPositions = (List<TagPosition>) await GetAll();
            if(tagPositions == null)
            {
                return new List<TagPosition>();
            }

            return tagPositions;
        }

        public async Task<List<TagPosition>> GetTagPositionsFromTagWithEPC(string epc)
        {
            List<TagPosition> tagPositions = (List<TagPosition>) await Find(tp => tp.TagEPC == epc);
            if (tagPositions == null)
            {
                return new List<TagPosition>();
            }

            return tagPositions;
        }

        public async Task<bool> AddTagPosition(TagPosition newTagPosition)
        {
            await Add(newTagPosition);
            return await Save();
        }

        /// <summary>
        /// Deletes every recorded position of a tag. Returns whether the deletion succeeded, not
        /// whether anything was found: a tag that was never positioned is nothing to do, so it
        /// reports success. See <see cref="LogRepository.DeleteLogsFromTagWithEPC"/> for the same
        /// contract and the reason behind it.
        /// </summary>
        public async Task<bool> DeleteTagPositionsFromTagWithEPC(string epc)
        {
            List<TagPosition> tagPositions = await GetTagPositionsFromTagWithEPC(epc);

            if(tagPositions?.Count() == 0)
            {
                return true;
            }

            foreach(TagPosition tagPosition in tagPositions)
            {
                await Remove(tagPosition);

            }

            return await Save();
        }

        public async Task<TagPosition?> GetLastTagPositionsFromTagWithEPC(string epc)
        {
            return await LastOrDefault(tp => tp.TagEPC == epc,tp => tp.Timestamp);

        }
    }
}
