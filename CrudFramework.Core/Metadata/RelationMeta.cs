using System;

namespace CrudFramework.Core.Metadata
{
    public enum RelationKind
    {
        OneToOne,
        OneToMany,
        ManyToMany
    }

    public class RelationMeta
    {
        public string Name { get; set; }
        public Type TargetType { get; set; }
        public RelationKind RelationKind { get; set; }
    }
}
