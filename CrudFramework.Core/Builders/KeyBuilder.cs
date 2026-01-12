using System;
using System.Linq.Expressions;
using CrudFramework.Core.Metadata;

namespace CrudFramework.Core.Builders
{
    public class KeyBuilder<T> : IKeyBuilder<T>
    {
        private readonly AttrMeta _attrMeta;

        public KeyBuilder(Expression<Func<T, object>> propertyExpression)
        {
            var memberExpr = propertyExpression.Body;
            if (memberExpr is UnaryExpression unary)
            {
                memberExpr = unary.Operand;
            }

            if (memberExpr is MemberExpression member)
            {
                _attrMeta = new AttrMeta
                {
                    Property = member.Member as System.Reflection.PropertyInfo,
                    ClrType = ((System.Reflection.PropertyInfo)member.Member).PropertyType
                };
            }
        }

        public IKeyBuilder<T> Column(string columnName)
        {
            _attrMeta.Column = columnName;
            return this;
        }

        public IKeyBuilder<T> AutoIncrement()
        {
            return this;
        }

        public AttrMeta Build()
        {
            return _attrMeta;
        }
    }
}
