using System;
using System.Linq.Expressions;
using CrudFramework.Core.Metadata;

namespace CrudFramework.Core.Builders
{
    public class AttrBuilder<T, P> : IAttrBuilder<T, P>, IForeignKeyBuilder<T, P>
    {
        private readonly AttrMeta _attrMeta;

        public AttrBuilder(Expression<Func<T, P>> propertyExpression)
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
                    ClrType = typeof(P)
                };
            }
        }

        public IAttrBuilder<T, P> Column(string columnName)
        {
            _attrMeta.Column = columnName;
            return this;
        }

        public IAttrBuilder<T, P> Required()
        {
            _attrMeta.Required = true;
            return this;
        }

        public IAttrBuilder<T, P> MinLen(int minLength)
        {
            _attrMeta.MinLen = minLength;
            return this;
        }

        public IAttrBuilder<T, P> MaxLen(int maxLength)
        {
            _attrMeta.MaxLen = maxLength;
            return this;
        }

        public IAttrBuilder<T, P> Min(object minValue)
        {
            _attrMeta.Min = minValue;
            return this;
        }

        public IAttrBuilder<T, P> Max(object maxValue)
        {
            _attrMeta.Max = maxValue;
            return this;
        }

        public IAttrBuilder<T, P> ReadOnly()
        {
            _attrMeta.ReadOnly = true;
            return this;
        }

        public IAttrBuilder<T, P> Display(string displayName)
        {
            _attrMeta.DisplayName = displayName;
            return this;
        }

        public IForeignKeyBuilder<T, P> ForeignKey<TTarget>() where TTarget : new()
        {
            _attrMeta.ForeignKey = new Metadata.ForeignKeyMeta
            {
                TargetType = typeof(TTarget)
            };
            return this;
        }

        public IAttrBuilder<T, P> Lookup<TLookupProp>(Expression<Func<T, TLookupProp>> lookupProperty)
        {
            if (_attrMeta.ForeignKey == null)
            {
                _attrMeta.ForeignKey = new Metadata.ForeignKeyMeta();
            }

            var memberExpr = lookupProperty.Body;
            if (memberExpr is UnaryExpression unary)
            {
                memberExpr = unary.Operand;
            }

            if (memberExpr is MemberExpression member)
            {
                _attrMeta.ForeignKey.LookupProperty = member.Member as System.Reflection.PropertyInfo;
            }

            return this;
        }

        public AttrMeta Build()
        {
            return _attrMeta;
        }
    }
}
