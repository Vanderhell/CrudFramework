using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using CrudFramework.Core.Query;
using CrudFramework.Core.Results;

namespace CrudFramework.Core.Services
{
    public interface IEntityStore<T>
    {
        Task<T> GetById(object id);
        Task<IReadOnlyList<T>> List(QuerySpec spec = null);
        Task<SaveResult<T>> Save(T entity);
        Task<CrudResult> Delete(object id);

        Task<long> Count(QuerySpec spec = null);
        Task<TAgg> Min<TAgg>(Expression<Func<T, TAgg>> column, QuerySpec spec = null);
        Task<TAgg> Max<TAgg>(Expression<Func<T, TAgg>> column, QuerySpec spec = null);
        Task<decimal> Sum(Expression<Func<T, decimal>> column, QuerySpec spec = null);
        Task<decimal> Avg(Expression<Func<T, decimal>> column, QuerySpec spec = null);
        Task<AggregateResult> ExecuteAggregate(AggregateRequest request);

        Task<(bool success, CrudResult error)> TrySaveAsync(T entity);
        Task<(bool success, CrudResult error)> TryDeleteAsync(object id);

        Task<Query.CompositeResult<T>> GetWithIncludes(object id, List<Query.IncludeRequest> includes);
    }
}
