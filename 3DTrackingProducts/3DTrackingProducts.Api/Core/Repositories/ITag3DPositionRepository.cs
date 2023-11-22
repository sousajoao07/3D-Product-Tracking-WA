using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
	public interface ITag3DPositionRepository : IRepository<Tag3DPosition>
	{
        Task<IList<Tag3DPosition>> GetAllTag3DPositions();

        Task<IList<Tag3DPosition>> GetTag3DPositionsFromTagWithEPC(string epc);

        Task<bool> AddTag3DPosition(Tag3DPosition newTagPosition);

        Task<bool> DeleteTag3DPositionsFromTagWithEPC(string epc);

        Task<Tag3DPosition> GetLastTag3DPosition(string epc);

        Task<IEnumerable<Tag3DPosition>> GetTag3DPositions(string epc);
    }
}

