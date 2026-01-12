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

        public string GetLastInsertIdStatement()
        {
            return "SELECT last_insert_rowid()";
        }
    }
}
