using System;
namespace _3DTrackingProducts.Api.Core
{
    public interface IUnitOfWork
    {
        int Complete();
    }
}

