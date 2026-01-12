using System;
using System.Collections.Generic;

namespace CrudFramework.Core.Query
{
    /// <summary>
    /// Request to include related entities when loading a parent entity.
    /// </summary>
    public class IncludeRequest
    {
        /// <summary>
        /// Name of the relationship to include (from RelationMeta).
        /// </summary>
        public string RelationName { get; set; }

        /// <summary>
        /// The child/related entity type.
        /// </summary>
        public Type ChildEntityType { get; set; }

        /// <summary>
        /// Foreign key column name in the child table that references the parent.
        /// </summary>
        public string ChildForeignKeyField { get; set; }

        /// <summary>
        /// Optional filter to apply to child entities.
        /// </summary>
        public QuerySpec Filter { get; set; }

        /// <summary>
        /// Optional sort specification for child entities.
        /// </summary>
        public List<Sort> Sort { get; set; }

        public IncludeRequest()
        {
            Sort = new List<Sort>();
        }

        public IncludeRequest(string relationName, Type childEntityType, string childForeignKeyField)
        {
            RelationName = relationName;
            ChildEntityType = childEntityType;
            ChildForeignKeyField = childForeignKeyField;
            Sort = new List<Sort>();
        }
    }

    /// <summary>
    /// Result of a composite query that includes related entities.
    /// </summary>
    public class CompositeResult<TParent>
    {
        /// <summary>
        /// The parent entity.
        /// </summary>
        public TParent Parent { get; set; }

        /// <summary>
        /// Related entities grouped by relationship name.
        /// Key: relationship name, Value: list of related entities as dictionaries (column name -> value).
        /// </summary>
        public Dictionary<string, List<Dictionary<string, object>>> Includes { get; set; }

        public CompositeResult()
        {
            Includes = new Dictionary<string, List<Dictionary<string, object>>>();
        }

        public CompositeResult(TParent parent)
        {
            Parent = parent;
            Includes = new Dictionary<string, List<Dictionary<string, object>>>();
        }
    }
}
