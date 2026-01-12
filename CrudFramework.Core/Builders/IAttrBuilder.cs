using System;
using System.Linq.Expressions;

namespace CrudFramework.Core.Builders
{
    public interface IAttrBuilder<T, P>
    {
        IAttrBuilder<T, P> Column(string columnName);
        IAttrBuilder<T, P> Required();
        IAttrBuilder<T, P> MinLen(int minLength);
        IAttrBuilder<T, P> MaxLen(int maxLength);
        IAttrBuilder<T, P> Min(object minValue);
        IAttrBuilder<T, P> Max(object maxValue);
        IAttrBuilder<T, P> ReadOnly();
        IAttrBuilder<T, P> Display(string displayName);
        IForeignKeyBuilder<T, P> ForeignKey<TTarget>() where TTarget : new();
    }

    public interface IForeignKeyBuilder<T, P>
    {
        IAttrBuilder<T, P> Lookup<TLookupProp>(Expression<Func<T, TLookupProp>> lookupProperty);
    }
}
