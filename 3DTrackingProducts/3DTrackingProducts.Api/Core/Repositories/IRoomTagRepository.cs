using System;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Core.Repositories
{
	public interface IRoomTagRepository : IRepository<RoomTag>
	{
		Task<RoomTag> GetByTagEPC(string tagEPC);
	}
}

