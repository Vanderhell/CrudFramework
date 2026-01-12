using System;
using System.Collections.Generic;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Services;

namespace CrudFramework.Core
{
    public class CrudFramework : ICrudService
    {
        private readonly Dictionary<Type, IEntityStore<object>> _stores = new Dictionary<Type, IEntityStore<object>>();
        private readonly Dictionary<Type, EntityMeta> _metadatas = new Dictionary<Type, EntityMeta>();

        public void RegisterStore<T>(IEntityStore<T> store, EntityMeta meta) where T : new()
        {
            _stores[typeof(T)] = (IEntityStore<object>)store;
            _metadatas[typeof(T)] = meta;
        }

        public async System.Threading.Tasks.Task<T> GetById<T>(object id) where T : new()
        {
            var store = GetStore<T>();
            return await store.GetById(id);
        }

        public async System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<T>> List<T>(Query.QuerySpec spec = null) where T : new()
        {
            var store = GetStore<T>();
            return await store.List(spec);
        }

        public async System.Threading.Tasks.Task<Results.SaveResult<T>> Save<T>(T entity) where T : new()
        {
            var store = GetStore<T>();
            return await store.Save(entity);
        }

        public async System.Threading.Tasks.Task<Results.CrudResult> Delete<T>(object id) where T : new()
        {
            var store = GetStore<T>();
            return await store.Delete(id);
        }

        public async System.Threading.Tasks.Task<long> Count<T>(Query.QuerySpec spec = null) where T : new()
        {
            var store = GetStore<T>();
            return await store.Count(spec);
        }

        public async System.Threading.Tasks.Task<TAgg> Min<T, TAgg>(System.Linq.Expressions.Expression<System.Func<T, TAgg>> column, Query.QuerySpec spec = null) where T : new()
        {
            var store = GetStore<T>();
            return await store.Min(column, spec);
        }

        public async System.Threading.Tasks.Task<TAgg> Max<T, TAgg>(System.Linq.Expressions.Expression<System.Func<T, TAgg>> column, Query.QuerySpec spec = null) where T : new()
        {
            var store = GetStore<T>();
            return await store.Max(column, spec);
        }

        public async System.Threading.Tasks.Task<decimal> Sum<T>(System.Linq.Expressions.Expression<System.Func<T, decimal>> column, Query.QuerySpec spec = null) where T : new()
        {
            var store = GetStore<T>();
            return await store.Sum(column, spec);
        }

        public async System.Threading.Tasks.Task<decimal> Avg<T>(System.Linq.Expressions.Expression<System.Func<T, decimal>> column, Query.QuerySpec spec = null) where T : new()
        {
            var store = GetStore<T>();
            return await store.Avg(column, spec);
        }

        public async System.Threading.Tasks.Task<Query.AggregateResult> ExecuteAggregate<T>(Query.AggregateRequest request) where T : new()
        {
            var store = GetStore<T>();
            return await store.ExecuteAggregate(request);
        }

        public async System.Threading.Tasks.Task<(bool success, Results.CrudResult error)> TrySaveAsync<T>(T entity) where T : new()
        {
            var store = GetStore<T>();
            return await store.TrySaveAsync(entity);
        }

        public async System.Threading.Tasks.Task<(bool success, Results.CrudResult error)> TryDeleteAsync<T>(object id) where T : new()
        {
            var store = GetStore<T>();
            return await store.TryDeleteAsync(id);
        }

        public async System.Threading.Tasks.Task<Query.CompositeResult<T>> GetWithIncludes<T>(object id, List<Query.IncludeRequest> includes) where T : new()
        {
            var store = GetStore<T>();
            return await store.GetWithIncludes(id, includes);
        }

        private IEntityStore<T> GetStore<T>() where T : new()
        {
            if (!_stores.TryGetValue(typeof(T), out var store))
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} is not registered");
            }
            return (IEntityStore<T>)store;
        }
    }
}
