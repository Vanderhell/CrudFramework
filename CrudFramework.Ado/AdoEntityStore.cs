using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;
using CrudFramework.Core.Results;
using CrudFramework.Core.Services;
using CrudFramework.Ado.Sql;

namespace CrudFramework.Ado
{
    public class AdoEntityStore<T> : IEntityStore<T> where T : new()
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly EntityMeta _meta;
        private readonly SqlBuilder _sqlBuilder;

        public AdoEntityStore(IDbConnectionFactory connectionFactory, EntityMeta meta, ISqlDialect dialect)
        {
            _connectionFactory = connectionFactory;
            _meta = meta;
            _sqlBuilder = new SqlBuilder(dialect, meta);
        }

        public async Task<T> GetById(object id)
        {
            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());
                var sql = _sqlBuilder.BuildSelect(null, out var paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    if (paramNames.Count > 0)
                    {
                        var param = cmd.CreateParameter();
                        param.ParameterName = paramNames[0];
                        param.Value = id;
                        cmd.Parameters.Add(param);
                    }

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapFromReader(reader);
                        }
                    }
                }
            }
            return default(T);
        }

        public async Task<IReadOnlyList<T>> List(QuerySpec spec = null)
        {
            var result = new List<T>();
            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());
                var sql = _sqlBuilder.BuildSelect(spec, out var paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyParameters(cmd, paramNames);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(MapFromReader(reader));
                        }
                    }
                }
            }
            return result.AsReadOnly();
        }

        public async Task<SaveResult<T>> Save(T entity)
        {
            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());

                var isNew = IsNewEntity(entity);
                var sql = isNew ? _sqlBuilder.BuildInsert(out var paramNames) : _sqlBuilder.BuildUpdate(out paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyEntityParameters(cmd, entity, paramNames);

                    await Task.Run(() => cmd.ExecuteNonQuery());

                    return new SaveResult<T>
                    {
                        Ok = true,
                        Entity = entity,
                        WasCreated = isNew,
                        Errors = new List<ValidationIssue>()
                    };
                }
            }
        }

        public async Task<CrudResult> Delete(object id)
        {
            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());
                var sql = _sqlBuilder.BuildDelete();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    var param = cmd.CreateParameter();
                    param.ParameterName = "@id";
                    param.Value = id;
                    cmd.Parameters.Add(param);

                    await Task.Run(() => cmd.ExecuteNonQuery());

                    return new CrudResult { Ok = true };
                }
            }
        }

        public async Task<long> Count(QuerySpec spec = null)
        {
            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());
                var sql = _sqlBuilder.BuildCount(spec, out var paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyParameters(cmd, paramNames);

                    var result = await Task.Run(() => cmd.ExecuteScalar());
                    return (long)result;
                }
            }
        }

        public async Task<TAgg> Min<TAgg>(Expression<Func<T, TAgg>> column, QuerySpec spec = null)
        {
            return await AggregateFunction(column, "MIN", spec);
        }

        public async Task<TAgg> Max<TAgg>(Expression<Func<T, TAgg>> column, QuerySpec spec = null)
        {
            return await AggregateFunction(column, "MAX", spec);
        }

        public async Task<decimal> Sum(Expression<Func<T, decimal>> column, QuerySpec spec = null)
        {
            return await AggregateFunction(column, "SUM", spec);
        }

        public async Task<decimal> Avg(Expression<Func<T, decimal>> column, QuerySpec spec = null)
        {
            return await AggregateFunction(column, "AVG", spec);
        }

        public async Task<(bool success, CrudResult error)> TrySaveAsync(T entity)
        {
            try
            {
                var result = await Save(entity);
                if (!result.Ok)
                {
                    return (false, result);
                }
                return (true, new CrudResult { Ok = true });
            }
            catch (Exception ex)
            {
                return (false, new CrudResult { Ok = false, Exception = ex });
            }
        }

        public async Task<(bool success, CrudResult error)> TryDeleteAsync(object id)
        {
            try
            {
                var error = await Delete(id);
                return (error.Ok, error);
            }
            catch (Exception ex)
            {
                return (false, new CrudResult { Ok = false, Exception = ex });
            }
        }

        private async Task<TAgg> AggregateFunction<TAgg>(Expression<Func<T, TAgg>> column, string aggregation, QuerySpec spec)
        {
            var attrMeta = GetAttrMetaFromExpression(column);

            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());
                var sql = _sqlBuilder.BuildMinMax(attrMeta, aggregation, spec, out var paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyParameters(cmd, paramNames);

                    var result = await Task.Run(() => cmd.ExecuteScalar());
                    return (TAgg)Convert.ChangeType(result, typeof(TAgg));
                }
            }
        }

        private T MapFromReader(IDataReader reader)
        {
            var entity = new T();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var columnName = reader.GetName(i);
                var attr = _meta.Attrs.FirstOrDefault(a => a.Column == columnName);
                if (attr != null && reader[i] != DBNull.Value)
                {
                    attr.Property.SetValue(entity, reader[i]);
                }
            }
            return entity;
        }

        private void ApplyParameters(IDbCommand cmd, List<string> paramNames)
        {
            foreach (var paramName in paramNames)
            {
                var param = cmd.CreateParameter();
                param.ParameterName = paramName;
                cmd.Parameters.Add(param);
            }
        }

        private void ApplyEntityParameters(IDbCommand cmd, T entity, List<string> paramNames)
        {
            foreach (var paramName in paramNames)
            {
                var attr = _meta.Attrs.FirstOrDefault(a => "@" + a.Column == paramName);
                if (attr != null)
                {
                    var param = cmd.CreateParameter();
                    param.ParameterName = paramName;
                    param.Value = attr.Property.GetValue(entity) ?? DBNull.Value;
                    cmd.Parameters.Add(param);
                }
            }
        }

        private bool IsNewEntity(T entity)
        {
            var keyValue = _meta.Key.Property.GetValue(entity);
            return keyValue == null || keyValue.Equals(GetDefaultValue(_meta.Key.ClrType));
        }

        private AttrMeta GetAttrMetaFromExpression<TAgg>(Expression<Func<T, TAgg>> expression)
        {
            var memberExpr = expression.Body;
            if (memberExpr is UnaryExpression unary)
            {
                memberExpr = unary.Operand;
            }

            if (memberExpr is System.Linq.Expressions.MemberExpression member)
            {
                var propInfo = member.Member as System.Reflection.PropertyInfo;
                return _meta.Attrs.FirstOrDefault(a => a.Property.Name == propInfo.Name);
            }
            return null;
        }

        private object GetDefaultValue(Type t)
        {
            return t.IsValueType ? Activator.CreateInstance(t) : null;
        }
    }
}
