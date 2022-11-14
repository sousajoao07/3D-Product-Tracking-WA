using System;
using _3DTrackingProducts.Api.Models.Identity;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IUsersRepository : IRepository<User>
    {
        Task<List<User>> GetAll(); 
    }
}

