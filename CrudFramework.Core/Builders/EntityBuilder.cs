using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using CrudFramework.Core.Metadata;

namespace CrudFramework.Core.Builders
{
    public class EntityBuilder<T> : IEntityBuilder<T>
    {
        private readonly EntityMeta _entityMeta;

        public EntityBuilder()
        {
            _entityMeta = new EntityMeta
            {
                ClrType = typeof(T),
                Attrs = new List<AttrMeta>(),
                Relations = new List<RelationMeta>()
            };
        }

        public IEntityBuilder<T> Table(string tableName)
        {
            _entityMeta.Table = tableName;
            return this;
        }

        public IKeyBuilder<T> Key(Expression<Func<T, object>> keyProperty)
        {
            var keyBuilder = new KeyBuilder<T>(keyProperty);
            return keyBuilder;
        }

        public IAttrBuilder<T, P> Attr<P>(Expression<Func<T, P>> property)
        {
            var attrBuilder = new AttrBuilder<T, P>(property);
            return attrBuilder;
        }

        public EntityMeta Build()
        {
            return _entityMeta;
        }
    }
}
