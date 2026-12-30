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
                var spec = new QuerySpec { Filters = new List<Filter> { new Filter(_meta.Key.Column, FilterOp.Eq, id) } };
                var sql = _sqlBuilder.BuildSelect(spec, out var paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyParameters(cmd, paramNames, spec);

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
                    ApplyParameters(cmd, paramNames, spec);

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
                var returnsKey = isNew && _meta.Key != null;
                List<string> paramNames;
                var sql = returnsKey ? _sqlBuilder.BuildInsertWithGeneratedKey(out paramNames)
                    : isNew ? _sqlBuilder.BuildInsert(out paramNames) : _sqlBuilder.BuildUpdate(out paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyEntityParameters(cmd, entity, paramNames);

                    if (returnsKey)
                    {
                        var generatedKey = await Task.Run(() => cmd.ExecuteScalar());
                        if (generatedKey != null && generatedKey != DBNull.Value)
                        {
                            var keyType = Nullable.GetUnderlyingType(_meta.Key.ClrType) ?? _meta.Key.ClrType;
                            _meta.Key.Property.SetValue(entity, Convert.ChangeType(generatedKey, keyType));
                        }
                    }
                    else
                    {
                        await Task.Run(() => cmd.ExecuteNonQuery());
                    }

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
                    ApplyParameters(cmd, paramNames, spec);

                    var result = await Task.Run(() => cmd.ExecuteScalar());
                    return Convert.ToInt64(result);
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

        public async Task<AggregateResult> ExecuteAggregate(AggregateRequest request)
        {
            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());
                var sql = _sqlBuilder.BuildAggregate(request, out var paramNames);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    ApplyFilterParameters(cmd, paramNames, request);

                    using (var reader = cmd.ExecuteReader())
                    {
                        // If no GROUP BY, return scalar result
                        if (request.GroupByFields == null || request.GroupByFields.Count == 0)
                        {
                            if (reader.Read())
                            {
                                var value = reader[0];
                                return new AggregateResult(value != DBNull.Value ? value : null);
                            }
                            return new AggregateResult((object)null);
                        }

                        // For GROUP BY, collect rows
                        var rows = new List<Dictionary<string, object>>();
                        while (reader.Read())
                        {
                            var row = new Dictionary<string, object>();
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                var columnName = reader.GetName(i);
                                var value = reader[i];
                                row[columnName] = value != DBNull.Value ? value : null;
                            }
                            rows.Add(row);
                        }
                        return new AggregateResult(rows);
                    }
                }
            }
        }

        public async Task<CompositeResult<T>> GetWithIncludes(object id, List<IncludeRequest> includes)
        {
            // Load parent
            var parent = await GetById(id);
            var result = new CompositeResult<T>(parent);

            if (parent == null || includes == null || includes.Count == 0)
                return result;

            using (var conn = _connectionFactory.CreateConnection())
            {
                await Task.Run(() => conn.Open());

                foreach (var include in includes)
                {
                    // Build a simple SELECT * FROM ChildTable WHERE ForeignKeyField = @parentId
                    var childTableName = include.ChildEntityType?.Name ?? include.RelationName;
                    var fkField = include.ChildForeignKeyField;

                    var quotedTable = _sqlBuilder.Dialect.QuoteIdentifier(childTableName);
                    var quotedFkField = _sqlBuilder.Dialect.QuoteIdentifier(fkField);
                    var sql = $"SELECT * FROM {quotedTable} WHERE {quotedFkField} = @parentId";

                    var filterParameters = new List<(string Name, object Value)>();
                    if (include.Filter?.Filters?.Count > 0)
                    {
                        var conditions = include.Filter.Filters
                            .Select(filter => BuildIncludeFilter(filter, filterParameters));
                        sql += " AND " + string.Join(" AND ", conditions);
                    }

                    if (include.Sort?.Count > 0)
                    {
                        sql += " ORDER BY ";
                        var sorts = include.Sort.Select(s => $"{_sqlBuilder.Dialect.QuoteIdentifier(s.Column)} {(s.Desc ? "DESC" : "ASC")}");
                        sql += string.Join(", ", sorts);
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = sql;
                        var parentIdParam = cmd.CreateParameter();
                        parentIdParam.ParameterName = "@parentId";
                        parentIdParam.Value = id ?? DBNull.Value;
                        cmd.Parameters.Add(parentIdParam);

                        foreach (var value in filterParameters)
                        {
                            var param = cmd.CreateParameter();
                            param.ParameterName = value.Name;
                            param.Value = value.Value ?? DBNull.Value;
                            cmd.Parameters.Add(param);
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            var children = new List<Dictionary<string, object>>();
                            while (reader.Read())
                            {
                                var childRow = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    var columnName = reader.GetName(i);
                                    var value = reader[i];
                                    childRow[columnName] = value != DBNull.Value ? value : null;
                                }
                                children.Add(childRow);
                            }
                            result.Includes[include.RelationName ?? include.ChildEntityType?.Name] = children;
                        }
                    }
                }
            }

            return result;
        }

        private string BuildIncludeFilter(Filter filter, List<(string Name, object Value)> parameters)
        {
            string column = _sqlBuilder.Dialect.QuoteIdentifier(filter.Column);
            string Bind(object value)
            {
                string name = $"@f{parameters.Count}";
                parameters.Add((name, value));
                return name;
            }

            switch (filter.Op)
            {
                case FilterOp.IsNull: return $"{column} IS NULL";
                case FilterOp.IsNotNull: return $"{column} IS NOT NULL";
                case FilterOp.Eq: return $"{column} = {Bind(filter.Value)}";
                case FilterOp.Ne: return $"{column} <> {Bind(filter.Value)}";
                case FilterOp.Gt: return $"{column} > {Bind(filter.Value)}";
                case FilterOp.Ge: return $"{column} >= {Bind(filter.Value)}";
                case FilterOp.Lt: return $"{column} < {Bind(filter.Value)}";
                case FilterOp.Le: return $"{column} <= {Bind(filter.Value)}";
                case FilterOp.Between:
                    if (filter.Value is Tuple<object, object> tuple)
                        return $"{column} BETWEEN {Bind(tuple.Item1)} AND {Bind(tuple.Item2)}";
                    if (filter.Value is System.Collections.IList range && range.Count == 2)
                        return $"{column} BETWEEN {Bind(range[0])} AND {Bind(range[1])}";
                    throw new ArgumentException("Between filters require two values.", nameof(filter));
                case FilterOp.In:
                    if (!(filter.Value is System.Collections.IEnumerable values) || filter.Value is string)
                        throw new ArgumentException("In filters require a collection.", nameof(filter));
                    var names = new List<string>();
                    foreach (var value in values) names.Add(Bind(value));
                    return names.Count == 0 ? "1 = 0" : $"{column} IN ({string.Join(", ", names)})";
                case FilterOp.Contains:
                case FilterOp.StartsWith:
                case FilterOp.EndsWith:
                    if (!(filter.Value is string text))
                        throw new ArgumentException("Text filters require a string.", nameof(filter));
                    var pattern = text.Replace("~", "~~").Replace("%", "~%").Replace("_", "~_")
                                      .Replace("[", "~[").Replace("]", "~]");
                    if (filter.Op != FilterOp.StartsWith) pattern = "%" + pattern;
                    if (filter.Op != FilterOp.EndsWith) pattern += "%";
                    return $"{column} LIKE {Bind(pattern)} ESCAPE '~'";
                default:
                    throw new NotSupportedException($"Include filter {filter.Op} is not supported.");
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
                    ApplyParameters(cmd, paramNames, spec);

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
                    var value = reader[i];
                    var targetType = Nullable.GetUnderlyingType(attr.Property.PropertyType) ?? attr.Property.PropertyType;
                    if (!targetType.IsInstanceOfType(value))
                    {
                        value = targetType.IsEnum
                            ? Enum.ToObject(targetType, value)
                            : Convert.ChangeType(value, targetType);
                    }
                    attr.Property.SetValue(entity, value);
                }
            }
            return entity;
        }

        private void ApplyParameters(IDbCommand cmd, List<string> paramNames, QuerySpec spec)
        {
            var values = new List<object>();
            if (spec?.Filters != null)
            {
                foreach (var filter in spec.Filters)
                {
                    if (filter.Op == FilterOp.IsNull || filter.Op == FilterOp.IsNotNull) continue;
                    if (filter.Op == FilterOp.Between)
                    {
                        if (filter.Value is Tuple<object, object> tuple)
                        {
                            values.Add(tuple.Item1);
                            values.Add(tuple.Item2);
                        }
                        else if (filter.Value is System.Collections.IList list && list.Count >= 2)
                        {
                            values.Add(list[0]);
                            values.Add(list[1]);
                        }
                        else throw new ArgumentException("Between filters require a tuple or a list containing two values.", nameof(spec));
                    }
                    else values.Add(filter.Value);
                }
            }

            for (var i = 0; i < paramNames.Count; i++)
            {
                var param = cmd.CreateParameter();
                param.ParameterName = paramNames[i];
                param.Value = i < values.Count ? values[i] ?? DBNull.Value : DBNull.Value;
                cmd.Parameters.Add(param);
            }
        }

        private void ApplyFilterParameters(IDbCommand cmd, List<string> paramNames, AggregateRequest request)
        {
            // Build a list of (filter, isSecondParam) tuples in order of parameter generation
            var parameterMappings = new List<(Filter filter, bool isSecondParam)>();

            if (request.Filter?.Filters != null)
            {
                foreach (var filter in request.Filter.Filters)
                {
                    if (filter.Op == FilterOp.IsNull || filter.Op == FilterOp.IsNotNull)
                    {
                        // No parameters for these
                        continue;
                    }
                    else if (filter.Op == FilterOp.Between)
                    {
                        // Two parameters
                        parameterMappings.Add((filter, false));
                        parameterMappings.Add((filter, true));
                    }
                    else
                    {
                        // One parameter
                        parameterMappings.Add((filter, false));
                    }
                }
            }

            if (request.Having?.Filters != null)
            {
                foreach (var filter in request.Having.Filters)
                {
                    if (filter.Op == FilterOp.IsNull || filter.Op == FilterOp.IsNotNull)
                    {
                        // No parameters for these
                        continue;
                    }
                    else if (filter.Op == FilterOp.Between)
                    {
                        // Two parameters
                        parameterMappings.Add((filter, false));
                        parameterMappings.Add((filter, true));
                    }
                    else
                    {
                        // One parameter
                        parameterMappings.Add((filter, false));
                    }
                }
            }

            for (int i = 0; i < paramNames.Count; i++)
            {
                var param = cmd.CreateParameter();
                param.ParameterName = paramNames[i];

                if (i < parameterMappings.Count)
                {
                    var (filter, isSecondParam) = parameterMappings[i];

                    if (filter.Op == FilterOp.Between)
                    {
                        if (filter.Value is Tuple<object, object> tuple)
                        {
                            param.Value = (isSecondParam ? tuple.Item2 : tuple.Item1) ?? DBNull.Value;
                        }
                        else if (filter.Value is System.Collections.IList list && list.Count >= 2)
                        {
                            param.Value = (isSecondParam ? list[1] : list[0]) ?? DBNull.Value;
                        }
                    }
                    else
                    {
                        param.Value = filter.Value ?? DBNull.Value;
                    }
                }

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
