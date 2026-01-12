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
        private readonly ISqlDialect _dialect;
        private readonly EntityMeta _meta;

        public SqlBuilder(ISqlDialect dialect, EntityMeta meta)
        {
            _dialect = dialect;
            _meta = meta;
        }

        public string BuildSelect(QuerySpec spec, out List<string> paramNames)
        {
            return _dialect.SelectStatement(_meta, spec, out paramNames);
        }

        public string BuildInsert(out List<string> paramNames)
        {
            return _dialect.InsertStatement(_meta, out paramNames);
        }

        public string BuildUpdate(out List<string> paramNames)
        {
            return _dialect.UpdateStatement(_meta, out paramNames);
        }

        public string BuildDelete()
        {
            return _dialect.DeleteStatement(_meta);
        }

        public string BuildCount(QuerySpec spec, out List<string> paramNames)
        {
            return _dialect.CountStatement(_meta, spec, out paramNames);
        }

        public string BuildMinMax(AttrMeta column, string aggregation, QuerySpec spec, out List<string> paramNames)
        {
            return _dialect.MinMaxStatement(_meta, column, aggregation, spec, out paramNames);
        }

        public string GetLastInsertIdStatement()
        {
            return _dialect.GetLastInsertIdStatement();
        }
    }
}
