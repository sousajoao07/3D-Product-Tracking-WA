using System;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Models.Auth;

namespace _3DTrackingProducts.Api.Core.Repositories
{
	public interface IControlTagRepository : IRepository<ControlTag>
	{
        Task<ControlTag> UpdateControlTagAsync(Guid id, ControlTag controlTag);
    }
}

