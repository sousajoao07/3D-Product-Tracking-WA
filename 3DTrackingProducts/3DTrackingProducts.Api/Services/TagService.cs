using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Services
{
    public interface ITagService
    {
        public Task<List<Tag>> GetAllTags();

        public Task<Tag?> GetTagWithEPC(string epc);

        public Task<bool> AddTag(string epc);

        public Task<bool> DeleteTag(string epc);
    }
    public class TagService : ITagService
    {
        private ApplicationDbContext _context;
        public TagService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Tag>> GetAllTags()
        {
            List<Tag> tags = await _context.Tags.ToListAsync();
            if (tags == null)
            {
                return new List<Tag>();
            }

            return tags;

        }

        public async Task<Tag?> GetTagWithEPC(string epc)
        {
            return await _context.Tags.FirstOrDefaultAsync(t => t.EPC == epc);
        }

        public async Task<bool> AddTag(string epc)
        {
            await _context.Tags.AddAsync(new Tag { EPC = epc });
            
            return await Save() ;
        }

        public async Task<bool> DeleteTag(string epc)
        {
            try {
                Tag? tag = await GetTagWithEPC(epc);
                _context.Tags.Remove(tag);
                return await Save();
            }
            catch(ArgumentNullException e)
            {
                return false;
            }  
        }

        public async Task<bool> Save()
        {
            return await _context.SaveChangesAsync() > 0 ? true : false;
        }
    }
}
