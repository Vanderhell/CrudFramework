using System;
using System.Collections.Generic;

namespace CrudFramework.Core.Query
{
    /// <summary>
    /// Result of an aggregation query.
    /// </summary>
    public class AggregateResult
    {
        /// <summary>
        /// Scalar result value (for non-grouped aggregations).
        /// </summary>
        public object ScalarValue { get; set; }

        /// <summary>
        /// Grouped result rows (for GROUP BY aggregations).
        /// Each row is a dictionary of column name to value.
        /// </summary>
        public List<Dictionary<string, object>> Rows { get; set; }

        /// <summary>
        /// True if this is a scalar result, false if grouped.
        /// </summary>
        public bool IsScalar { get; set; }

        public AggregateResult()
        {
            Rows = new List<Dictionary<string, object>>();
            IsScalar = true;
        }

        public AggregateResult(object scalarValue)
        {
            ScalarValue = scalarValue;
            Rows = new List<Dictionary<string, object>>();
            IsScalar = true;
        }

        public AggregateResult(List<Dictionary<string, object>> rows)
        {
            ScalarValue = null;
            Rows = rows ?? new List<Dictionary<string, object>>();
            IsScalar = false;
        }
    }
}
