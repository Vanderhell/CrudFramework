using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CrudFramework.Ado.Sql;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;

namespace CrudFramework.Ado.Sqlite
{
    public class SqliteDialect : ISqlDialect
    {
        public string QuoteIdentifier(string identifier)
        {
            return $"\"{identifier}\"";
        }

        public string SelectStatement(EntityMeta meta, QuerySpec spec, out List<string> paramNames)
        {
            paramNames = new List<string>();
            var sb = new StringBuilder();
            var quotedTable = QuoteIdentifier(meta.Table);
            var quotedColumns = string.Join(", ", meta.Attrs.Select(a => QuoteIdentifier(a.Column)));

            sb.Append($"SELECT {quotedColumns} FROM {quotedTable}");

            if (spec?.Filters.Count > 0)
            {
                sb.Append(" WHERE ");
                var conditions = new List<string>();
                foreach (var filter in spec.Filters)
                {
                    var paramName = $"@p{paramNames.Count}";
                    paramNames.Add(paramName);
                    var quotedCol = QuoteIdentifier(filter.Column);

                    switch (filter.Op)
                    {
                        case FilterOp.Eq:
                            conditions.Add($"{quotedCol} = {paramName}");
                            break;
                        case FilterOp.Ne:
                            conditions.Add($"{quotedCol} <> {paramName}");
                            break;
                        case FilterOp.Gt:
                            conditions.Add($"{quotedCol} > {paramName}");
                            break;
                        case FilterOp.Ge:
                            conditions.Add($"{quotedCol} >= {paramName}");
                            break;
                        case FilterOp.Lt:
                            conditions.Add($"{quotedCol} < {paramName}");
                            break;
                        case FilterOp.Le:
                            conditions.Add($"{quotedCol} <= {paramName}");
                            break;
                        case FilterOp.Contains:
                            conditions.Add($"{quotedCol} LIKE {paramName}");
                            break;
                        case FilterOp.StartsWith:
                            conditions.Add($"{quotedCol} LIKE {paramName}");
                            break;
                        case FilterOp.EndsWith:
                            conditions.Add($"{quotedCol} LIKE {paramName}");
                            break;
                        case FilterOp.In:
                            conditions.Add($"{quotedCol} IN ({paramName})");
                            break;
                        case FilterOp.Between:
                            var minParamName = paramName;
                            var maxParamName = $"@p{paramNames.Count}";
                            paramNames.Add(maxParamName);
                            conditions.Add($"{quotedCol} BETWEEN {minParamName} AND {maxParamName}");
                            break;
                        case FilterOp.IsNull:
                            conditions.Add($"{quotedCol} IS NULL");
                            paramNames.RemoveAt(paramNames.Count - 1);
                            break;
                        case FilterOp.IsNotNull:
                            conditions.Add($"{quotedCol} IS NOT NULL");
                            paramNames.RemoveAt(paramNames.Count - 1);
                            break;
                    }
                }
                sb.Append(string.Join(" AND ", conditions));
            }

            if (spec?.Sorts.Count > 0)
            {
                sb.Append(" ORDER BY ");
                var sorts = spec.Sorts.Select(s => $"{QuoteIdentifier(s.Column)} {(s.Desc ? "DESC" : "ASC")}");
                sb.Append(string.Join(", ", sorts));
            }

            if ((spec?.Skip.HasValue ?? false) || (spec?.Take.HasValue ?? false))
            {
                if (spec?.Take.HasValue ?? false)
                {
                    sb.Append($" LIMIT {spec.Take}");
                }
                if (spec?.Skip.HasValue ?? false)
                {
                    sb.Append($" OFFSET {spec.Skip}");
                }
            }

            return sb.ToString();
        }

        public string InsertStatement(EntityMeta meta, out List<string> paramNames)
        {
            paramNames = new List<string>();
            var sb = new StringBuilder();
            var quotedTable = QuoteIdentifier(meta.Table);
            var columns = new List<string>();
            var values = new List<string>();

            foreach (var attr in meta.Attrs.Where(a => a != meta.Key))
            {
                columns.Add(QuoteIdentifier(attr.Column));
                var paramName = $"@{attr.Column}";
                paramNames.Add(paramName);
                values.Add(paramName);
            }

            sb.Append($"INSERT INTO {quotedTable} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})");
            return sb.ToString();
        }

        public string UpdateStatement(EntityMeta meta, out List<string> paramNames)
        {
            paramNames = new List<string>();
            var sb = new StringBuilder();
            var quotedTable = QuoteIdentifier(meta.Table);
            var setClause = new List<string>();

            foreach (var attr in meta.Attrs.Where(a => a != meta.Key))
            {
                var paramName = $"@{attr.Column}";
                paramNames.Add(paramName);
                setClause.Add($"{QuoteIdentifier(attr.Column)} = {paramName}");
            }

            var keyParamName = $"@{meta.Key.Column}";
            paramNames.Add(keyParamName);

            sb.Append($"UPDATE {quotedTable} SET {string.Join(", ", setClause)} WHERE {QuoteIdentifier(meta.Key.Column)} = {keyParamName}");
            return sb.ToString();
        }

        public string DeleteStatement(EntityMeta meta)
        {
            var quotedTable = QuoteIdentifier(meta.Table);
            var quotedKeyCol = QuoteIdentifier(meta.Key.Column);
            return $"DELETE FROM {quotedTable} WHERE {quotedKeyCol} = @id";
        }

        public string CountStatement(EntityMeta meta, QuerySpec spec, out List<string> paramNames)
        {
            paramNames = new List<string>();
            var sb = new StringBuilder();
            var quotedTable = QuoteIdentifier(meta.Table);

            sb.Append($"SELECT COUNT(*) FROM {quotedTable}");

            if (spec?.Filters.Count > 0)
            {
                sb.Append(" WHERE ");
                var conditions = new List<string>();
                foreach (var filter in spec.Filters)
                {
                    var paramName = $"@p{paramNames.Count}";
                    paramNames.Add(paramName);
                    conditions.Add($"{QuoteIdentifier(filter.Column)} = {paramName}");
                }
                sb.Append(string.Join(" AND ", conditions));
            }

            return sb.ToString();
        }

        public string MinMaxStatement(EntityMeta meta, AttrMeta column, string aggregation, QuerySpec spec, out List<string> paramNames)
        {
            paramNames = new List<string>();
            var sb = new StringBuilder();
            var quotedTable = QuoteIdentifier(meta.Table);
            var quotedCol = QuoteIdentifier(column.Column);

            sb.Append($"SELECT {aggregation}({quotedCol}) FROM {quotedTable}");

            if (spec?.Filters.Count > 0)
            {
                sb.Append(" WHERE ");
                var conditions = new List<string>();
                foreach (var filter in spec.Filters)
                {
                    var paramName = $"@p{paramNames.Count}";
                    paramNames.Add(paramName);
                    conditions.Add($"{QuoteIdentifier(filter.Column)} = {paramName}");
                }
                sb.Append(string.Join(" AND ", conditions));
            }

            return sb.ToString();
        }

        public string AggregateStatement(EntityMeta meta, AggregateRequest request, out List<string> paramNames)
        {
            paramNames = new List<string>();
            var sb = new StringBuilder();
            var quotedTable = QuoteIdentifier(meta.Table);

            // Build SELECT clause with aggregation
            var aggregateFunc = GetAggregateFunction(request.Operation);
            string selectClause;

            if (string.IsNullOrEmpty(request.AggregateField))
            {
                // COUNT(*)
                selectClause = $"SELECT {aggregateFunc}(*)";
            }
            else
            {
                // COUNT/SUM/MIN/MAX/AVG of specific field
                var quotedField = QuoteIdentifier(request.AggregateField);
                selectClause = $"SELECT {aggregateFunc}({quotedField})";
            }

            // Add GROUP BY fields if specified
            if (request.GroupByFields?.Count > 0)
            {
                var groupByFields = string.Join(", ", request.GroupByFields.Select(f => QuoteIdentifier(f)));
                selectClause += $", {groupByFields}";
            }

            sb.Append(selectClause);
            sb.Append($" FROM {quotedTable}");

            // Add WHERE clause
            if (request.Filter?.Filters.Count > 0)
            {
                sb.Append(" WHERE ");
                var conditions = new List<string>();
                foreach (var filter in request.Filter.Filters)
                {
                    var condition = BuildFilterCondition(filter, paramNames);
                    if (condition != null)
                    {
                        conditions.Add(condition);
                    }
                }
                sb.Append(string.Join(" AND ", conditions));
            }

            // Add GROUP BY clause
            if (request.GroupByFields?.Count > 0)
            {
                var groupByFields = string.Join(", ", request.GroupByFields.Select(f => QuoteIdentifier(f)));
                sb.Append($" GROUP BY {groupByFields}");
            }

            // Add HAVING clause
            if (request.Having?.Filters.Count > 0)
            {
                sb.Append(" HAVING ");
                var conditions = new List<string>();
                foreach (var filter in request.Having.Filters)
                {
                    var condition = BuildFilterCondition(filter, paramNames);
                    if (condition != null)
                    {
                        conditions.Add(condition);
                    }
                }
                sb.Append(string.Join(" AND ", conditions));
            }

            return sb.ToString();
        }

        private string GetAggregateFunction(AggregateOp op)
        {
            switch (op)
            {
                case AggregateOp.Count:
                    return "COUNT";
                case AggregateOp.Sum:
                    return "SUM";
                case AggregateOp.Min:
                    return "MIN";
                case AggregateOp.Max:
                    return "MAX";
                case AggregateOp.Avg:
                    return "AVG";
                default:
                    return "COUNT";
            }
        }

        private string BuildFilterCondition(Filter filter, List<string> paramNames)
        {
            var paramName = $"@p{paramNames.Count}";
            paramNames.Add(paramName);
            var quotedCol = QuoteIdentifier(filter.Column);

            switch (filter.Op)
            {
                case FilterOp.Eq:
                    return $"{quotedCol} = {paramName}";
                case FilterOp.Ne:
                    return $"{quotedCol} <> {paramName}";
                case FilterOp.Gt:
                    return $"{quotedCol} > {paramName}";
                case FilterOp.Ge:
                    return $"{quotedCol} >= {paramName}";
                case FilterOp.Lt:
                    return $"{quotedCol} < {paramName}";
                case FilterOp.Le:
                    return $"{quotedCol} <= {paramName}";
                case FilterOp.Contains:
                    return $"{quotedCol} LIKE {paramName}";
                case FilterOp.StartsWith:
                    return $"{quotedCol} LIKE {paramName}";
                case FilterOp.EndsWith:
                    return $"{quotedCol} LIKE {paramName}";
                case FilterOp.In:
                    return $"{quotedCol} IN ({paramName})";
                case FilterOp.Between:
                    var maxParamName = $"@p{paramNames.Count}";
                    paramNames.Add(maxParamName);
                    return $"{quotedCol} BETWEEN {paramName} AND {maxParamName}";
                case FilterOp.IsNull:
                    paramNames.RemoveAt(paramNames.Count - 1);
                    return $"{quotedCol} IS NULL";
                case FilterOp.IsNotNull:
                    paramNames.RemoveAt(paramNames.Count - 1);
                    return $"{quotedCol} IS NOT NULL";
                default:
                    return null;
            }
        }

        public string GetLastInsertIdStatement()
        {
            return "SELECT last_insert_rowid()";
        }
    }
}
