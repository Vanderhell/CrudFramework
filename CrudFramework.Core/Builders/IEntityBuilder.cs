using System;
using System.Linq.Expressions;

namespace CrudFramework.Core.Builders
{
    public interface IEntityBuilder<T>
    {
        IEntityBuilder<T> Table(string tableName);
        IKeyBuilder<T> Key(Expression<Func<T, object>> keyProperty);
        IAttrBuilder<T, P> Attr<P>(Expression<Func<T, P>> property);
    }
}
