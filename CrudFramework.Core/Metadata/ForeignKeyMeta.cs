using System;
using System.Linq.Expressions;
using System.Reflection;

namespace CrudFramework.Core.Metadata
{
    public class ForeignKeyMeta
    {
        public Type TargetType { get; set; }
        public PropertyInfo LookupProperty { get; set; }
    }
}
