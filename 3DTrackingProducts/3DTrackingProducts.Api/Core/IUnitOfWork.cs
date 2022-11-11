using System;
using _3DTrackingProducts.Api.Core.Repositories;

namespace _3DTrackingProducts.Api.Core
{
    public interface IUnitOfWork : IDisposable
    {
        IUsersRepository Users { get; }
        int Complete();
    }
}

