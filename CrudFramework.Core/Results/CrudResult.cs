using System;

namespace CrudFramework.Core.Results
{
    public class CrudResult
    {
        public bool Ok { get; set; }
        public string Code { get; set; }
        public string Message { get; set; }
        public Exception Exception { get; set; }
    }
}
