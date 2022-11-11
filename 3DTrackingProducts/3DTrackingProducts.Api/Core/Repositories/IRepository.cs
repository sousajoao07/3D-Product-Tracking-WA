using System;
using System.Linq.Expressions;

namespace _3DTrackingProducts.Api.Core.Repositories
{
    public interface IRepository
    {
        void Add(TEntity entity);

        void AddRange(IEnumerable<TEntity> entities);

        int Count();

        IEnumerable<TEntity> Find(Expression<Func<TEntity, bool>> predicate);

        IEnumerable<TEntity> GetAll();

        void Remove(TEntity entity);

        void RemoveRange(IEnumerable<TEntity> entities);

        TEntity SingleOrDefault(Expression<Func<TEntity, bool>> predicate);
    }
}

