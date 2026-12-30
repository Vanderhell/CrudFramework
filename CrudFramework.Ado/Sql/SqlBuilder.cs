using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;

namespace CrudFramework.Ado.Sql
{
    public class SqlBuilder
    {
        public ISqlDialect Dialect { get; private set; }
        private readonly EntityMeta _meta;

        public SqlBuilder(ISqlDialect dialect, EntityMeta meta)
        {
            Dialect = dialect;
            _meta = meta;
        }

        public string BuildSelect(QuerySpec spec, out List<string> paramNames)
        {
            return Dialect.SelectStatement(_meta, spec, out paramNames);
        }

        public string BuildInsert(out List<string> paramNames)
        {
            return Dialect.InsertStatement(_meta, out paramNames);
        }

        public string BuildInsertWithGeneratedKey(out List<string> paramNames)
        {
            return BuildInsert(out paramNames) + "; " + GetLastInsertIdStatement();
        }

        public string BuildUpdate(out List<string> paramNames)
        {
            return Dialect.UpdateStatement(_meta, out paramNames);
        }

        public string BuildDelete()
        {
            return Dialect.DeleteStatement(_meta);
        }

        public string BuildCount(QuerySpec spec, out List<string> paramNames)
        {
            return Dialect.CountStatement(_meta, spec, out paramNames);
        }

        public string BuildMinMax(AttrMeta column, string aggregation, QuerySpec spec, out List<string> paramNames)
        {
            return Dialect.MinMaxStatement(_meta, column, aggregation, spec, out paramNames);
        }

        public string BuildAggregate(AggregateRequest request, out List<string> paramNames)
        {
            return Dialect.AggregateStatement(_meta, request, out paramNames);
        }

        public string GetLastInsertIdStatement()
        {
            return Dialect.GetLastInsertIdStatement();
        }
    }
}
