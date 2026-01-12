namespace CrudFramework.Core.Results
{
    public class ValidationIssue
    {
        public string Path { get; set; }
        public string Code { get; set; }
        public string Message { get; set; }

        public ValidationIssue(string path, string code, string message)
        {
            Path = path;
            Code = code;
            Message = message;
        }
    }
}
