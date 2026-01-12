using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using CrudFramework.Core.Query;
using CrudFramework.Core.Results;
using System.Collections.Generic;

namespace CrudFramework.Core.Services
{
    public interface ICrudService
    {
        Task<T> GetById<T>(object id) where T : new();
        Task<IReadOnlyList<T>> List<T>(QuerySpec spec = null) where T : new();
        Task<SaveResult<T>> Save<T>(T entity) where T : new();
        Task<CrudResult> Delete<T>(object id) where T : new();

        Task<long> Count<T>(QuerySpec spec = null) where T : new();
        Task<TAgg> Min<T, TAgg>(Expression<Func<T, TAgg>> column, QuerySpec spec = null) where T : new();
        Task<TAgg> Max<T, TAgg>(Expression<Func<T, TAgg>> column, QuerySpec spec = null) where T : new();
        Task<decimal> Sum<T>(Expression<Func<T, decimal>> column, QuerySpec spec = null) where T : new();
        Task<decimal> Avg<T>(Expression<Func<T, decimal>> column, QuerySpec spec = null) where T : new();
        Task<AggregateResult> ExecuteAggregate<T>(AggregateRequest request) where T : new();

        Task<(bool success, CrudResult error)> TrySaveAsync<T>(T entity) where T : new();
        Task<(bool success, CrudResult error)> TryDeleteAsync<T>(object id) where T : new();

        Task<Query.CompositeResult<T>> GetWithIncludes<T>(object id, List<Query.IncludeRequest> includes) where T : new();
    }
}
