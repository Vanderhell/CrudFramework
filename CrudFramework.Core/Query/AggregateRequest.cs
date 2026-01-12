using System;
using System.Collections.Generic;

namespace CrudFramework.Core.Query
{
    /// <summary>
    /// Request specification for aggregation queries (with optional GROUP BY).
    /// </summary>
    public class AggregateRequest
    {
        /// <summary>
        /// The field/column to aggregate. Null for COUNT(*).
        /// </summary>
        public string AggregateField { get; set; }

        /// <summary>
        /// The aggregation operation to perform.
        /// </summary>
        public AggregateOp Operation { get; set; }

        /// <summary>
        /// Optional filters to apply before aggregation.
        /// </summary>
        public QuerySpec Filter { get; set; }

        /// <summary>
        /// Optional list of fields to group by.
        /// </summary>
        public List<string> GroupByFields { get; set; }

        /// <summary>
        /// Optional filter to apply to grouped results (HAVING clause).
        /// Only applies if GroupByFields is specified.
        /// </summary>
        public QuerySpec Having { get; set; }

        public AggregateRequest()
        {
            GroupByFields = new List<string>();
        }

        public AggregateRequest(AggregateOp operation, string aggregateField = null)
        {
            Operation = operation;
            AggregateField = aggregateField;
            GroupByFields = new List<string>();
        }
    }
}
