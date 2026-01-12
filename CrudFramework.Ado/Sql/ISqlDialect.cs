using System.Collections.Generic;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;

namespace CrudFramework.Ado.Sql
{
    public interface ISqlDialect
    {
        string QuoteIdentifier(string identifier);
        string SelectStatement(EntityMeta meta, QuerySpec spec, out List<string> paramNames);
        string InsertStatement(EntityMeta meta, out List<string> paramNames);
        string UpdateStatement(EntityMeta meta, out List<string> paramNames);
        string DeleteStatement(EntityMeta meta);
        string CountStatement(EntityMeta meta, QuerySpec spec, out List<string> paramNames);
        string MinMaxStatement(EntityMeta meta, AttrMeta column, string aggregation, QuerySpec spec, out List<string> paramNames);
        string AggregateStatement(EntityMeta meta, AggregateRequest request, out List<string> paramNames);
        string GetLastInsertIdStatement();
    }
}
