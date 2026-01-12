using System;
using System.Reflection;

namespace CrudFramework.Core.Metadata
{
    public class AttrMeta
    {
        public string Column { get; set; }
        public PropertyInfo Property { get; set; }
        public bool Required { get; set; }
        public int? MinLen { get; set; }
        public int? MaxLen { get; set; }
        public object Min { get; set; }
        public object Max { get; set; }
        public bool ReadOnly { get; set; }
        public string DisplayName { get; set; }
        public Type ClrType { get; set; }
        public ForeignKeyMeta ForeignKey { get; set; }
    }
}
