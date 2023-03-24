using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class Tag3DPositionRepository : Repository<Tag3DPosition>, ITag3DPositionRepository
    {
        public Tag3DPositionRepository(ApplicationDbContext context) : base(context)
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

        public async Task<bool> AddTagPosition(Tag3DPosition newTag3DPosition)
        {
            await Add(newTag3DPosition);
            return await Save();
        }

        public async Task<bool> DeleteTagPositionsFromTagWithEPC(string epc)
        {
            List<Tag3DPosition> tag3DPositions = await GetTagPositionsFromTagWithEPC(epc);
            tag3DPositions.ForEach(tag3DPosition =>
            {
                await Remove(tagPosition);

            });

            return await Save();
        }
        
    }
}
