using System.Collections.Generic;

namespace CrudFramework.Core.Results
{
    public sealed class SaveResult<T> : CrudResult
    {
        public T Entity { get; set; }
        public bool WasCreated { get; set; }
        public IReadOnlyList<ValidationIssue> Errors { get; set; }
    }
}
