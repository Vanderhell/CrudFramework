using System;
using System.Collections.Generic;

namespace CrudFramework.Core.Metadata
{
    public class EntityMeta
    {
        public Type ClrType { get; set; }
        public string Table { get; set; }
        public AttrMeta Key { get; set; }
        public List<AttrMeta> Attrs { get; set; }
        public List<RelationMeta> Relations { get; set; }
    }
}
