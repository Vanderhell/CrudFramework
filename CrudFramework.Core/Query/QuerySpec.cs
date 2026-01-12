using System.Collections.Generic;

namespace CrudFramework.Core.Query
{
    public sealed class QuerySpec
    {
        public int? Take { get; set; }
        public int? Skip { get; set; }
        public List<Filter> Filters { get; set; } = new List<Filter>();
        public List<Sort> Sorts { get; set; } = new List<Sort>();
    }
}
